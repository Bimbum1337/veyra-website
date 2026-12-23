<template>
  <div
    ref="containerRef"
    class="char3d-wrap"
    :class="{ 'is-compact': compact }"
    @pointerdown="onPointerDown"
    @pointermove="onPointerMove"
    @pointerup="onPointerUp"
    @pointercancel="onPointerUp"
    @pointerleave="onPointerUp"
    @dblclick="resetRotation"
  >
    <canvas ref="canvasRef" class="char3d-canvas"></canvas>

    <div v-if="loading" class="char3d-state">
      <div class="char3d-spinner"></div>
    </div>
    <div v-else-if="failed" class="char3d-state char3d-err">
      <span>3D Unavailable</span>
    </div>

    <div v-if="!compact" class="char3d-controls" :style="{ bottom: props.controlsBottom }" @pointerdown.stop>
      <button
        type="button"
        class="char3d-btn"
        title="Rotate Left"
        @pointerdown.prevent="startSpin(-1)"
        @pointerup="stopSpin"
        @pointerleave="stopSpin"
        @pointercancel="stopSpin"
      >
        &lt;
      </button>
      <button
        type="button"
        class="char3d-btn char3d-btn-reset"
        title="Reset View"
        @click="resetRotation"
      >
        3D
      </button>
      <button
        type="button"
        class="char3d-btn"
        title="Rotate Right"
        @pointerdown.prevent="startSpin(1)"
        @pointerup="stopSpin"
        @pointerleave="stopSpin"
        @pointercancel="stopSpin"
      >
        &gt;
      </button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { normalizeItem } from '@/utils/format'
import { parseEfpDef, SroEfpRenderer, type EfpDef } from '@/utils/SroEfpPlayer'

interface EquipIndexEntry {
  m: string
  b?: string
  p?: string
}

interface GlowLevelEntry {
  plus: number
  uv: [number, number]
  tex: string
  scale: number
  from: [number, number, number]
  to: [number, number, number]
  period: number
  flag: number
}

interface GlowTable {
  levels: Record<string, GlowLevelEntry[]>
  items: Record<string, number>
}

interface EquipEffectRow {
  efp: string
  scale: number
  attach: string
  minPlus: number
  maxPlus: number
}

interface EquipMeta {
  characters: Record<string, { gender: string; bodyParts: Record<string, number> }>
  modelHides: Record<string, number[]>
  effects: Record<string, EquipEffectRow[]>
}

interface ActiveEfp {
  renderer: SroEfpRenderer
  anchor: any
}

const props = withDefaults(
  defineProps<{
    modelId?: number | string
    items: Record<number, any>
    activeTab: 'equip' | 'avatar' | 'job'
    compact?: boolean
    autoRotate?: boolean
    controlsBottom?: string
  }>(),
  {
    compact: false,
    autoRotate: false,
    controlsBottom: '4px'
  }
)

const containerRef = ref<HTMLElement | null>(null)
const canvasRef = ref<HTMLCanvasElement | null>(null)
const loading = ref(true)
const failed = ref(false)

const normBoneName = (s: string) => s.replace(/[\s_]+/g, '').toLowerCase()

let equipIndexPromise: Promise<Record<string, EquipIndexEntry>> | null = null
let glowTablePromise: Promise<GlowTable> | null = null
let equipMetaPromise: Promise<EquipMeta> | null = null
const efpDefCache = new Map<string, Promise<EfpDef | null>>()
const glowTexCache = new Map<string, any>()
const efpTexCache = new Map<string, any>()

function loadEquipIndex(): Promise<Record<string, EquipIndexEntry>> {
  if (!equipIndexPromise) {
    equipIndexPromise = fetch('/assets/models/web-equip-index.txt')
      .then((r) => (r.ok ? r.json() : {}))
      .catch(() => ({}))
  }
  return equipIndexPromise
}

function loadGlowTable(): Promise<GlowTable> {
  if (!glowTablePromise) {
    glowTablePromise = fetch('/assets/models/web-glow-table.txt')
      .then((r) => (r.ok ? r.json() : { levels: {}, items: {} }))
      .catch(() => ({ levels: {}, items: {} }))
  }
  return glowTablePromise
}

function loadEquipMeta(): Promise<EquipMeta> {
  if (!equipMetaPromise) {
    equipMetaPromise = fetch('/assets/models/web-equip-meta.txt')
      .then((r) => (r.ok ? r.json() : { characters: {}, modelHides: {}, effects: {} }))
      .catch(() => ({ characters: {}, modelHides: {}, effects: {} }))
  }
  return equipMetaPromise
}

function loadEfpDef(fileName: string): Promise<EfpDef | null> {
  const key = fileName.toLowerCase()
  if (!efpDefCache.has(key)) {
    efpDefCache.set(
      key,
      fetch(`/assets/models/efp/${key}`)
        .then((r) => (r.ok ? r.json() : null))
        .then((j) => (j ? parseEfpDef(j) : null))
        .catch(() => null)
    )
  }
  return efpDefCache.get(key)!
}

function getGlowTexture(three: typeof import('three'), texPath: string): any {
  const url = texPath.startsWith('/') ? texPath : `/assets/models/${texPath}`
  if (glowTexCache.has(url)) return glowTexCache.get(url)
  const texLoader = new three.TextureLoader()
  const tex = texLoader.load(url)
  tex.wrapS = three.RepeatWrapping
  tex.wrapT = three.RepeatWrapping
  tex.colorSpace = three.SRGBColorSpace
  tex.flipY = false
  glowTexCache.set(url, tex)
  return tex
}

function getEfpTexture(three: typeof import('three'), pngName: string): any {
  const url = `/assets/models/efp/tex/${pngName.toLowerCase()}`
  if (efpTexCache.has(url)) return efpTexCache.get(url)
  const texLoader = new three.TextureLoader()
  const tex = texLoader.load(url)
  tex.wrapS = three.RepeatWrapping
  tex.wrapT = three.RepeatWrapping
  tex.colorSpace = three.SRGBColorSpace
  tex.flipY = true
  efpTexCache.set(url, tex)
  return tex
}

function resolveGlowLevel(table: GlowTable, code: string, plus: number): GlowLevelEntry | null {
  if (plus < 3) return null
  const stripped = code.replace(/_RARE$/i, '')
  const typeId =
    table.items?.[code] ??
    table.items?.[stripped] ??
    table.items?.[stripped.replace(/_[BC]$/i, '_A')] ??
    1
  const list = table.levels?.[String(typeId)] || table.levels?.['1']
  if (!list || !list.length) return null
  const sorted = [...list].sort((a, b) => a.plus - b.plus)
  let picked: GlowLevelEntry | null = null
  for (const lv of sorted) {
    if (lv.plus <= plus) picked = lv
  }
  return picked || sorted[0]
}

function lookupEffects(meta: EquipMeta, code: string): EquipEffectRow[] {
  if (meta.effects?.[code]) return meta.effects[code]
  const stripped = code.replace(/_RARE$/i, '')
  if (code.endsWith('_RARE') && meta.effects?.[stripped]) return meta.effects[stripped]
  return []
}

let THREE_MOD: typeof import('three') | null = null
let GLTFLoaderClass: any = null
let cloneSkeleton: ((src: any) => any) | null = null

let renderer: any = null
let scene: any = null
let camera: any = null
let charRoot: any = null
let baseRoot: any = null
let efpGroup: any = null
let mixer: any = null
let loadedAnimations: any[] = []
let currentIdleName = ''
let attachedObjects: any[] = []
let hiddenBaseMeshes: any[] = []
let activeGlowUniforms: any[] = []
let activeGlowMaterials: any[] = []
let activeEfps: ActiveEfp[] = []
let baseSkeleton: any = null
let baseBoneMap = new Map<string, any>()
let loader: any = null
let gltfCache = new Map<string, any>()

let tmpPos: any = null
let tmpQuat: any = null
let tmpRight: any = null
let tmpUp: any = null
let tmpForward: any = null

let rafId = 0
let lastDraw = 0
let lastTickMs = 0
let elapsedSec = 0
let isVisible = true
let isDragging = false
let dragStartX = 0
let dragStartYaw = 0
let targetYaw = 0
let currentYaw = 0
let spinDir = 0
let loadSeq = 0
let observer: IntersectionObserver | null = null
let disposed = false

function onPointerDown(e: PointerEvent) {
  if (props.compact) return
  isDragging = true
  dragStartX = e.clientX
  dragStartYaw = targetYaw
  try {
    ;(e.currentTarget as HTMLElement)?.setPointerCapture?.(e.pointerId)
  } catch {
    // ignore
  }
}

function onPointerMove(e: PointerEvent) {
  if (props.compact || !isDragging) return
  const dx = e.clientX - dragStartX
  targetYaw = dragStartYaw + dx * 0.015
}

function onPointerUp() {
  isDragging = false
}

function startSpin(dir: number) {
  spinDir = dir
}

function stopSpin() {
  spinDir = 0
}

function resetRotation() {
  if (props.compact) return
  targetYaw = 0
}

function pickModelId(): number {
  const n = Number(props.modelId ?? 14717)
  if (!Number.isFinite(n) || n <= 0) return 14717
  return n
}

function shouldHideBaseMeshFallback(meshName: string, slotId: number): boolean {
  const lower = meshName.toLowerCase()
  if (slotId === 0 || slotId === 13 || slotId === 22) return lower.includes('hair')
  if (slotId === 1 || slotId === 24) return lower.includes('torso_upper') || lower.includes('arm_upper')
  if (slotId === 3 || slotId === 25) return lower.includes('arm_lower') || lower.includes('arm_fore')
  if (slotId === 4 || slotId === 26) return lower.includes('pelvis') || lower.includes('thigh')
  if (slotId === 5 || slotId === 27) return lower.includes('calf')
  if (slotId === 14) return !lower.includes('face') && !lower.includes('hair')
  return false
}

function lookupEquipEntry(idx: Record<string, EquipIndexEntry>, code: string): EquipIndexEntry | null {
  if (!code) return null
  if (idx[code]) return idx[code]
  const stripped = code.replace(/_RARE$/i, '')
  if (stripped !== code && idx[stripped]) return idx[stripped]
  const tierA = stripped.replace(/_[BC]$/i, '_A')
  if (tierA !== stripped && idx[tierA]) return idx[tierA]
  const tierARare = tierA + '_RARE'
  if (idx[tierARare]) return idx[tierARare]
  return null
}

function findBone(name?: string): any {
  if (!name) return null
  return baseBoneMap.get(normBoneName(name)) || null
}

function findNodeNormalized(root: any, name?: string): any {
  if (!root || !name) return null
  const target = normBoneName(name)
  let found: any = null
  root.traverse((obj: any) => {
    if (!found && obj.name && normBoneName(obj.name) === target) found = obj
  })
  return found
}

function getInverseBindRotation(boneName: string): any {
  const q = new THREE_MOD!.Quaternion()
  if (!baseSkeleton?.bones || !baseSkeleton?.boneInverses) return q
  const target = normBoneName(boneName)
  for (let i = 0; i < baseSkeleton.bones.length && i < baseSkeleton.boneInverses.length; i++) {
    const b = baseSkeleton.bones[i]
    if (b?.name && normBoneName(b.name) === target) {
      const rotMat = new THREE_MOD!.Matrix4().extractRotation(baseSkeleton.boneInverses[i])
      q.setFromRotationMatrix(rotMat)
      return q
    }
  }
  return q
}

function pickIdleClip(animations: any[]): any {
  if (!animations || animations.length === 0) return null
  const usable = animations.filter((a: any) => !/sitstand|standroll|cart_stand|_run|runforward/i.test(a.name || ''))
  const pool = usable.length > 0 ? usable : animations
  const wpnRaw = props.items?.[6]
  const wpnCode = wpnRaw ? String(normalizeItem(wpnRaw).codeName || '').toUpperCase() : ''
  if (wpnCode.includes('SPEAR') || wpnCode.includes('TBLADE')) {
    const match = pool.find((a: any) => /spear_stand_city|spear_stand/i.test(a.name || ''))
    if (match) return match
  }
  if (wpnCode.includes('BOW') || wpnCode.includes('CROSSBOW')) {
    const match = pool.find((a: any) => /bow_stand/i.test(a.name || ''))
    if (match) return match
  }
  return (
    pool.find((a: any) => /fighter_standcity|merchant_standcity|standcity/i.test(a.name || '')) ||
    pool.find((a: any) => /stand/i.test(a.name || '')) ||
    pool[0]
  )
}

function playIdleAnimation(forceTick = false) {
  if (!mixer || !loadedAnimations.length) return
  const clip = pickIdleClip(loadedAnimations)
  if (!clip) return
  if (clip.name !== currentIdleName) {
    mixer.stopAllAction()
    currentIdleName = clip.name
    mixer.clipAction(clip).play()
  }
  if (forceTick) {
    mixer.update(0.016)
    baseRoot?.updateMatrixWorld?.(true)
  }
}

function applySroGlowShader(clone: any, level: GlowLevelEntry) {
  if (!THREE_MOD) return
  const three = THREE_MOD
  const glowTex = getGlowTexture(three, level.tex)
  const timeUniform = { value: elapsedSec }
  activeGlowUniforms.push(timeUniform)

  const colorFrom = new three.Vector3(level.from[0], level.from[1], level.from[2])
  const colorTo = new three.Vector3(level.to[0], level.to[1], level.to[2])
  const uvSpeed = new three.Vector2(level.uv[0], level.uv[1])

  clone.traverse((child: any) => {
    if (!child.isMesh || !child.material) return
    const mats = Array.isArray(child.material) ? child.material : [child.material]
    const cloned = mats.map((orig: any) => {
      const mat = orig.clone()
      if (mat.isMeshStandardMaterial || mat.isMeshBasicMaterial || mat.isMeshPhongMaterial) {
        mat.customProgramCacheKey = () => 'sro-glow-v1'
        mat.onBeforeCompile = (shader: any) => {
          shader.uniforms.uGlowMap = { value: glowTex }
          shader.uniforms.uGlowColorFrom = { value: colorFrom }
          shader.uniforms.uGlowColorTo = { value: colorTo }
          shader.uniforms.uGlowUvSpeed = { value: uvSpeed }
          shader.uniforms.uGlowPeriodMs = { value: Math.max(1, level.period || 1000) }
          shader.uniforms.uGlowScale = { value: Math.max(0.5, level.scale || 1.0) }
          shader.uniforms.uGlowTime = timeUniform

          shader.fragmentShader = shader.fragmentShader.replace(
            '#include <common>',
            `#include <common>
uniform sampler2D uGlowMap;
uniform vec3 uGlowColorFrom;
uniform vec3 uGlowColorTo;
uniform vec2 uGlowUvSpeed;
uniform float uGlowPeriodMs;
uniform float uGlowScale;
uniform float uGlowTime;`
          )

          shader.fragmentShader = shader.fragmentShader.replace(
            '#include <dithering_fragment>',
            `#ifdef USE_MAP
  vec2 sroGlowUv = vMapUv + uGlowUvSpeed * (uGlowTime * 50.0);
  float sroPhase = fract(uGlowTime * 1000.0 / (2.0 * max(uGlowPeriodMs, 1.0)));
  float sroT = 1.0 - abs(sroPhase * 2.0 - 1.0);
  vec3 sroFactor = mix(uGlowColorFrom, uGlowColorTo, sroT);
  vec3 sroGlow = clamp(texture2D(uGlowMap, sroGlowUv).rgb * sroFactor * uGlowScale, 0.0, 1.0);
  gl_FragColor.rgb = clamp(gl_FragColor.rgb + sroGlow * 0.85, 0.0, 1.0);
#endif
#include <dithering_fragment>`
          )
        }
        mat.needsUpdate = true
      }
      activeGlowMaterials.push(mat)
      return mat
    })
    child.material = Array.isArray(child.material) ? cloned : cloned[0]
  })
}

async function spawnItemEfps(clone: any, rows: EquipEffectRow[], plus: number, seq: number) {
  if (!THREE_MOD || !efpGroup || !rows.length) return
  const three = THREE_MOD
  for (const row of rows) {
    if (plus < row.minPlus || plus > row.maxPlus) continue
    const def = await loadEfpDef(row.efp)
    if (!def || seq !== loadSeq || disposed || !efpGroup) continue
    const anchor = findNodeNormalized(clone, row.attach) || clone
    const fx = new SroEfpRenderer(
      three,
      def,
      row.scale > 0 ? row.scale : 1,
      (png) => getEfpTexture(three, png),
      props.compact ? 28 : 48
    )
    efpGroup.add(fx.group)
    activeEfps.push({ renderer: fx, anchor })
  }
}

function updateActiveEfps(dtSec: number) {
  if (!activeEfps.length || !camera || !THREE_MOD) return
  camera.updateMatrixWorld()
  tmpRight.setFromMatrixColumn(camera.matrixWorld, 0).normalize()
  tmpUp.setFromMatrixColumn(camera.matrixWorld, 1).normalize()
  tmpForward.setFromMatrixColumn(camera.matrixWorld, 2).normalize()

  for (let i = 0; i < activeEfps.length; i++) {
    const item = activeEfps[i]
    item.anchor.getWorldPosition(tmpPos)
    item.anchor.getWorldQuaternion(tmpQuat)
    item.renderer.update(
      dtSec,
      tmpPos.x, tmpPos.y, tmpPos.z,
      tmpQuat.x, tmpQuat.y, tmpQuat.z, tmpQuat.w,
      tmpRight.x, tmpRight.y, tmpRight.z,
      tmpUp.x, tmpUp.y, tmpUp.z,
      tmpForward.x, tmpForward.y, tmpForward.z
    )
  }
}

function loadGltf(url: string): Promise<any> {
  if (gltfCache.has(url)) return Promise.resolve(gltfCache.get(url))
  return new Promise((resolve, reject) => {
    loader.load(
      url,
      (gltf: any) => {
        gltfCache.set(url, gltf)
        resolve(gltf)
      },
      undefined,
      (err: any) => reject(err)
    )
  })
}

function clearAttachments() {
  for (const obj of attachedObjects) {
    obj.parent?.remove(obj)
  }
  attachedObjects = []
  for (const fx of activeEfps) {
    fx.renderer.dispose()
  }
  activeEfps = []
  for (const mat of activeGlowMaterials) {
    mat?.dispose?.()
  }
  activeGlowMaterials = []
  activeGlowUniforms = []
  for (const m of hiddenBaseMeshes) {
    m.visible = true
  }
  hiddenBaseMeshes = []
}

function slotListForTab(): number[] {
  if (props.activeTab === 'avatar') return [6, 7, 13, 14, 15, 16]
  if (props.activeTab === 'job') return [20, 21, 22, 23, 24, 25, 26, 27]
  return [0, 1, 2, 3, 4, 5, 6, 7, 13, 14, 15]
}

async function applyEquipment(seq: number) {
  if (!charRoot || !baseRoot || !THREE_MOD || !cloneSkeleton || disposed) return
  clearAttachments()
  playIdleAnimation(false)
  const [idx, glowTable, meta] = await Promise.all([loadEquipIndex(), loadGlowTable(), loadEquipMeta()])
  if (seq !== loadSeq || disposed || !charRoot || !baseRoot) return

  const modelIdStr = String(pickModelId())
  const charMeta = meta.characters?.[modelIdStr]
  const bodyParts = charMeta?.bodyParts || {}
  const hiddenPartIds = new Set<number>()
  let usedMetaHides = false

  const slots = slotListForTab()
  const dressRaw = props.items?.[14]
  const dressCode = dressRaw ? String(normalizeItem(dressRaw).codeName || '').trim().toUpperCase() : ''
  const hasAvatarDress = Boolean(dressCode && lookupEquipEntry(idx, dressCode))
  const hatRaw = props.items?.[13]
  const hatCode = hatRaw ? String(normalizeItem(hatRaw).codeName || '').trim().toUpperCase() : ''
  const hasAvatarHat = Boolean(hatCode && lookupEquipEntry(idx, hatCode))

  const promises = slots.map(async (slotId) => {
    const raw = props.items?.[slotId]
    if (!raw) return
    if (props.activeTab === 'equip') {
      if (hasAvatarDress && (slotId === 1 || slotId === 2 || slotId === 3 || slotId === 4 || slotId === 5)) return
      if (hasAvatarHat && slotId === 0) return
    }
    const item = normalizeItem(raw)
    const code = String(item.codeName || '').trim().toUpperCase()
    if (!code) return
    const entry = lookupEquipEntry(idx, code)
    if (!entry || !entry.m) return
    const url = entry.m.startsWith('/') ? entry.m : `/assets/models/${entry.m}`
    try {
      const gltf = await loadGltf(url)
      if (seq !== loadSeq || disposed || !charRoot || !baseRoot) return
      const clone = cloneSkeleton!(gltf.scene)
      const skinnedList: any[] = []
      clone.traverse((child: any) => {
        if (child.isMesh) child.frustumCulled = false
        if (child.isSkinnedMesh) skinnedList.push(child)
      })

      const hasMatchingBodyBone = skinnedList.some((sm) =>
        (sm.skeleton?.bones || []).some((b: any) => Boolean(findBone(b?.name)))
      )

      if (!entry.b && skinnedList.length > 0 && hasMatchingBodyBone && baseSkeleton) {
        for (const sm of skinnedList) {
          const srcBones = sm.skeleton?.bones || []
          const mappedBones = srcBones.map((b: any) => findBone(b?.name) || b)
          const invs = sm.skeleton?.boneInverses?.map((m: any) => m.clone()) || []
          const newSkel = new THREE_MOD!.Skeleton(mappedBones, invs)
          const clonedMesh = new THREE_MOD!.SkinnedMesh(sm.geometry, sm.material)
          clonedMesh.name = sm.name
          clonedMesh.castShadow = false
          clonedMesh.receiveShadow = false
          clonedMesh.frustumCulled = false
          clonedMesh.bind(newSkel, sm.bindMatrix.clone())
          baseRoot.add(clonedMesh)
          attachedObjects.push(clonedMesh)
        }

        const modelKey = entry.m.toLowerCase()
        const hideIds = meta.modelHides?.[modelKey]
        if (hideIds && hideIds.length > 0) {
          usedMetaHides = true
          for (const pid of hideIds) hiddenPartIds.add(pid)
        } else {
          baseRoot.traverse((baseChild: any) => {
            if (baseChild.isSkinnedMesh && !attachedObjects.includes(baseChild)) {
              if (shouldHideBaseMeshFallback(baseChild.name || '', slotId)) {
                baseChild.visible = false
                hiddenBaseMeshes.push(baseChild)
              }
            }
          })
        }
      } else {
        const bone =
          findBone(entry.b) ||
          (slotId === 6 || slotId === 20
            ? findBone('Bip01 R HandMid') || findBone('Bip01 R Hand')
            : slotId === 7 || slotId === 21
              ? findBone('Bip01 L HandMid') || findBone('Bip01 L Hand')
              : slotId === 15
                ? findBone('Bip01 Spine1')
                : findBone('Bip01 R HandMid') || findBone('Bip01 R Hand')) ||
          baseRoot

        clone.position.set(0, 0, 0)
        if (bone !== baseRoot && bone.name) {
          clone.quaternion.copy(getInverseBindRotation(bone.name))
        } else {
          clone.quaternion.identity()
        }
        clone.scale.set(1, 1, 1)
        bone.add(clone)
        attachedObjects.push(clone)

        const isWeaponOrShield = slotId === 6 || slotId === 7 || slotId === 20 || slotId === 21
        if (isWeaponOrShield) {
          const glowLevel = resolveGlowLevel(glowTable, code, item.plus)
          if (glowLevel) applySroGlowShader(clone, glowLevel)
          const fxRows = lookupEffects(meta, code)
          if (fxRows.length > 0) {
            await spawnItemEfps(clone, fxRows, item.plus, seq)
          }
        }
      }
    } catch {
      // skip missing optional equipment GLB
    }
  })

  await Promise.allSettled(promises)
  if (seq !== loadSeq || disposed || !baseRoot) return

  if (usedMetaHides && Object.keys(bodyParts).length > 0) {
    baseRoot.traverse((baseChild: any) => {
      if (baseChild.isSkinnedMesh && !attachedObjects.includes(baseChild)) {
        const nm = String(baseChild.name || '')
        const pid = bodyParts[nm]
        if (pid !== undefined && hiddenPartIds.has(pid)) {
          baseChild.visible = false
          hiddenBaseMeshes.push(baseChild)
        }
      }
    })
  }
  playIdleAnimation(true)
  baseRoot.updateMatrixWorld(true)
  frameCharacter()
}

function computePosedBounds() {
  const three = THREE_MOD!
  const bodyBox = new three.Box3()
  const fullBox = new three.Box3()
  const tmp = new three.Vector3()

  let hasBone = false
  if (baseSkeleton?.bones?.length) {
    for (const b of baseSkeleton.bones) {
      if (!b) continue
      b.getWorldPosition(tmp)
      bodyBox.expandByPoint(tmp)
      hasBone = true
    }
  }

  if (hasBone) {
    bodyBox.min.x -= 2.2
    bodyBox.max.x += 2.2
    bodyBox.min.y -= 0.4
    bodyBox.max.y += 2.0
    bodyBox.min.z -= 1.8
    bodyBox.max.z += 1.8
    fullBox.copy(bodyBox)
  } else if (charRoot) {
    bodyBox.setFromObject(charRoot)
    fullBox.copy(bodyBox)
  }

  for (const obj of attachedObjects) {
    if (!obj || obj.isSkinnedMesh) continue
    obj.traverse((child: any) => {
      if (child.isMesh && !child.isSkinnedMesh && child.geometry) {
        if (!child.geometry.boundingBox) child.geometry.computeBoundingBox()
        if (child.geometry.boundingBox) {
          const wBox = child.geometry.boundingBox.clone().applyMatrix4(child.matrixWorld)
          fullBox.union(wBox)
        }
      }
    })
  }

  return { bodyBox, fullBox }
}

function frameCharacter() {
  if (!charRoot || !camera || !THREE_MOD) return
  const prevYaw = charRoot.rotation.y
  charRoot.position.set(0, 0, 0)
  charRoot.rotation.set(0, 0, 0)
  charRoot.updateMatrixWorld(true)

  const { bodyBox, fullBox } = computePosedBounds()
  if (fullBox.isEmpty()) {
    charRoot.rotation.y = prevYaw
    charRoot.updateMatrixWorld(true)
    return
  }

  const groundY = bodyBox.isEmpty() ? fullBox.min.y : bodyBox.min.y
  charRoot.position.y = -groundY
  charRoot.updateMatrixWorld(true)

  const shiftedFull = fullBox.clone()
  shiftedFull.min.y -= groundY
  shiftedFull.max.y -= groundY

  const height = Math.max(shiftedFull.max.y - shiftedFull.min.y, 1.0)
  const centerY = (shiftedFull.min.y + shiftedFull.max.y) * 0.5
  const centerX = (shiftedFull.min.x + shiftedFull.max.x) * 0.5
  const halfH = height * 0.5
  const halfW = Math.max(Math.abs(shiftedFull.min.x - centerX), Math.abs(shiftedFull.max.x - centerX), 3.0)
  const depthHalf = Math.max(Math.abs(shiftedFull.min.z), Math.abs(shiftedFull.max.z), 1.5)

  const vFov = (camera.fov * Math.PI) / 180
  const tanV = Math.tan(vFov / 2)
  const aspect = Math.max(camera.aspect || 1, 0.35)
  const tanH = tanV * aspect

  let dist: number
  let lookX = centerX * 0.35
  let lookY = centerY
  if (props.compact) {
    const distV = (halfH * 1.16) / tanV
    const distH = (halfW * 1.14) / tanH
    dist = Math.max(distV, distH) + depthHalf * 0.5
    lookY = centerY * 0.98
  } else {
    const distV = (halfH * 1.42) / tanV
    const distH = (halfW * 1.12) / tanH
    dist = Math.max(distV, distH) + depthHalf * 0.45
    lookX = 0
    lookY = centerY * 0.90
  }

  camera.position.set(lookX, lookY + height * 0.04, dist)
  camera.lookAt(lookX, lookY, 0)

  camera.near = Math.max(0.05, dist * 0.05)
  camera.far = dist * 12
  camera.updateProjectionMatrix()

  charRoot.rotation.y = prevYaw
  charRoot.updateMatrixWorld(true)
}

async function loadCharacter() {
  const seq = ++loadSeq
  loading.value = true
  failed.value = false
  targetYaw = 0
  currentYaw = 0
  if (!THREE_MOD || !scene || disposed) return

  if (charRoot) {
    scene.remove(charRoot)
    charRoot = null
  }
  baseRoot = null
  loadedAnimations = []
  currentIdleName = ''
  if (mixer) {
    mixer.stopAllAction()
    mixer = null
  }
  baseSkeleton = null
  baseBoneMap.clear()
  clearAttachments()

  const id = pickModelId()
  try {
    let gltf
    try {
      gltf = await loadGltf(`/assets/models/characters/ref_${id}.glb`)
    } catch {
      gltf = await loadGltf('/assets/models/characters/ref_14717.glb')
    }
    if (seq !== loadSeq || disposed || !cloneSkeleton) return
    const root = cloneSkeleton(gltf.scene)
    const pivot = new THREE_MOD.Group()
    pivot.add(root)
    scene.add(pivot)
    charRoot = pivot
    baseRoot = root

    root.traverse((obj: any) => {
      if (obj.isBone && obj.name) baseBoneMap.set(normBoneName(obj.name), obj)
      if (obj.isMesh) obj.frustumCulled = false
      if (!baseSkeleton && obj.isSkinnedMesh && obj.skeleton) {
        baseSkeleton = obj.skeleton
      }
    })

    if (gltf.animations && gltf.animations.length > 0) {
      loadedAnimations = gltf.animations
      mixer = new THREE_MOD.AnimationMixer(root)
      playIdleAnimation(true)
    }

    frameCharacter()
    await applyEquipment(seq)
    if (seq === loadSeq) loading.value = false
  } catch {
    if (seq === loadSeq) {
      loading.value = false
      failed.value = true
    }
  }
}

function animate(now: number) {
  if (disposed) return
  rafId = requestAnimationFrame(animate)
  if (!isVisible || document.hidden) return
  const interval = props.compact ? 66 : isDragging || spinDir !== 0 ? 16 : 33
  if (now - lastDraw < interval) return
  lastDraw = now

  const dt = lastTickMs > 0 ? Math.min(0.1, (now - lastTickMs) / 1000) : 0.016
  lastTickMs = now
  elapsedSec += dt

  if (props.autoRotate && !isDragging && spinDir === 0) targetYaw += dt * 0.35
  if (spinDir !== 0) targetYaw += spinDir * dt * 2.1
  currentYaw += (targetYaw - currentYaw) * Math.min(1, dt * 12)
  if (charRoot) charRoot.rotation.y = currentYaw
  if (mixer) mixer.update(dt)
  if (charRoot) charRoot.updateMatrixWorld(true)
  for (const u of activeGlowUniforms) u.value = elapsedSec
  if (activeEfps.length) updateActiveEfps(dt)
  if (renderer && scene && camera) renderer.render(scene, camera)
}

function onResize() {
  if (!containerRef.value || !renderer || !camera) return
  const w = Math.max(1, containerRef.value.clientWidth)
  const h = Math.max(1, containerRef.value.clientHeight)
  renderer.setSize(w, h, false)
  camera.aspect = w / h
  camera.updateProjectionMatrix()
  frameCharacter()
}

onMounted(async () => {
  if (!containerRef.value || !canvasRef.value) return
  try {
    const [three, loaderMod, skelUtilsMod] = await Promise.all([
      import('three'),
      import('three/examples/jsm/loaders/GLTFLoader.js'),
      import('three/examples/jsm/utils/SkeletonUtils.js')
    ])
    if (disposed) return
    THREE_MOD = three
    GLTFLoaderClass = loaderMod.GLTFLoader
    cloneSkeleton = skelUtilsMod.clone
    loader = new GLTFLoaderClass()
    lastTickMs = performance.now()
    tmpPos = new three.Vector3()
    tmpQuat = new three.Quaternion()
    tmpRight = new three.Vector3()
    tmpUp = new three.Vector3()
    tmpForward = new three.Vector3()

    scene = new THREE_MOD.Scene()
    efpGroup = new THREE_MOD.Group()
    scene.add(efpGroup)

    const w = Math.max(1, containerRef.value.clientWidth)
    const h = Math.max(1, containerRef.value.clientHeight)
    camera = new THREE_MOD.PerspectiveCamera(30, w / h, 0.1, 100)

    renderer = new THREE_MOD.WebGLRenderer({
      canvas: canvasRef.value,
      alpha: true,
      antialias: !props.compact,
      powerPreference: 'low-power'
    })
    renderer.setPixelRatio(props.compact ? 1 : Math.min(window.devicePixelRatio || 1, 1.5))
    renderer.setSize(w, h, false)
    renderer.outputColorSpace = THREE_MOD.SRGBColorSpace

    const hemi = new THREE_MOD.HemisphereLight(0xfff1cc, 0x1e293b, 1.5)
    scene.add(hemi)
    const key = new THREE_MOD.DirectionalLight(0xffe8b0, 1.85)
    key.position.set(3, 6, 5)
    scene.add(key)
    const rim = new THREE_MOD.DirectionalLight(0x4cc9f0, 0.95)
    rim.position.set(-4, 3, -3)
    scene.add(rim)

    observer = new IntersectionObserver((entries) => {
      isVisible = entries.some((e) => e.isIntersecting)
    })
    observer.observe(containerRef.value)
    window.addEventListener('resize', onResize, { passive: true })

    await loadCharacter()
    rafId = requestAnimationFrame(animate)
  } catch {
    loading.value = false
    failed.value = true
  }
})

watch(
  () => props.modelId,
  () => {
    if (THREE_MOD) loadCharacter()
  }
)

watch(
  [() => props.activeTab, () => props.items],
  () => {
    if (charRoot && THREE_MOD) applyEquipment(loadSeq)
  },
  { deep: true }
)

onBeforeUnmount(() => {
  disposed = true
  if (rafId) cancelAnimationFrame(rafId)
  if (observer) observer.disconnect()
  window.removeEventListener('resize', onResize)
  clearAttachments()
  if (mixer) mixer.stopAllAction()
  if (scene) {
    scene.traverse((obj: any) => {
      if (obj.geometry) obj.geometry.dispose()
      if (obj.material) {
        const mats = Array.isArray(obj.material) ? obj.material : [obj.material]
        for (const m of mats) {
          m?.map?.dispose?.()
          m?.dispose?.()
        }
      }
    })
  }
  renderer?.dispose?.()
  gltfCache.clear()
})
</script>

<style scoped>
.char3d-wrap {
  position: relative;
  width: 100%;
  height: 100%;
  cursor: grab;
  user-select: none;
  touch-action: none;
}
.char3d-wrap.is-compact {
  cursor: pointer;
  pointer-events: none;
}
.char3d-wrap:active {
  cursor: grabbing;
}
.char3d-canvas {
  display: block;
  width: 100%;
  height: 100%;
}
.char3d-state {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  pointer-events: none;
}
.char3d-spinner {
  width: 26px;
  height: 26px;
  border-radius: 50%;
  border: 2px solid rgba(217, 164, 65, 0.25);
  border-top-color: #f5d487;
  animation: c3dSpin 0.8s linear infinite;
}
@keyframes c3dSpin {
  to {
    transform: rotate(360deg);
  }
}
.char3d-err {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.45);
  letter-spacing: 0.05em;
  text-transform: uppercase;
}
.char3d-controls {
  position: absolute;
  bottom: 4px;
  left: 50%;
  transform: translateX(-50%);
  display: flex;
  align-items: center;
  gap: 6px;
  z-index: 4;
}
.char3d-btn {
  width: 22px;
  height: 20px;
  padding: 0;
  border-radius: 4px;
  border: 1px solid rgba(217, 164, 65, 0.42);
  background: rgba(8, 11, 20, 0.82);
  color: #f5d487;
  font-size: 11px;
  font-weight: 800;
  line-height: 1;
  cursor: pointer;
}
.char3d-btn:hover {
  background: rgba(217, 164, 65, 0.22);
}
.char3d-btn-reset {
  width: 28px;
  font-size: 9px;
  letter-spacing: 0.04em;
}
</style>
