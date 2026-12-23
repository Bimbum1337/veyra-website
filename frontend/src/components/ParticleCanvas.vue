<template>
  <canvas ref="canvasRef" class="particle-canvas" aria-hidden="true"></canvas>
</template>

<script setup lang="ts">
import { onMounted, onBeforeUnmount, ref } from 'vue'

const props = withDefaults(defineProps<{ count?: number; opacity?: number }>(), {
  count: 24,
  opacity: 0.65
})

const canvasRef = ref<HTMLCanvasElement | null>(null)
let rafId = 0

interface Ember {
  x: number
  y: number
  s: number
  vx: number
  vy: number
  alpha: number
  spriteIdx: number
  pulse: number
}

onMounted(() => {
  if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    return
  }
  const canvas = canvasRef.value
  if (!canvas) return
  const ctx = canvas.getContext('2d')
  if (!ctx) return

  const palette = ['#F5D487', '#D9A441', '#FFD166', '#4CC9F0', '#FFF6DC']
  const sprites = palette.map((hex) => {
    const off = document.createElement('canvas')
    off.width = 24
    off.height = 24
    const octx = off.getContext('2d')
    if (octx) {
      const grad = octx.createRadialGradient(12, 12, 0, 12, 12, 12)
      grad.addColorStop(0, hex)
      grad.addColorStop(1, 'rgba(0,0,0,0)')
      octx.fillStyle = grad
      octx.fillRect(0, 0, 24, 24)
    }
    return off
  })

  let w = 0
  let h = 0
  let paused = document.hidden
  let lastDraw = 0
  const maxCount = Math.min(props.count, 24)
  const embers: Ember[] = []

  const resize = () => {
    w = Math.max(1, Math.floor(window.innerWidth * 0.5))
    h = Math.max(1, Math.floor(window.innerHeight * 0.5))
    canvas.width = w
    canvas.height = h
  }
  resize()

  for (let i = 0; i < maxCount; i++) {
    embers.push({
      x: Math.random() * w,
      y: Math.random() * h,
      s: 4 + Math.random() * 8,
      vx: (Math.random() - 0.5) * 0.2,
      vy: -(0.12 + Math.random() * 0.3),
      alpha: 0.25 + Math.random() * 0.55,
      spriteIdx: i % 8 === 0 ? 3 : i % sprites.length,
      pulse: Math.random() * Math.PI * 2
    })
  }

  const draw = (now: number) => {
    if (paused) {
      rafId = 0
      return
    }
    rafId = requestAnimationFrame(draw)
    if (now - lastDraw < 42) return
    lastDraw = now

    ctx.clearRect(0, 0, w, h)
    for (const p of embers) {
      p.x += p.vx + Math.sin(p.pulse) * 0.08
      p.y += p.vy
      p.pulse += 0.03
      if (p.y < -p.s) {
        p.y = h + p.s
        p.x = Math.random() * w
      }
      if (p.x < -p.s) p.x = w + p.s
      if (p.x > w + p.s) p.x = -p.s

      ctx.globalAlpha = props.opacity * p.alpha * (0.7 + 0.3 * Math.sin(p.pulse))
      ctx.drawImage(sprites[p.spriteIdx], p.x - p.s * 0.5, p.y - p.s * 0.5, p.s, p.s)
    }
  }

  const onVisibility = () => {
    paused = document.hidden
    if (!paused && rafId === 0) {
      lastDraw = 0
      rafId = requestAnimationFrame(draw)
    } else if (paused && rafId !== 0) {
      cancelAnimationFrame(rafId)
      rafId = 0
    }
  }

  window.addEventListener('resize', resize, { passive: true })
  document.addEventListener('visibilitychange', onVisibility)
  if (!paused) rafId = requestAnimationFrame(draw)

  onBeforeUnmount(() => {
    if (rafId !== 0) cancelAnimationFrame(rafId)
    window.removeEventListener('resize', resize)
    document.removeEventListener('visibilitychange', onVisibility)
  })
})
</script>

<style scoped>
.particle-canvas {
  position: fixed;
  inset: 0;
  width: 100vw;
  height: 100vh;
  pointer-events: none;
  z-index: 1;
}
</style>
