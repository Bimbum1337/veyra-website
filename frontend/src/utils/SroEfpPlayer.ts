/**
 * 1:1 TypeScript + Three.js port of Silkroad Online's EFP particle system
 * (EffectMath.cs, EffectDefs.cs, EffectInstance.cs, EffectGeometry.cs).
 */

export interface M3 {
  a: number; b: number; c: number
  d: number; e: number; f: number
  g: number; h: number; i: number
}

const M3_ID: M3 = { a: 1, b: 0, c: 0, d: 0, e: 1, f: 0, g: 0, h: 0, i: 1 }

function m3FromRows(m: number[], o = 0): M3 {
  return {
    a: m[o], b: m[o + 1], c: m[o + 2],
    d: m[o + 3], e: m[o + 4], f: m[o + 5],
    g: m[o + 6], h: m[o + 7], i: m[o + 8]
  }
}

function m3FromBasis(r0x: number, r0y: number, r0z: number, r1x: number, r1y: number, r1z: number, r2x: number, r2y: number, r2z: number): M3 {
  return { a: r0x, b: r0y, c: r0z, d: r1x, e: r1y, f: r1z, g: r2x, h: r2y, i: r2z }
}

function m3FromQuat(qx: number, qy: number, qz: number, qw: number): M3 {
  const xx = qx * qx, yy = qy * qy, zz = qz * qz
  const xy = qx * qy, xz = qx * qz, yz = qy * qz
  const wx = qw * qx, wy = qw * qy, wz = qw * qz
  return {
    a: 1 - 2 * (yy + zz), b: 2 * (xy + wz), c: 2 * (xz - wy),
    d: 2 * (xy - wz), e: 1 - 2 * (xx + zz), f: 2 * (yz + wx),
    g: 2 * (xz + wy), h: 2 * (yz - wx), i: 1 - 2 * (xx + yy)
  }
}

function m3MulVec(vx: number, vy: number, vz: number, m: M3): [number, number, number] {
  return [
    vx * m.a + vy * m.d + vz * m.g,
    vx * m.b + vy * m.e + vz * m.h,
    vx * m.c + vy * m.f + vz * m.i
  ]
}

function m3Mul(x: M3, y: M3): M3 {
  return {
    a: x.a * y.a + x.b * y.d + x.c * y.g,
    b: x.a * y.b + x.b * y.e + x.c * y.h,
    c: x.a * y.c + x.b * y.f + x.c * y.i,
    d: x.d * y.a + x.e * y.d + x.f * y.g,
    e: x.d * y.b + x.e * y.e + x.f * y.h,
    f: x.d * y.c + x.e * y.f + x.f * y.i,
    g: x.g * y.a + x.h * y.d + x.i * y.g,
    h: x.g * y.b + x.h * y.e + x.i * y.h,
    i: x.g * y.c + x.h * y.f + x.i * y.i
  }
}

function m3Inv(m: M3): M3 {
  const ca = m.e * m.i - m.f * m.h
  const cb = -(m.d * m.i - m.f * m.g)
  const cc = m.d * m.h - m.e * m.g
  const det = m.a * ca + m.b * cb + m.c * cc
  if (Math.abs(det) < 1e-12) return M3_ID
  const inv = 1 / det
  return {
    a: ca * inv,
    b: -(m.b * m.i - m.c * m.h) * inv,
    c: (m.b * m.f - m.c * m.e) * inv,
    d: cb * inv,
    e: (m.a * m.i - m.c * m.g) * inv,
    f: -(m.a * m.f - m.c * m.d) * inv,
    g: cc * inv,
    h: -(m.a * m.h - m.b * m.g) * inv,
    i: (m.a * m.e - m.b * m.d) * inv
  }
}

function m3RotZ(angle: number): M3 {
  const s = Math.sin(angle), c = Math.cos(angle)
  return { a: c, b: s, c: 0, d: -s, e: c, f: 0, g: 0, h: 0, i: 1 }
}

function m3RotY(angle: number): M3 {
  const s = Math.sin(angle), c = Math.cos(angle)
  return { a: c, b: 0, c: s, d: 0, e: 1, f: 0, g: -s, h: 0, i: c }
}

interface EfpEmitterDef {
  start: number
  duration: number
  interval: number
  cap: number
  rate: number
}

interface EfpOpDef {
  code: number
  data: number[]
  matrix: M3
  matrices: M3[]
  colors: Uint8Array[]
  vectors: [number, number, number][]
  uvs: [number, number, number, number][]
}

export interface EfpNodeDef {
  name: string
  life: number
  ext: number
  view: number
  render: number
  cull: number
  srcBlend: number
  dstBlend: number
  emitters: EfpEmitterDef[]
  texName: string | null
  trackRotation: boolean
  trackPosition: boolean
  followRotPosDepth: number
  followRotDepth: number
  followVelDepth: number
  applyRotVel: boolean
  followPosDepth: number
  spinShape: boolean
  ops: EfpOpDef[]
  frameIndex: number[]
  framePairs: number[]
  children: EfpNodeDef[]
  parent: EfpNodeDef | null
  index: number
  additive: boolean
}

export interface EfpDef {
  name: string
  headScale: number
  frames: number
  loops: boolean
  root: EfpNodeDef
  nodes: EfpNodeDef[]
}

function baseNamePng(texPath: string): string {
  const clean = texPath.replace(/\\/g, '/')
  const idx = clean.lastIndexOf('/')
  return (idx >= 0 ? clean.slice(idx + 1) : clean).toLowerCase()
}

function buildNode(j: any, parent: EfpNodeDef | null, all: EfpNodeDef[]): EfpNodeDef {
  const rs = Array.isArray(j.rs) && j.rs.length >= 9 ? j.rs : [1, 5, 2, 2, 0, 4, 2, 0, 4]
  const fl = Array.isArray(j.fl) && j.fl.length >= 8 ? j.fl : [0, 0, 0, 0, 0, 0, 0, 0]
  const n: EfpNodeDef = {
    name: String(j.n || ''),
    life: Math.max(0, Number(j.life || 0)),
    ext: Number(j.ext || 0),
    view: Number(j.view || 0),
    render: Number(j.render || 0),
    cull: Number(rs[0]),
    srcBlend: Number(rs[1]),
    dstBlend: Number(rs[2]),
    emitters: Array.isArray(j.emit)
      ? j.emit.map((e: number[]) => ({
          start: Number(e[0]),
          duration: Number(e[1]),
          interval: Number(e[2]),
          cap: Number(e[3]),
          rate: Number(e[4])
        }))
      : [],
    texName: Array.isArray(j.tex) && j.tex.length > 0 ? baseNamePng(String(j.tex[0])) : null,
    trackRotation: Number(fl[0]) !== 0,
    trackPosition: Number(fl[1]) !== 0,
    followRotPosDepth: Number(fl[2]),
    followRotDepth: Number(fl[3]),
    followVelDepth: Number(fl[4]),
    applyRotVel: Number(fl[5]) !== 0,
    followPosDepth: Number(fl[6]),
    spinShape: Number(fl[7]) !== 0,
    ops: [],
    frameIndex: [],
    framePairs: [],
    children: [],
    parent,
    index: all.length,
    additive: Number(rs[2]) !== 6
  }
  all.push(n)

  if (Array.isArray(j.ops)) {
    const frames: (number[] | null)[] = new Array(Math.max(0, n.life)).fill(null)
    for (let i = 0; i < j.ops.length; i++) {
      const o = j.ops[i] as number[]
      const code = Number(o[0])
      const first = Number(o[1])
      const step = Number(o[2])
      const last = Number(o[3])
      const count = Number(o[4])
      const restLen = o.length - 5
      const op: EfpOpDef = {
        code,
        data: [],
        matrix: M3_ID,
        matrices: [],
        colors: [],
        vectors: [],
        uvs: []
      }
      if (code === 79) {
        for (let k = 0; k < restLen; k++) {
          const c = Number(o[5 + k]) >>> 0
          op.colors.push(new Uint8Array([(c >>> 16) & 255, (c >>> 8) & 255, c & 255, (c >>> 24) & 255]))
        }
      } else {
        for (let k = 0; k < restLen; k++) op.data.push(Number(o[5 + k]))
      }
      const d = op.data
      if (code >= 15 && code <= 18) {
        for (let k = 0; k + 8 < d.length; k += 9) op.matrices.push(m3FromRows(d, k))
      } else if ((code <= 14 || code === 80 || code === 81) && d.length >= 9) {
        op.matrix = m3FromRows(d, 0)
      } else if (code === 77) {
        for (let k = 0; k + 2 < d.length; k += 3) op.vectors.push([d[k], d[k + 1], d[k + 2]])
      } else if (code === 76) {
        for (let k = 0; k + 3 < d.length; k += 4) op.uvs.push([d[k], d[k + 1], d[k + 2], d[k + 3]])
      }
      n.ops.push(op)

      if (count <= 0 || step < 0.000001) continue
      const written = new Map<number, number>()
      let idx = 0
      for (let f = first; f <= last && idx < 100000; f += step) {
        written.set(Math.trunc(f), Math.min(idx, count - 1))
        idx++
      }
      const sortedKeys = Array.from(written.keys()).sort((a, b) => a - b)
      for (const fk of sortedKeys) {
        if (fk < 0 || fk >= frames.length) continue
        if (!frames[fk]) frames[fk] = []
        frames[fk]!.push(i, written.get(fk)!)
      }
    }
    const flat: number[] = []
    n.frameIndex = new Array(frames.length + 1)
    for (let f = 0; f < frames.length; f++) {
      n.frameIndex[f] = flat.length
      const list = frames[f]
      if (list) for (let k = 0; k < list.length; k++) flat.push(list[k])
    }
    n.frameIndex[frames.length] = flat.length
    n.framePairs = flat
  }

  if (Array.isArray(j.kids)) {
    n.children = j.kids.map((k: any) => buildNode(k, n, all))
  }
  return n
}

export function parseEfpDef(json: any): EfpDef | null {
  if (!json || !json.root) return null
  const nodes: EfpNodeDef[] = []
  const root = buildNode(json.root, null, nodes)
  const hs = Number(json.hs || 1)
  return {
    name: String(json.name || ''),
    headScale: hs <= 0 ? 1 : hs,
    frames: Number(json.frames || 0),
    loops: Boolean(json.loops),
    root,
    nodes
  }
}

interface EfpParticle {
  node: EfpNodeDef | null
  group: number
  age: number
  alive: boolean
  killed: boolean
  rotated: boolean
  refs: number
  nodePrev: number
  nodeNext: number
  sibPrev: number
  sibNext: number
  px: number; py: number; pz: number
  ppx: number; ppy: number; ppz: number
  vx: number; vy: number; vz: number
  rot: M3
  delta: M3
  rotVel: M3
  shapeRot: M3
  shapeVel: M3
  sx: number; sy: number; sz: number
  r: number; g: number; b: number; a: number
  uvx: number; uvy: number; uvw: number; uvh: number
}

interface EfpGroup {
  node: EfpNodeDef | null
  owner: number
  used: boolean
  emitting: boolean
  done: boolean
  accum: number
  count: number
  head: number
  tail: number
  followPos: number
  followRotPos: number
  followRot: number
  followVel: number
}

function makeParticle(): EfpParticle {
  return {
    node: null, group: -1, age: 0, alive: false, killed: false, rotated: false, refs: 0,
    nodePrev: -1, nodeNext: -1, sibPrev: -1, sibNext: -1,
    px: 0, py: 0, pz: 0, ppx: 0, ppy: 0, ppz: 0, vx: 0, vy: 0, vz: 0,
    rot: { ...M3_ID }, delta: { ...M3_ID }, rotVel: { ...M3_ID },
    shapeRot: { ...M3_ID }, shapeVel: { ...M3_ID },
    sx: 1, sy: 1, sz: 1, r: 255, g: 255, b: 255, a: 255,
    uvx: 0, uvy: 0, uvw: 1, uvh: 1
  }
}

function makeGroup(): EfpGroup {
  return {
    node: null, owner: -1, used: false, emitting: false, done: false,
    accum: 0, count: 0, head: -1, tail: -1,
    followPos: -1, followRotPos: -1, followRot: -1, followVel: -1
  }
}

const MAX_PARTICLES = 256
const MAX_GROUPS = 384
const STEP_SECONDS = 1 / 30

export class SroEfpInstance {
  readonly def: EfpDef
  readonly scale: number
  readonly particles: EfpParticle[] = []
  readonly groups: EfpGroup[] = []
  private groupsByNode: number[][] = []
  private nodeHead: number[] = []
  private nodeTail: number[] = []
  private freeSlots: number[] = []
  private freeGroups: number[] = []
  private slotTop = 1
  private groupTop = 0
  private accum = 0
  private killList: number[] = []

  constructor(def: EfpDef, scale: number) {
    this.def = def
    this.scale = scale > 0 ? scale : 1
    this.groupsByNode = def.nodes.map(() => [])
    this.nodeHead = def.nodes.map(() => -1)
    this.nodeTail = def.nodes.map(() => -1)
    const p0 = makeParticle()
    p0.alive = true
    p0.age = -1
    p0.refs = 1
    this.particles.push(p0)
    this.newGroup(def.root, 0)
  }

  get spaceScale(): number {
    return this.scale * this.def.headScale
  }

  private allocSlot(): number {
    if (this.freeSlots.length > 0) return this.freeSlots.pop()!
    if (this.slotTop >= MAX_PARTICLES) return -1
    const idx = this.slotTop++
    if (idx >= this.particles.length) this.particles.push(makeParticle())
    return idx
  }

  private allocGroup(): number {
    if (this.freeGroups.length > 0) return this.freeGroups.pop()!
    if (this.groupTop >= MAX_GROUPS) return -1
    const idx = this.groupTop++
    if (idx >= this.groups.length) this.groups.push(makeGroup())
    return idx
  }

  private followAncestor(node: EfpNodeDef, owner: number, depth: number): number {
    if (depth <= 0 || owner <= 0) return -1
    let cur = owner
    let d = depth
    while (d > 1 && cur > 0) {
      const g = this.groups[this.particles[cur].group]
      if (!g) return -1
      cur = g.owner
      d--
    }
    if (cur <= 0) return -1
    this.particles[cur].refs++
    return cur
  }

  private unref(idx: number) {
    if (idx <= 0) return
    const p = this.particles[idx]
    if (!p) return
    p.refs--
    if (p.refs <= 0 && !p.alive && p.node !== null) {
      p.node = null
      this.freeSlots.push(idx)
    }
  }

  private newGroup(node: EfpNodeDef, owner: number): number {
    const gi = this.allocGroup()
    if (gi < 0) return -1
    const g = this.groups[gi]
    g.node = node
    g.owner = owner
    g.used = true
    g.emitting = true
    g.done = false
    g.accum = 0
    g.count = 0
    g.head = -1
    g.tail = -1
    g.followPos = this.followAncestor(node, owner, node.followPosDepth)
    g.followRotPos = this.followAncestor(node, owner, node.followRotPosDepth)
    g.followRot = this.followAncestor(node, owner, node.followRotDepth)
    g.followVel = this.followAncestor(node, owner, node.followVelDepth)
    this.particles[owner].refs++
    this.groupsByNode[node.index].push(gi)
    return gi
  }

  private spawn(gi: number): number {
    const g = this.groups[gi]
    const node = g.node
    if (!node) return -1
    const e = this.allocSlot()
    if (e < 0) return -1
    const p = this.particles[e]
    p.node = node
    p.group = gi
    p.age = 0
    p.alive = true
    p.killed = false
    p.rotated = false
    p.refs = 0
    p.px = 0; p.py = 0; p.pz = 0
    p.ppx = 0; p.ppy = 0; p.ppz = 0
    p.vx = 0; p.vy = 0; p.vz = 0
    p.rot = { ...M3_ID }
    p.delta = { ...M3_ID }
    p.rotVel = { ...M3_ID }
    p.shapeRot = { ...M3_ID }
    p.shapeVel = { ...M3_ID }
    p.sx = 1; p.sy = 1; p.sz = 1
    p.r = 255; p.g = 255; p.b = 255; p.a = 255
    p.uvx = 0; p.uvy = 0; p.uvw = 1; p.uvh = 1

    const ni = node.index
    p.nodePrev = this.nodeTail[ni]
    p.nodeNext = -1
    if (p.nodePrev >= 0) this.particles[p.nodePrev].nodeNext = e
    else this.nodeHead[ni] = e
    this.nodeTail[ni] = e

    p.sibPrev = g.tail
    p.sibNext = -1
    if (p.sibPrev >= 0) this.particles[p.sibPrev].sibNext = e
    else g.head = e
    g.tail = e
    g.count++

    for (let c = 0; c < node.children.length; c++) {
      this.newGroup(node.children[c], e)
    }
    return e
  }

  private maybeFreeGroup(gi: number) {
    const g = this.groups[gi]
    if (!g.used || g.emitting || g.count > 0 || !g.node) return
    const list = this.groupsByNode[g.node.index]
    const at = list.indexOf(gi)
    if (at >= 0) list.splice(at, 1)
    g.used = false
    g.node = null
    this.unref(g.followPos)
    this.unref(g.followRotPos)
    this.unref(g.followRot)
    this.unref(g.followVel)
    this.unref(g.owner)
    g.followPos = -1; g.followRotPos = -1; g.followRot = -1; g.followVel = -1; g.owner = -1
    this.freeGroups.push(gi)
  }

  private destroy(e: number) {
    const p = this.particles[e]
    const node = p.node
    if (!node) return
    const ni = node.index
    const gi = p.group
    if (p.nodePrev >= 0) this.particles[p.nodePrev].nodeNext = p.nodeNext
    else this.nodeHead[ni] = p.nodeNext
    if (p.nodeNext >= 0) this.particles[p.nodeNext].nodePrev = p.nodePrev
    else this.nodeTail[ni] = p.nodePrev

    const g = this.groups[gi]
    g.accum = Math.max(0, g.accum - 1)
    g.count--
    if (p.sibPrev >= 0) this.particles[p.sibPrev].sibNext = p.sibNext
    else g.head = p.sibNext
    if (p.sibNext >= 0) this.particles[p.sibNext].sibPrev = p.sibPrev
    else g.tail = p.sibPrev

    p.alive = false
    p.killed = false

    for (let c = 0; c < node.children.length; c++) {
      const list = this.groupsByNode[node.children[c].index]
      for (let i = list.length - 1; i >= 0; i--) {
        const cg = list[i]
        if (this.groups[cg].owner !== e || !this.groups[cg].emitting) continue
        this.groups[cg].emitting = false
        this.maybeFreeGroup(cg)
      }
    }
    this.maybeFreeGroup(gi)
    if (p.refs <= 0 && p.node !== null) {
      p.node = null
      this.freeSlots.push(e)
    }
  }

  step(dtSec: number, ax: number, ay: number, az: number, qx: number, qy: number, qz: number, qw: number) {
    const p0 = this.particles[0]
    p0.ppx = p0.px; p0.ppy = p0.py; p0.ppz = p0.pz
    p0.px = ax; p0.py = ay; p0.pz = az
    p0.delta = m3Inv(p0.rot)
    p0.rot = m3FromQuat(qx, qy, qz, qw)
    p0.delta = m3Mul(p0.delta, p0.rot)
    p0.rotated = true

    this.accum += Math.min(dtSec, 0.12)
    let ticks = 0
    while (this.accum >= STEP_SECONDS && ticks < 4) {
      this.accum -= STEP_SECONDS
      this.tick()
      ticks++
    }
  }

  private tick() {
    this.updateNode(this.def.root)
    if (this.killList.length > 0) {
      for (let i = 0; i < this.killList.length; i++) this.destroy(this.killList[i])
      this.killList.length = 0
    }
  }

  private emitGroup(gi: number) {
    const g = this.groups[gi]
    const node = g.node
    if (!g.used || !g.emitting || !node) return
    const owner = this.particles[g.owner]
    const ownerAge = owner.age < 0 ? 0 : owner.age
    for (let i = 0; i < node.emitters.length; i++) {
      const em = node.emitters[i]
      if (ownerAge < em.start) continue
      const rel = ownerAge - em.start
      if (em.duration > 0 && rel >= em.duration) continue
      if (em.interval > 0 && rel % em.interval !== 0) continue
      if (g.count >= em.cap) continue
      g.accum += em.rate
      while (g.accum >= 1 && g.count < em.cap) {
        if (this.spawn(gi) < 0) break
        g.accum -= 1
      }
      if (ownerAge === em.start && em.rate < 1 && g.count === 0) {
        this.spawn(gi)
      }
    }
  }

  private follow(p: EfpParticle, g: EfpGroup) {
    if (g.followRotPos >= 0) {
      const f = this.particles[g.followRotPos]
      if (f.rotated) {
        const [rx, ry, rz] = m3MulVec(p.px - f.ppx, p.py - f.ppy, p.pz - f.ppz, f.delta)
        p.px = rx + f.ppx; p.py = ry + f.ppy; p.pz = rz + f.ppz
      }
    }
    if (g.followRot >= 0) {
      const f = this.particles[g.followRot]
      if (f.rotated) {
        p.rot = m3Mul(p.rot, f.delta)
        p.rotated = true
      }
    }
    if (g.followVel >= 0) {
      const f = this.particles[g.followVel]
      if (f.rotated) {
        const [vx, vy, vz] = m3MulVec(p.vx, p.vy, p.vz, f.delta)
        p.vx = vx; p.vy = vy; p.vz = vz
      }
    }
  }

  private updateNode(node: EfpNodeDef) {
    const ni = node.index
    const gList = this.groupsByNode[ni]
    for (let i = 0; i < gList.length; i++) this.emitGroup(gList[i])

    for (let e = this.nodeHead[ni]; e >= 0; e = this.particles[e].nodeNext) {
      const p = this.particles[e]
      const g = this.groups[p.group]
      if (node.trackRotation) p.delta = { ...p.rot }
      if (node.trackPosition) { p.ppx = p.px; p.ppy = p.py; p.ppz = p.pz }
      p.rotated = false
      this.follow(p, g)
      if (node.applyRotVel) {
        p.rot = m3Mul(p.rot, p.rotVel)
        p.rotated = true
      }
      if (g.followPos >= 0) {
        const f = this.particles[g.followPos]
        p.px += f.px - f.ppx
        p.py += f.py - f.ppy
        p.pz += f.pz - f.ppz
      }
      p.px += p.vx; p.py += p.vy; p.pz += p.vz
      if (node.spinShape) p.shapeRot = m3Mul(p.shapeVel, p.shapeRot)
    }

    const index = node.frameIndex
    if (index.length > 0) {
      const pairs = node.framePairs
      for (let e = this.nodeHead[ni]; e >= 0; e = this.particles[e].nodeNext) {
        const p = this.particles[e]
        const age = p.age
        if (age < 0 || age >= index.length - 1) continue
        for (let i = index[age]; i < index[age + 1]; i += 2) {
          this.execOp(p, node.ops[pairs[i]], pairs[i + 1])
        }
      }
    }

    if (node.trackRotation) {
      for (let e = this.nodeHead[ni]; e >= 0; e = this.particles[e].nodeNext) {
        const p = this.particles[e]
        p.delta = m3Mul(m3Inv(p.delta), p.rot)
      }
    }

    const life = node.life
    for (let e = this.nodeHead[ni]; e >= 0; e = this.particles[e].nodeNext) {
      const p = this.particles[e]
      if (p.killed) continue
      if (node.ext === 1) {
        p.age++
        if (life > 0 && p.age >= life) p.age %= life
      } else if (node.ext === 2) {
        if (p.age !== 1) p.age++
        if (life === 0) p.killed = true
      } else {
        p.age++
        if (p.age >= life) {
          if (node.parent === null) {
            p.age = 0
          } else {
            p.age = Math.max(0, life - 1)
            p.killed = true
          }
        }
      }
      if (p.killed) this.killList.push(e)
    }

    for (let c = 0; c < node.children.length; c++) this.updateNode(node.children[c])
  }

  private cone(d: number[]): [number, number, number] {
    const y = Math.random() * (d[1] - d[0]) + d[0]
    const [x1, y1, z1] = m3MulVec(0, y, 0, m3RotZ(Math.random() * d[2]))
    return m3MulVec(x1, y1, z1, m3RotY(Math.random() * Math.PI * 2))
  }

  private ball(): [number, number, number] {
    let x = 0, y = 0, z = 0
    do {
      x = (Math.random() - 0.5) * 2
      y = (Math.random() - 0.5) * 2
      z = (Math.random() - 0.5) * 2
    } while (x * x + y * y + z * z > 1)
    return [x, y, z]
  }

  private sampleGraph(d: number[], t: number, fx: number, fy: number, fz: number): [number, number, number] {
    if (d.length < 6) return [fx, fy, fz]
    const n = Math.floor((d.length - 2) / 4)
    if (t < d[0]) return [d[3], d[4], d[5]]
    const last = 2 + (n - 1) * 4
    if (t >= d[1]) return [d[last + 1], d[last + 2], d[last + 3]]
    let prev = 0
    for (let cur = 0; cur < n; cur++) {
      const tp = d[2 + prev * 4]
      const tc = d[2 + cur * 4]
      if (t === tp) return [d[2 + prev * 4 + 1], d[2 + prev * 4 + 2], d[2 + prev * 4 + 3]]
      if (t < tc) {
        const span = tc - tp
        if (span <= 0) return [d[2 + cur * 4 + 1], d[2 + cur * 4 + 2], d[2 + cur * 4 + 3]]
        const wb = (t - tp) / span
        const wa = 1 - wb
        return [
          d[2 + cur * 4 + 1] * wb + d[2 + prev * 4 + 1] * wa,
          d[2 + cur * 4 + 2] * wb + d[2 + prev * 4 + 2] * wa,
          d[2 + cur * 4 + 3] * wb + d[2 + prev * 4 + 3] * wa
        ]
      }
      prev = cur
    }
    return [fx, fy, fz]
  }

  private execOp(p: EfpParticle, op: EfpOpDef, k: number) {
    const parent = this.particles[this.groups[p.group].owner]
    const link = p.sibPrev
    const d = op.data
    let code = op.code

    if (code <= 18) {
      let m: M3
      if (code >= 15) {
        if (op.matrices.length === 0) return
        m = op.matrices[Math.min(k, op.matrices.length - 1)]
        code -= 15
      } else {
        m = op.matrix
        if (code === 4 || code === 9 || code === 14) { p.rotVel = m; return }
        code = code >= 10 ? code - 10 : code >= 5 ? code - 5 : code
      }
      if (code === 0) p.rot = m
      else if (code === 1) p.rot = m3Mul(m, p.rot)
      else if (code === 2) p.rot = m3Mul(m, parent.rot)
      else if (code === 3 && link >= 0) p.rot = m3Mul(m, this.particles[link].rot)
      p.rotated = true
      return
    }

    if (code <= 57) {
      if (code >= 55) {
        const [bx, by, bz] = this.ball()
        const vx = bx * d[0], vy = by * d[1], vz = bz * d[2]
        if (code === 55) { p.px += vx; p.py += vy; p.pz += vz }
        else if (code === 56) { p.px = parent.px + vx; p.py = parent.py + vy; p.pz = parent.pz + vz }
        else if (link >= 0) {
          const lp = this.particles[link]
          p.px = lp.px + vx; p.py = lp.py + vy; p.pz = lp.pz + vz
        }
        return
      }
      let mode = 0
      let vx = 0, vy = 0, vz = 0
      if (code <= 30) { mode = code - 19; vx = d[0]; vy = d[1]; vz = d[2] }
      else if (code <= 42) { mode = code - 31; [vx, vy, vz] = this.cone(d) }
      else {
        mode = code - 43
        if (d.length < 3) return
        const o = Math.min(k, Math.floor(d.length / 3) - 1) * 3
        vx = d[o]; vy = d[o + 1]; vz = d[o + 2]
      }
      const basis = mode % 3
      const frame = Math.floor(mode / 3)
      if ((basis === 2 || frame === 3) && link < 0) return
      if (frame === 1) [vx, vy, vz] = m3MulVec(vx, vy, vz, p.rot)
      else if (frame === 2) [vx, vy, vz] = m3MulVec(vx, vy, vz, parent.rot)
      else if (frame === 3) [vx, vy, vz] = m3MulVec(vx, vy, vz, this.particles[link].rot)
      if (basis === 1) { p.px = parent.px; p.py = parent.py; p.pz = parent.pz }
      else if (basis === 2) {
        const lp = this.particles[link]
        p.px = lp.px; p.py = lp.py; p.pz = lp.pz
      }
      p.px += vx; p.py += vy; p.pz += vz
      return
    }

    if (code <= 73) {
      const family = code <= 61 ? 0 : code <= 65 ? 1 : code <= 69 ? 2 : 3
      let mode = code - (family === 0 ? 58 : family === 1 ? 62 : family === 2 ? 66 : 70)
      if (mode === 3 && link < 0) return
      if (family === 3 && mode === 0) {
        const [cx, cy, cz] = this.cone(d)
        p.vx += cx; p.vy += cy; p.vz += cz
        mode = 1
      }
      let [vx, vy, vz] = (family === 1 || family === 3) ? this.cone(d) : [d[0], d[1], d[2]]
      if (mode === 1) [vx, vy, vz] = m3MulVec(vx, vy, vz, p.rot)
      else if (mode === 2) [vx, vy, vz] = m3MulVec(vx, vy, vz, parent.rot)
      else if (mode === 3) [vx, vy, vz] = m3MulVec(vx, vy, vz, this.particles[link].rot)
      if (family <= 1) { p.vx = vx; p.vy = vy; p.vz = vz }
      else { p.vx += vx; p.vy += vy; p.vz += vz }
      return
    }

    if (code === 76 && op.uvs.length > 0) {
      const u = op.uvs[Math.min(k, op.uvs.length - 1)]
      p.uvx = u[0]; p.uvy = u[1]; p.uvw = u[2]; p.uvh = u[3]
    } else if (code === 77 && op.vectors.length > 0) {
      const v = op.vectors[Math.min(k, op.vectors.length - 1)]
      p.sx = v[0]; p.sy = v[1]; p.sz = v[2]
    } else if (code === 78) {
      const [sx, sy, sz] = this.sampleGraph(d, Math.random(), p.sx, p.sy, p.sz)
      p.sx = sx; p.sy = sy; p.sz = sz
    } else if (code === 79 && op.colors.length > 0) {
      const c = op.colors[Math.min(k, op.colors.length - 1)]
      p.r = c[0]; p.g = c[1]; p.b = c[2]; p.a = c[3]
    } else if (code === 80) {
      p.shapeRot = op.matrix
    } else if (code === 81) {
      p.shapeVel = op.matrix
    }
  }
}

const PLATE_CORNERS: [number, number, number][] = [
  [-0.5, 0.5, 0],
  [0.5, 0.5, 0],
  [0.5, -0.5, 0],
  [-0.5, -0.5, 0]
]

interface NodeBatchMesh {
  node: EfpNodeDef
  mesh: any
  maxQuads: number
  positions: Float32Array
  colors: Float32Array
  uvs: Float32Array
  indices: Uint16Array
}

export class SroEfpRenderer {
  readonly instance: SroEfpInstance
  readonly group: any
  private batches: NodeBatchMesh[] = []

  constructor(
    three: typeof import('three'),
    def: EfpDef,
    scale: number,
    getTex: (pngName: string) => any,
    maxQuadsPerNode = 48
  ) {
    this.instance = new SroEfpInstance(def, scale)
    this.group = new three.Group()
    for (const node of def.nodes) {
      if (node.render !== 1 || !node.texName) continue
      const tex = getTex(node.texName)
      const positions = new Float32Array(maxQuadsPerNode * 4 * 3)
      const colors = new Float32Array(maxQuadsPerNode * 4 * 3)
      const uvs = new Float32Array(maxQuadsPerNode * 4 * 2)
      const indices = new Uint16Array(maxQuadsPerNode * 6)
      for (let q = 0; q < maxQuadsPerNode; q++) {
        const v0 = q * 4
        const i0 = q * 6
        indices[i0] = v0
        indices[i0 + 1] = v0 + 1
        indices[i0 + 2] = v0 + 2
        indices[i0 + 3] = v0
        indices[i0 + 4] = v0 + 2
        indices[i0 + 5] = v0 + 3
      }
      const geom = new three.BufferGeometry()
      geom.setAttribute('position', new three.BufferAttribute(positions, 3))
      geom.setAttribute('color', new three.BufferAttribute(colors, 3))
      geom.setAttribute('uv', new three.BufferAttribute(uvs, 2))
      geom.setIndex(new three.BufferAttribute(indices, 1))
      geom.setDrawRange(0, 0)
      const mat = new three.MeshBasicMaterial({
        map: tex,
        vertexColors: true,
        transparent: true,
        opacity: 1,
        depthWrite: false,
        side: three.DoubleSide,
        blending: node.additive ? three.AdditiveBlending : three.NormalBlending
      })
      const mesh = new three.Mesh(geom, mat)
      mesh.frustumCulled = false
      mesh.renderOrder = node.additive ? 20 : 10
      this.group.add(mesh)
      this.batches.push({ node, mesh, maxQuads: maxQuadsPerNode, positions, colors, uvs, indices })
    }
  }

  update(
    dtSec: number,
    ax: number, ay: number, az: number,
    qx: number, qy: number, qz: number, qw: number,
    rx: number, ry: number, rz: number,
    ux: number, uy: number, uz: number,
    fx: number, fy: number, fz: number
  ) {
    this.instance.step(dtSec, 0, 0, 0, qx, qy, qz, qw)
    const billboard = m3FromBasis(rx, ry, rz, ux, uy, uz, fx, fy, fz)
    let flx = fx, flz = fz
    const flLen = Math.hypot(flx, flz)
    if (flLen < 1e-5) { flx = ux; flz = uz }
    const nLen = Math.max(1e-5, Math.hypot(flx, flz))
    flx /= nLen; flz /= nLen
    const yBillboard = m3FromBasis(flz, 0, -flx, 0, 1, 0, flx, 0, flz)
    const space = this.instance.spaceScale
    const parts = this.instance.particles

    for (let bi = 0; bi < this.batches.length; bi++) {
      const b = this.batches[bi]
      let q = 0
      const targetNode = b.node
      for (let i = 1; i < parts.length && q < b.maxQuads; i++) {
        const p = parts[i]
        if (!p.alive || p.node !== targetNode) continue
        if (p.a === 0 && targetNode.srcBlend === 5) continue

        let vm: M3 = p.rot
        if (targetNode.view === 1) vm = billboard
        else if (targetNode.view === 2) vm = yBillboard
        const rMat = m3Mul(p.shapeRot, vm)

        const alpha = p.a / 255
        const cr = (p.r / 255) * alpha
        const cg = (p.g / 255) * alpha
        const cb = (p.b / 255) * alpha

        const vBase = q * 4
        for (let k = 0; k < 4; k++) {
          const c = PLATE_CORNERS[k]
          const [lx, ly, lz] = m3MulVec(c[0] * p.sx, c[1] * p.sy, c[2] * p.sz, rMat)
          const vi = (vBase + k) * 3
          b.positions[vi] = ax + (lx + p.px) * space
          b.positions[vi + 1] = ay + (ly + p.py) * space
          b.positions[vi + 2] = az + (lz + p.pz) * space
          b.colors[vi] = cr
          b.colors[vi + 1] = cg
          b.colors[vi + 2] = cb
        }

        const ui = vBase * 2
        b.uvs[ui] = p.uvx; b.uvs[ui + 1] = 1 - p.uvy
        b.uvs[ui + 2] = p.uvx + p.uvw; b.uvs[ui + 3] = 1 - p.uvy
        b.uvs[ui + 4] = p.uvx + p.uvw; b.uvs[ui + 5] = 1 - (p.uvy + p.uvh)
        b.uvs[ui + 6] = p.uvx; b.uvs[ui + 7] = 1 - (p.uvy + p.uvh)
        q++
      }

      const geom = b.mesh.geometry
      geom.setDrawRange(0, q * 6)
      if (q > 0) {
        geom.getAttribute('position').needsUpdate = true
        geom.getAttribute('color').needsUpdate = true
        geom.getAttribute('uv').needsUpdate = true
      }
    }
  }

  dispose() {
    this.group.parent?.remove(this.group)
    for (const b of this.batches) {
      b.mesh.geometry?.dispose?.()
      b.mesh.material?.dispose?.()
    }
    this.batches = []
  }
}
