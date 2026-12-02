export const PAL = {
  INK: [28, 30, 38],
  SHADOW: [80, 82, 90],
  MID: [142, 144, 152],
  HI: [200, 202, 208],
  BELLY: [222, 222, 226],
  ACCENT: [224, 52, 198],
  ACCENT_DARK: [164, 34, 144],
  GLINT: [248, 248, 248],
  CHEEK: [244, 134, 138],
  RUBY: [220, 56, 72],
};

export function createCanvas(w, h) {
  return { w, h, rgba: Buffer.alloc(w * h * 4) };
}

export function setPx(c, x, y, rgb, a = 255) {
  const ix = Math.round(x);
  const iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= c.w || iy >= c.h) return;
  const idx = (iy * c.w + ix) * 4;
  c.rgba[idx] = rgb[0];
  c.rgba[idx + 1] = rgb[1];
  c.rgba[idx + 2] = rgb[2];
  c.rgba[idx + 3] = a;
}

export function getAlpha(c, x, y) {
  if (x < 0 || y < 0 || x >= c.w || y >= c.h) return 0;
  return c.rgba[(y * c.w + x) * 4 + 3];
}

export function fillEllipse(c, cx, cy, rx, ry, rgb, a = 255) {
  const x0 = Math.floor(cx - rx - 1);
  const x1 = Math.ceil(cx + rx + 1);
  const y0 = Math.floor(cy - ry - 1);
  const y1 = Math.ceil(cy + ry + 1);
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) {
      const nx = (x - cx) / Math.max(0.5, rx);
      const ny = (y - cy) / Math.max(0.5, ry);
      if (nx * nx + ny * ny <= 1.0) setPx(c, x, y, rgb, a);
    }
  }
}

export function fillRect(c, x, y, w, h, rgb, a = 255) {
  for (let py = Math.floor(y); py < Math.ceil(y + h); py++) {
    for (let px = Math.floor(x); px < Math.ceil(x + w); px++) {
      setPx(c, px, py, rgb, a);
    }
  }
}

export function fillTriangle(c, x0, y0, x1, y1, x2, y2, rgb) {
  const minX = Math.floor(Math.min(x0, x1, x2));
  const maxX = Math.ceil(Math.max(x0, x1, x2));
  const minY = Math.floor(Math.min(y0, y1, y2));
  const maxY = Math.ceil(Math.max(y0, y1, y2));
  const edge = (ax, ay, bx, by, px, py) => (px - ax) * (by - ay) - (py - ay) * (bx - ax);
  for (let y = minY; y <= maxY; y++) {
    for (let x = minX; x <= maxX; x++) {
      const e0 = edge(x0, y0, x1, y1, x, y);
      const e1 = edge(x1, y1, x2, y2, x, y);
      const e2 = edge(x2, y2, x0, y0, x, y);
      if ((e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0)) {
        setPx(c, x, y, rgb);
      }
    }
  }
}

export function drawLine(c, x0, y0, x1, y1, rgb, thickness = 1) {
  const steps = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0)));
  for (let i = 0; i <= steps; i++) {
    const t = i / steps;
    const x = x0 + (x1 - x0) * t;
    const y = y0 + (y1 - y0) * t;
    if (thickness <= 1) setPx(c, x, y, rgb);
    else fillEllipse(c, x, y, thickness * 0.5, thickness * 0.5, rgb);
  }
}

export function drawArc(c, cx, cy, rx, ry, startDeg, endDeg, rgb, thickness = 1.6) {
  const steps = Math.max(12, Math.ceil(Math.abs(endDeg - startDeg) / 4));
  for (let i = 0; i <= steps; i++) {
    const a = ((startDeg + (endDeg - startDeg) * (i / steps)) * Math.PI) / 180;
    const x = cx + Math.cos(a) * rx;
    const y = cy + Math.sin(a) * ry;
    fillEllipse(c, x, y, thickness * 0.5, thickness * 0.5, rgb);
  }
}

export function applyOutline(c, outlineRgb = PAL.INK) {
  const orig = Buffer.from(c.rgba);
  const hasA = (x, y) => x >= 0 && y >= 0 && x < c.w && y < c.h && orig[(y * c.w + x) * 4 + 3] > 20;
  for (let y = 0; y < c.h; y++) {
    for (let x = 0; x < c.w; x++) {
      if (hasA(x, y)) continue;
      if (hasA(x - 1, y) || hasA(x + 1, y) || hasA(x, y - 1) || hasA(x, y + 1)) {
        setPx(c, x, y, outlineRgb, 255);
      }
    }
  }
}

export function mirrorHorizontalToRight(c, halfMaxX) {
  for (let y = 0; y < c.h; y++) {
    for (let x = 0; x <= halfMaxX; x++) {
      const idx = (y * c.w + x) * 4;
      const a = c.rgba[idx + 3];
      if (a === 0) continue;
      const mx = c.w - 1 - x;
      setPx(c, mx, y, [c.rgba[idx], c.rgba[idx + 1], c.rgba[idx + 2]], a);
    }
  }
}
