import Phaser from 'phaser';

export type Rgb = readonly [number, number, number];

export interface PixelGrid {
  readonly size: number;
  readonly data: Uint8ClampedArray;
}

export function hexToRgb(hex: string): Rgb {
  const clean = hex.replace('#', '');
  const n = parseInt(clean.length === 3 ? clean.replace(/(.)/g, '$1$1') : clean, 16);
  if (Number.isNaN(n)) return [125, 207, 166];
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}

export function shadeRgb(rgb: Rgb, factor: number): Rgb {
  return [
    Math.max(0, Math.min(255, Math.round(rgb[0] * factor))),
    Math.max(0, Math.min(255, Math.round(rgb[1] * factor))),
    Math.max(0, Math.min(255, Math.round(rgb[2] * factor))),
  ];
}

export function mixRgb(a: Rgb, b: Rgb, t: number): Rgb {
  return [
    Math.round(a[0] + (b[0] - a[0]) * t),
    Math.round(a[1] + (b[1] - a[1]) * t),
    Math.round(a[2] + (b[2] - a[2]) * t),
  ];
}

export function createPixelGrid(size = 64): PixelGrid {
  return { size, data: new Uint8ClampedArray(size * size * 4) };
}

export function setPixel(grid: PixelGrid, x: number, y: number, rgb: Rgb, alpha = 255): void {
  const ix = Math.round(x);
  const iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= grid.size || iy >= grid.size) return;
  const idx = (iy * grid.size + ix) * 4;
  grid.data[idx] = rgb[0];
  grid.data[idx + 1] = rgb[1];
  grid.data[idx + 2] = rgb[2];
  grid.data[idx + 3] = alpha;
}

export function fillEllipse(
  grid: PixelGrid,
  cx: number,
  cy: number,
  rx: number,
  ry: number,
  rgb: Rgb,
): void {
  const x0 = Math.floor(cx - rx);
  const x1 = Math.ceil(cx + rx);
  const y0 = Math.floor(cy - ry);
  const y1 = Math.ceil(cy + ry);
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) {
      const nx = (x - cx) / Math.max(0.5, rx);
      const ny = (y - cy) / Math.max(0.5, ry);
      if (nx * nx + ny * ny <= 1.0) {
        setPixel(grid, x, y, rgb);
      }
    }
  }
}

export function fillRect(
  grid: PixelGrid,
  x: number,
  y: number,
  w: number,
  h: number,
  rgb: Rgb,
): void {
  for (let py = Math.floor(y); py < Math.ceil(y + h); py++) {
    for (let px = Math.floor(x); px < Math.ceil(x + w); px++) {
      setPixel(grid, px, py, rgb);
    }
  }
}

export function fillTriangle(
  grid: PixelGrid,
  x0: number,
  y0: number,
  x1: number,
  y1: number,
  x2: number,
  y2: number,
  rgb: Rgb,
): void {
  const minX = Math.floor(Math.min(x0, x1, x2));
  const maxX = Math.ceil(Math.max(x0, x1, x2));
  const minY = Math.floor(Math.min(y0, y1, y2));
  const maxY = Math.ceil(Math.max(y0, y1, y2));
  const edge = (ax: number, ay: number, bx: number, by: number, px: number, py: number): number =>
    (px - ax) * (by - ay) - (py - ay) * (bx - ax);

  for (let py = minY; py <= maxY; py++) {
    for (let px = minX; px <= maxX; px++) {
      const w0 = edge(x0, y0, x1, y1, px, py);
      const w1 = edge(x1, y1, x2, y2, px, py);
      const w2 = edge(x2, y2, x0, y0, px, py);
      if ((w0 >= 0 && w1 >= 0 && w2 >= 0) || (w0 <= 0 && w1 <= 0 && w2 <= 0)) {
        setPixel(grid, px, py, rgb);
      }
    }
  }
}

export function drawLine(
  grid: PixelGrid,
  x0: number,
  y0: number,
  x1: number,
  y1: number,
  rgb: Rgb,
  thickness = 1,
): void {
  const steps = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0)));
  for (let i = 0; i <= steps; i++) {
    const t = i / steps;
    const px = x0 + (x1 - x0) * t;
    const py = y0 + (y1 - y0) * t;
    if (thickness <= 1) {
      setPixel(grid, px, py, rgb);
    } else {
      fillEllipse(grid, px, py, thickness * 0.5, thickness * 0.5, rgb);
    }
  }
}

export function applySelOutAndLighting(grid: PixelGrid): void {
  const { size, data } = grid;
  const orig = new Uint8ClampedArray(data);
  const warmSun: Rgb = [255, 240, 190];
  const coolBounce: Rgb = [38, 44, 72];
  const isOpaque = (x: number, y: number): boolean =>
    x >= 0 && y >= 0 && x < size && y < size && (orig[(y * size + x) * 4 + 3] ?? 0) > 0;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const idx = (y * size + x) * 4;
      if ((orig[idx + 3] ?? 0) > 0) {
        const rgb: Rgb = [orig[idx] ?? 0, orig[idx + 1] ?? 0, orig[idx + 2] ?? 0];
        if (!isOpaque(x - 1, y - 1)) {
          const lit = mixRgb(rgb, warmSun, 0.28);
          setPixel(grid, x, y, lit);
        } else if (!isOpaque(x + 1, y + 1)) {
          const shaded = mixRgb(rgb, coolBounce, 0.34);
          setPixel(grid, x, y, shaded);
        }
        continue;
      }
      const neighbors: readonly [number, number][] = [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]];
      const sample = neighbors.find(([nx, ny]) => isOpaque(nx, ny));
      if (sample) {
        const sIdx = (sample[1] * size + sample[0]) * 4;
        const base: Rgb = [orig[sIdx] ?? 30, orig[sIdx + 1] ?? 34, orig[sIdx + 2] ?? 41];
        setPixel(grid, x, y, mixRgb(shadeRgb(base, 0.25), [28, 30, 44], 0.55));
      }
    }
  }
}

export function gridToCanvas(grid: PixelGrid): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = grid.size;
  canvas.height = grid.size;
  const ctx = canvas.getContext('2d');
  if (ctx) {
    const img = ctx.createImageData(grid.size, grid.size);
    img.data.set(grid.data);
    ctx.putImageData(img, 0, 0);
  }
  return canvas;
}

export function registerGridTexture(
  scene: Phaser.Scene,
  key: string,
  grid: PixelGrid,
): void {
  if (scene.textures.exists(key)) return;
  const source = gridToCanvas(grid);
  const tex = scene.textures.addCanvas(key, source);
  tex?.setFilter(Phaser.Textures.FilterMode.NEAREST);
}
