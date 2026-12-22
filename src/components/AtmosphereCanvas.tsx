'use client';

import { useEffect, useRef } from 'react';
import { getThemeMeta } from '@/src/lib/constants';
import type { ThemeSlug } from '@/src/types/game';

interface AtmosphereCanvasProps {
  theme: ThemeSlug;
  tension?: number;
  reducedMotion?: boolean;
}

interface Particle {
  x: number;
  y: number;
  vx: number;
  vy: number;
  size: number;
  alpha: number;
}

export function AtmosphereCanvas({
  theme,
  tension = 18,
  reducedMotion = false,
}: AtmosphereCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);

  useEffect(() => {
    if (typeof window === 'undefined') return;
    const osReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const reduced = reducedMotion || osReduced;
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const meta = getThemeMeta(theme);
    const tNorm = Math.max(0, Math.min(1, tension / 100));
    const hotColor = tNorm >= 0.7 ? '#ef4444' : meta.accentHex;
    const speedScale = 1 + tNorm * 1.9;

    let rafId = 0;
    let width = (canvas.width = window.innerWidth);
    let height = (canvas.height = window.innerHeight);

    const handleResize = () => {
      width = canvas.width = window.innerWidth;
      height = canvas.height = window.innerHeight;
    };
    window.addEventListener('resize', handleResize);

    const count = reduced ? 16 : Math.round(32 + tNorm * 28);
    const particles: Particle[] = Array.from({ length: count }, () => ({
      x: Math.random() * width,
      y: Math.random() * height,
      vx: (Math.random() - 0.5) * 0.4 * speedScale,
      vy:
        meta.canvasMode === 'confetti'
          ? (0.35 + Math.random() * 0.5) * speedScale
          : (Math.random() - 0.5) * 0.3 * speedScale,
      size: meta.canvasMode === 'confetti' ? 2 + Math.random() * 2.5 : 1 + Math.random() * 2.2,
      alpha: 0.14 + Math.random() * (0.24 + tNorm * 0.2),
    }));

    let angle = 0;
    let lastDraw = 0;

    const draw = (time: number) => {
      if (time - lastDraw < 32) {
        rafId = window.requestAnimationFrame(draw);
        return;
      }
      lastDraw = time;
      ctx.clearRect(0, 0, width, height);

      if (meta.canvasMode === 'spotlight') {
        const sx = width * 0.5 + Math.sin(angle * 0.45) * width * 0.22;
        const sy = height * 0.24;
        const g = ctx.createRadialGradient(sx, sy, 20, sx, sy, width * 0.52);
        g.addColorStop(0, `${hotColor}24`);
        g.addColorStop(1, 'rgba(9,9,11,0)');
        ctx.fillStyle = g;
        ctx.fillRect(0, 0, width, height);
      } else if (meta.canvasMode === 'radar') {
        const cx = width * 0.78;
        const cy = height * 0.25;
        const r = Math.min(width, height) * 0.34;
        ctx.strokeStyle = `${hotColor}24`;
        ctx.lineWidth = 1;
        for (let k = 1; k <= 3; k++) {
          ctx.beginPath();
          ctx.arc(cx, cy, (r * k) / 3, 0, Math.PI * 2);
          ctx.stroke();
        }
        ctx.beginPath();
        ctx.moveTo(cx, cy);
        ctx.lineTo(cx + Math.cos(angle) * r, cy + Math.sin(angle) * r);
        ctx.stroke();
      } else if (meta.canvasMode === 'glitch' || tNorm >= 0.75) {
        if (Math.random() > (tNorm >= 0.75 ? 0.78 : 0.9)) {
          const gy = Math.random() * height;
          ctx.fillStyle = `${hotColor}24`;
          ctx.fillRect(0, gy, width, 2);
        }
      }

      if (tNorm >= 0.65) {
        const vig = ctx.createRadialGradient(
          width / 2,
          height / 2,
          Math.min(width, height) * 0.3,
          width / 2,
          height / 2,
          Math.max(width, height) * 0.75
        );
        vig.addColorStop(0, 'rgba(0,0,0,0)');
        vig.addColorStop(1, `rgba(220,38,38,${((tNorm - 0.5) * 0.38).toFixed(2)})`);
        ctx.fillStyle = vig;
        ctx.fillRect(0, 0, width, height);
      }

      for (const p of particles) {
        if (!reduced) {
          p.x += p.vx;
          p.y += p.vy;
          if (p.x < 0) p.x = width;
          if (p.x > width) p.x = 0;
          if (p.y < 0) p.y = height;
          if (p.y > height) p.y = 0;
        }
        ctx.globalAlpha = p.alpha;
        ctx.fillStyle = hotColor;
        if (meta.canvasMode === 'confetti') {
          ctx.fillRect(p.x, p.y, p.size * 1.4, p.size * 0.7);
        } else {
          ctx.beginPath();
          ctx.arc(p.x, p.y, p.size, 0, Math.PI * 2);
          ctx.fill();
        }
      }
      ctx.globalAlpha = 1;
      angle += reduced ? 0 : 0.012 * speedScale;

      if (!reduced) {
        rafId = window.requestAnimationFrame(draw);
      }
    };

    rafId = window.requestAnimationFrame(draw);
    return () => {
      window.cancelAnimationFrame(rafId);
      window.removeEventListener('resize', handleResize);
    };
  }, [theme, tension, reducedMotion]);

  return (
    <>
      <canvas
        ref={canvasRef}
        aria-hidden="true"
        className="pointer-events-none fixed inset-0 z-0 opacity-80"
        style={{ position: 'fixed', inset: 0, width: '100%', height: '100%', pointerEvents: 'none', zIndex: 0 }}
      />
      <svg
        aria-hidden="true"
        className="film-grain"
        width="100%"
        height="100%"
        style={{
          position: 'fixed',
          inset: 0,
          width: '100%',
          height: '100%',
          opacity: 0.04,
          pointerEvents: 'none',
          zIndex: 40,
          mixBlendMode: 'screen',
        }}
      >
        <filter id="lobo-noise">
          <feTurbulence type="fractalNoise" baseFrequency="0.82" numOctaves="2" stitchTiles="stitch" />
        </filter>
        <rect width="100%" height="100%" filter="url(#lobo-noise)" />
      </svg>
    </>
  );
}
