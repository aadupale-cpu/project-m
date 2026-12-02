// High-resolution 2.5D SDF / Bezier sculpting engine with Pixel-Style cel/texel quantizer.
// Produces crisp, nearest-neighbor, uniform-texel assets compatible with modular_part_spatial.gdshader.

export const PS_PAL = {
  INK: [26, 28, 36],
  INK_LIT: [38, 41, 52],
  // Grayscale primary ramp (sRGB chroma < 0.15, mapped by shader remap_luma)
  PRIM_0: [62, 65, 74],   // luma ~0.25 -> deep shadow
  PRIM_1: [94, 98, 108],  // luma ~0.38 -> shadow/mid
  PRIM_2: [142, 146, 156],// luma ~0.57 -> primary
  PRIM_3: [188, 192, 200],// luma ~0.75 -> highlight
  PRIM_4: [216, 218, 224],// luma ~0.85 -> rim highlight
  // Belly / ivory / bone ramp (bright grayscale -> highlight..belly_color)
  BELLY_0: [136, 140, 148],
  BELLY_1: [176, 180, 188],
  BELLY_2: [208, 210, 216],
  BELLY_3: [230, 231, 235],
  // Magenta accent ramp (sRGB r > 0.52, b > 0.48, g < 0.35 -> secondary_color)
  ACC_0: [148, 28, 134],
  ACC_1: [184, 38, 166],
  ACC_2: [218, 50, 196],
  ACC_3: [244, 72, 220],
  // Dark cavity / pupil / hoof ramp
  DARK_0: [56, 59, 68],
  DARK_1: [76, 80, 90],
  DARK_2: [98, 102, 112],
  // Pure specular glint (luma > 0.92, chroma < 0.12 -> preserved white)
  GLINT: [250, 251, 253],
  // Expressive fixed bio-hues (chroma >= 0.24, non-magenta -> preserved in shader for human-vestige details)
  SCLERA: [238, 234, 228],
  SCLERA_SHADE: [188, 180, 192],
  BLUSH: [238, 122, 132],
  CRIMSON: [206, 48, 68],
  CRIMSON_HI: [242, 92, 106],
  GOLD: [236, 186, 66],
  GOLD_SHADE: [178, 126, 38],
  IRIS_AZURE: [66, 164, 232],
  IRIS_AMBER: [236, 156, 54],
  IRIS_EMERALD: [68, 196, 132],
  IRIS_VIOLET: [152, 96, 232],
  IRIS_SLATE: [116, 152, 186],
  IRIS_ROSE: [226, 84, 118],
};

export const MAT = {
  NONE: 0,
  PRIMARY: 1,
  BELLY: 2,
  ACCENT: 3,
  DARK: 4,
  GLINT: 5,
  SCLERA: 6,
  CRIMSON: 7,
  GOLD: 8,
  BLUSH: 9,
  IRIS_0: 10,
  IRIS_1: 11,
  IRIS_2: 12,
  IRIS_3: 13,
  IRIS_4: 14,
  IRIS_5: 15,
};

export function createSculptBuffer(w, h) {
  const n = w * h;
  const zBuf = new Float32Array(n);
  zBuf.fill(-1e9);
  return {
    w,
    h,
    zBuf,
    partBuf: new Int16Array(n),
    matBuf: new Uint8Array(n),
    nxBuf: new Float32Array(n),
    nyBuf: new Float32Array(n),
    nzBuf: new Float32Array(n),
    inkBuf: new Uint8Array(n),
    nextPartId: 1,
  };
}

export function allocPart(buf) {
  return buf.nextPartId++;
}

function writeSample(buf, x, y, z, partId, mat, nx, ny, nz) {
  if (x < 2 || y < 2 || x >= buf.w - 2 || y >= buf.h - 2) return;
  const idx = y * buf.w + x;
  if (z >= buf.zBuf[idx]) {
    buf.zBuf[idx] = z;
    buf.partBuf[idx] = partId;
    buf.matBuf[idx] = mat;
    const inv = 1 / Math.max(1e-5, Math.hypot(nx, ny, nz));
    buf.nxBuf[idx] = nx * inv;
    buf.nyBuf[idx] = ny * inv;
    buf.nzBuf[idx] = nz * inv;
    buf.inkBuf[idx] = 0;
  }
}

/**
 * Sculpts a rotated superellipse / organic 3D lobe with analytical ellipsoid normals.
 */
export function sculptLobe(buf, opts) {
  const {
    cx,
    cy,
    rx,
    ry,
    rotDeg = 0,
    power = 2.0,
    taperX = 0,
    archY = 0,
    z = 0,
    partId = allocPart(buf),
    mat = MAT.PRIMARY,
  } = opts;

  const rad = (rotDeg * Math.PI) / 180;
  const cosA = Math.cos(rad);
  const sinA = Math.sin(rad);
  const bound = Math.ceil(Math.max(rx, ry) * 1.45) + 3;
  const x0 = Math.max(2, Math.floor(cx - bound));
  const x1 = Math.min(buf.w - 3, Math.ceil(cx + bound));
  const y0 = Math.max(2, Math.floor(cy - bound));
  const y1 = Math.min(buf.h - 3, Math.ceil(cy + bound));

  for (let py = y0; py <= y1; py++) {
    for (let px = x0; px <= x1; px++) {
      const dx = px - cx;
      const dy = py - cy;
      const lx = dx * cosA + dy * sinA;
      let ly = -dx * sinA + dy * cosA;

      const ux = lx / Math.max(1, rx);
      if (Math.abs(ux) > 1.25) continue;
      ly -= archY * (1 - ux * ux) * ry;
      const localRy = Math.max(1.2, ry * (1 + taperX * ux));
      const uy = ly / localRy;

      const dist = Math.pow(Math.abs(ux), power) + Math.pow(Math.abs(uy), power);
      if (dist > 1.0) continue;

      const r2 = Math.min(0.98, ux * ux + uy * uy);
      const lz = Math.sqrt(1 - r2);
      const wx = ux * cosA - uy * sinA;
      const wy = ux * sinA + uy * cosA;
      writeSample(buf, px, py, z + lz * 0.25, partId, mat, wx * 0.85, wy * 0.85, lz);
    }
  }
  return partId;
}

/**
 * Sculpts a smooth cubic/quadratic spline tube (horns, tails, feathers, brows, tendrils, ribs)
 * with smoothly varying radius and true 3D cylindrical cross-section normals.
 */
export function sculptCurveTube(buf, opts) {
  const {
    points, // [[x0,y0], [x1,y1], [x2,y2], [x3,y3]] or 3 points
    rStart = 6,
    rMid = null,
    rEnd = 1.5,
    z = 0,
    partId = allocPart(buf),
    mat = MAT.PRIMARY,
    steps = 72,
  } = opts;

  const evalPt = (t) => {
    const u = 1 - t;
    if (points.length === 4) {
      const b0 = u * u * u;
      const b1 = 3 * u * u * t;
      const b2 = 3 * u * t * t;
      const b3 = t * t * t;
      return [
        b0 * points[0][0] + b1 * points[1][0] + b2 * points[2][0] + b3 * points[3][0],
        b0 * points[0][1] + b1 * points[1][1] + b2 * points[2][1] + b3 * points[3][1],
      ];
    }
    const b0 = u * u;
    const b1 = 2 * u * t;
    const b2 = t * t;
    return [
      b0 * points[0][0] + b1 * points[1][0] + b2 * points[2][0],
      b0 * points[0][1] + b1 * points[1][1] + b2 * points[2][1],
    ];
  };

  for (let i = 0; i <= steps; i++) {
    const t = i / steps;
    const [cx, cy] = evalPt(t);
    const [nxPt, nyPt] = evalPt(Math.min(1, t + 0.02));
    const [pxPt, pyPt] = evalPt(Math.max(0, t - 0.02));
    let tx = nxPt - pxPt;
    let ty = nyPt - pyPt;
    const tLen = Math.max(1e-4, Math.hypot(tx, ty));
    tx /= tLen;
    ty /= tLen;
    const perpX = -ty;
    const perpY = tx;

    let r;
    if (rMid !== null) {
      r = t < 0.5 ? rStart + (rMid - rStart) * (t * 2) : rMid + (rEnd - rMid) * ((t - 0.5) * 2);
    } else {
      r = rStart + (rEnd - rStart) * Math.pow(t, 0.88);
    }
    if (r < 0.6) continue;

    const ir = Math.ceil(r) + 1;
    const x0 = Math.max(2, Math.floor(cx - ir));
    const x1 = Math.min(buf.w - 3, Math.ceil(cx + ir));
    const y0 = Math.max(2, Math.floor(cy - ir));
    const y1 = Math.min(buf.h - 3, Math.ceil(cy + ir));

    for (let py = y0; py <= y1; py++) {
      for (let px = x0; px <= x1; px++) {
        const dx = px - cx;
        const dy = py - cy;
        const d2 = dx * dx + dy * dy;
        if (d2 > r * r) continue;
        const across = Math.max(-0.96, Math.min(0.96, (dx * perpX + dy * perpY) / r));
        const lz = Math.sqrt(Math.max(0.04, 1 - d2 / (r * r)));
        const nrmX = perpX * across * 0.85 + tx * (t - 0.5) * 0.25;
        const nrmY = perpY * across * 0.85 + ty * (t - 0.5) * 0.25;
        writeSample(buf, px, py, z + lz * 0.22, partId, mat, nrmX, nrmY, lz);
      }
    }
  }
  return partId;
}

/**
 * Sculpts a beveled convex/concave polygon plate (osteoderms, crystals, crowns, fangs, fins).
 */
export function sculptPolyPlate(buf, opts) {
  const {
    verts, // [[x,y], ...]
    bevel = 5.0,
    z = 0,
    partId = allocPart(buf),
    mat = MAT.PRIMARY,
  } = opts;

  let minX = Infinity, maxX = -Infinity, minY = Infinity, maxY = -Infinity;
  let cx = 0, cy = 0;
  for (const [vx, vy] of verts) {
    if (vx < minX) minX = vx;
    if (vx > maxX) maxX = vx;
    if (vy < minY) minY = vy;
    if (vy > maxY) maxY = vy;
    cx += vx;
    cy += vy;
  }
  cx /= verts.length;
  cy /= verts.length;

  const x0 = Math.max(2, Math.floor(minX - 1));
  const x1 = Math.min(buf.w - 3, Math.ceil(maxX + 1));
  const y0 = Math.max(2, Math.floor(minY - 1));
  const y1 = Math.min(buf.h - 3, Math.ceil(maxY + 1));

  const pointInPoly = (px, py) => {
    let inside = false;
    for (let i = 0, j = verts.length - 1; i < verts.length; j = i++) {
      const xi = verts[i][0], yi = verts[i][1];
      const xj = verts[j][0], yj = verts[j][1];
      const intersect = yi > py !== yj > py && px < ((xj - xi) * (py - yi)) / (yj - yi + 1e-7) + xi;
      if (intersect) inside = !inside;
    }
    return inside;
  };

  const segDist = (px, py, ax, ay, bx, by) => {
    const vx = bx - ax, vy = by - ay;
    const wx = px - ax, wy = py - ay;
    const t = Math.max(0, Math.min(1, (wx * vx + wy * vy) / Math.max(1e-5, vx * vx + vy * vy)));
    const projX = ax + t * vx, projY = ay + t * vy;
    return [Math.hypot(px - projX, py - projY), px - projX, py - projY];
  };

  const spanX = Math.max(4, (maxX - minX) * 0.5);
  const spanY = Math.max(4, (maxY - minY) * 0.5);

  for (let py = y0; py <= y1; py++) {
    for (let px = x0; px <= x1; px++) {
      if (!pointInPoly(px, py)) continue;
      let minD = Infinity;
      let edgeDx = 0, edgeDy = 0;
      for (let i = 0; i < verts.length; i++) {
        const [ax, ay] = verts[i];
        const [bx, by] = verts[(i + 1) % verts.length];
        const [d, edx, edy] = segDist(px, py, ax, ay, bx, by);
        if (d < minD) {
          minD = d;
          edgeDx = edx;
          edgeDy = edy;
        }
      }
      const bev = Math.min(1, minD / Math.max(1, bevel));
      let nx = ((px - cx) / spanX) * 0.45;
      let ny = ((py - cy) / spanY) * 0.45;
      if (bev < 1 && minD > 1e-4) {
        nx -= (edgeDx / minD) * (1 - bev) * 0.75;
        ny -= (edgeDy / minD) * (1 - bev) * 0.75;
      }
      const nz = 0.45 + 0.55 * bev;
      writeSample(buf, px, py, z + bev * 0.2, partId, mat, nx, ny, nz);
    }
  }
  return partId;
}

/**
 * Carves a clean boolean cutout through layers <= maxZ (for halo rings, gill vents, skull sockets).
 */
export function carveHole(buf, cx, cy, rx, ry, rotDeg = 0, maxZ = 999) {
  const rad = (rotDeg * Math.PI) / 180;
  const cosA = Math.cos(rad), sinA = Math.sin(rad);
  const bound = Math.ceil(Math.max(rx, ry)) + 2;
  for (let py = Math.max(0, Math.floor(cy - bound)); py <= Math.min(buf.h - 1, Math.ceil(cy + bound)); py++) {
    for (let px = Math.max(0, Math.floor(cx - bound)); px <= Math.min(buf.w - 1, Math.ceil(cx + bound)); px++) {
      const dx = px - cx, dy = py - cy;
      const ux = (dx * cosA + dy * sinA) / Math.max(0.5, rx);
      const uy = (-dx * sinA + dy * cosA) / Math.max(0.5, ry);
      if (ux * ux + uy * uy <= 1.0) {
        const idx = py * buf.w + px;
        if (buf.zBuf[idx] <= maxZ) {
          buf.zBuf[idx] = -1e9;
          buf.partBuf[idx] = 0;
          buf.matBuf[idx] = MAT.NONE;
          buf.inkBuf[idx] = 0;
        }
      }
    }
  }
}

/**
 * Etches crisp internal ink linework onto existing sculpted surfaces (mouth lines, sutures, veins).
 */
export function etchCrease(buf, points, thickness = 1.2, allowAir = false, zAir = 5) {
  const steps = 64;
  for (let i = 0; i <= steps; i++) {
    const t = i / steps;
    let x, y;
    if (points.length === 2) {
      x = points[0][0] + (points[1][0] - points[0][0]) * t;
      y = points[0][1] + (points[1][1] - points[0][1]) * t;
    } else {
      const u = 1 - t;
      x = u * u * points[0][0] + 2 * u * t * points[1][0] + t * t * points[2][0];
      y = u * u * points[0][1] + 2 * u * t * points[1][1] + t * t * points[2][1];
    }
    const r = Math.max(0.55, thickness * 0.5);
    const ir = Math.ceil(r);
    for (let py = Math.floor(y - ir); py <= Math.ceil(y + ir); py++) {
      for (let px = Math.floor(x - ir); px <= Math.ceil(x + ir); px++) {
        if (px < 2 || py < 2 || px >= buf.w - 2 || py >= buf.h - 2) continue;
        if (Math.hypot(px - x, py - y) <= r) {
          const idx = py * buf.w + px;
          if (buf.matBuf[idx] !== MAT.NONE) {
            buf.inkBuf[idx] = 1;
          } else if (allowAir) {
            buf.zBuf[idx] = zAir;
            buf.partBuf[idx] = 9999;
            buf.matBuf[idx] = MAT.DARK;
            buf.inkBuf[idx] = 1;
            buf.nzBuf[idx] = 1;
          }
        }
      }
    }
  }
}

/**
 * Mirrors the left half [0 .. midX - 1] onto the right half [midX .. w - 1] with flipped X normals.
 */
export function mirrorSculptSymmetric(buf) {
  const half = Math.floor(buf.w / 2);
  for (let y = 0; y < buf.h; y++) {
    for (let x = 0; x < half; x++) {
      const src = y * buf.w + x;
      if (buf.matBuf[src] === MAT.NONE) continue;
      const mx = buf.w - 1 - x;
      const dst = y * buf.w + mx;
      buf.zBuf[dst] = buf.zBuf[src];
      buf.partBuf[dst] = buf.partBuf[src] + 500;
      buf.matBuf[dst] = buf.matBuf[src];
      buf.nxBuf[dst] = -buf.nxBuf[src];
      buf.nyBuf[dst] = buf.nyBuf[src];
      buf.nzBuf[dst] = buf.nzBuf[src];
      buf.inkBuf[dst] = buf.inkBuf[src];
    }
  }
}

function pickRampColor(mat, shade) {
  switch (mat) {
    case MAT.PRIMARY:
      if (shade < 0.24) return PS_PAL.PRIM_0;
      if (shade < 0.44) return PS_PAL.PRIM_1;
      if (shade < 0.70) return PS_PAL.PRIM_2;
      if (shade < 0.88) return PS_PAL.PRIM_3;
      return PS_PAL.PRIM_4;
    case MAT.BELLY:
      if (shade < 0.28) return PS_PAL.BELLY_0;
      if (shade < 0.54) return PS_PAL.BELLY_1;
      if (shade < 0.80) return PS_PAL.BELLY_2;
      return PS_PAL.BELLY_3;
    case MAT.ACCENT:
      if (shade < 0.28) return PS_PAL.ACC_0;
      if (shade < 0.54) return PS_PAL.ACC_1;
      if (shade < 0.80) return PS_PAL.ACC_2;
      return PS_PAL.ACC_3;
    case MAT.DARK:
      if (shade < 0.35) return PS_PAL.DARK_0;
      if (shade < 0.72) return PS_PAL.DARK_1;
      return PS_PAL.DARK_2;
    case MAT.GLINT:
      return PS_PAL.GLINT;
    case MAT.SCLERA:
      return shade < 0.42 ? PS_PAL.SCLERA_SHADE : PS_PAL.SCLERA;
    case MAT.CRIMSON:
      return shade < 0.52 ? PS_PAL.CRIMSON : PS_PAL.CRIMSON_HI;
    case MAT.GOLD:
      return shade < 0.48 ? PS_PAL.GOLD_SHADE : PS_PAL.GOLD;
    case MAT.BLUSH:
      return PS_PAL.BLUSH;
    case MAT.IRIS_0:
      return PS_PAL.IRIS_AZURE;
    case MAT.IRIS_1:
      return PS_PAL.IRIS_AMBER;
    case MAT.IRIS_2:
      return PS_PAL.IRIS_EMERALD;
    case MAT.IRIS_3:
      return PS_PAL.IRIS_VIOLET;
    case MAT.IRIS_4:
      return PS_PAL.IRIS_SLATE;
    case MAT.IRIS_5:
      return PS_PAL.IRIS_ROSE;
    default:
      return PS_PAL.PRIM_2;
  }
}

/**
 * Converts a sculpted 2.5D buffer into a crisp, hard-edged Pixel-Style RGBA buffer:
 * - Stepped cel-ramp lighting from top-front-left key light
 * - Contact AO + 1-texel internal separation contours between overlapping z-layers
 * - Clean 2-texel outer sel-out silhouette contour with binary alpha (0 or 255)
 */
export function finalizePixelStyleCanvas(buf, opts = {}) {
  const { outlineThickness = 2, internalContours = true } = opts;
  const { w, h, zBuf, partBuf, matBuf, nxBuf, nyBuf, nzBuf, inkBuf } = buf;
  const rgba = Buffer.alloc(w * h * 4);

  // Key light normalized (-0.38, -0.56, 0.735)
  const lx = -0.38, ly = -0.56, lz = 0.735;

  // 1. Shade interior texels
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const idx = y * w + x;
      const mat = matBuf[idx];
      if (mat === MAT.NONE) continue;

      if (inkBuf[idx]) {
        const o = idx * 4;
        rgba[o] = PS_PAL.INK[0];
        rgba[o + 1] = PS_PAL.INK[1];
        rgba[o + 2] = PS_PAL.INK[2];
        rgba[o + 3] = 255;
        continue;
      }

      // Check neighbor z-jumps for internal sel-out crease and contact AO
      const myZ = zBuf[idx];
      const myPart = partBuf[idx];
      let hasHigherOccluder = false;
      let aoDrop = 0;

      const dirs = [
        [-1, 0], [1, 0], [0, -1], [0, 1],
        [-2, -2], [-1, -2], [0, -2],
      ];
      for (let d = 0; d < dirs.length; d++) {
        const nx = x + dirs[d][0];
        const ny = y + dirs[d][1];
        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
        const nIdx = ny * w + nx;
        if (matBuf[nIdx] === MAT.NONE) continue;
        const dz = zBuf[nIdx] - myZ;
        if (partBuf[nIdx] !== myPart && dz > 0.55) {
          if (d < 4) hasHigherOccluder = true;
          aoDrop = Math.max(aoDrop, 0.24);
        } else if (partBuf[nIdx] !== myPart && dz > 0.22 && d < 4) {
          aoDrop = Math.max(aoDrop, 0.14);
        }
      }

      if (internalContours && hasHigherOccluder && mat !== MAT.GLINT) {
        const o = idx * 4;
        rgba[o] = PS_PAL.INK_LIT[0];
        rgba[o + 1] = PS_PAL.INK_LIT[1];
        rgba[o + 2] = PS_PAL.INK_LIT[2];
        rgba[o + 3] = 255;
        continue;
      }

      const ndotl = Math.max(0, nxBuf[idx] * lx + nyBuf[idx] * ly + nzBuf[idx] * lz);
      const spec = Math.pow(Math.max(0, nzBuf[idx] * 0.8 + ndotl * 0.2), 6) * 0.16;
      const shade = Math.max(0, Math.min(1, ndotl * 0.94 + spec - aoDrop));

      const col = pickRampColor(mat, shade);
      const o = idx * 4;
      rgba[o] = col[0];
      rgba[o + 1] = col[1];
      rgba[o + 2] = col[2];
      rgba[o + 3] = 255;
    }
  }

  // 2. Apply crisp outer silhouette contour (1 or 2 texels) with directional sel-out
  const filled = new Uint8Array(w * h);
  for (let i = 0; i < w * h; i++) filled[i] = rgba[i * 4 + 3] > 0 ? 1 : 0;

  for (let pass = 0; pass < outlineThickness; pass++) {
    const prev = Uint8Array.from(filled);
    for (let y = 1; y < h - 1; y++) {
      for (let x = 1; x < w - 1; x++) {
        const idx = y * w + x;
        if (prev[idx]) continue;
        const n4 = prev[idx - 1] || prev[idx + 1] || prev[idx - w] || prev[idx + w];
        const nDiag = pass === 0 && outlineThickness > 1 && (
          prev[idx - w - 1] || prev[idx - w + 1] || prev[idx + w - 1] || prev[idx + w + 1]
        );
        if (n4 || nDiag) {
          const isTopLeft = x < w * 0.55 && y < h * 0.48;
          const col = pass === 0 && isTopLeft ? PS_PAL.INK_LIT : PS_PAL.INK;
          const o = idx * 4;
          rgba[o] = col[0];
          rgba[o + 1] = col[1];
          rgba[o + 2] = col[2];
          rgba[o + 3] = 255;
          filled[idx] = 1;
        }
      }
    }
  }

  return { w, h, rgba };
}
