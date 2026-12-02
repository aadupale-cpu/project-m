import {
  PAL,
  applyOutline,
  createCanvas,
  drawLine,
  fillEllipse,
  fillRect,
  fillTriangle,
  setPx,
} from './drawPrimitives.mjs';

const BODY_SPECS = [
  { rx: 20, ry: 13, shape: 'bean', leg: 'stub', tex: 'smooth', tilt: 0 },
  { rx: 22, ry: 12, shape: 'bean', leg: 'wide', tex: 'belly_band', tilt: 0 },
  { rx: 19, ry: 14, shape: 'pear', leg: 'stub', tex: 'tuft_neck', tilt: -1 },
  { rx: 21, ry: 13, shape: 'bean', leg: 'claw', tex: 'dorsal_dots', tilt: 1 },
  { rx: 18, ry: 14, shape: 'egg', leg: 'hoof', tex: 'ruff', tilt: 0 },
  { rx: 22, ry: 14, shape: 'bean', leg: 'web', tex: 'gill_stripes', tilt: -1 },
  { rx: 25, ry: 11, shape: 'elongated', leg: 'stub', tex: 'smooth', tilt: 0 },
  { rx: 26, ry: 10, shape: 'elongated', leg: 'wide', tex: 'rib_segments', tilt: 1 },
  { rx: 24, ry: 12, shape: 'arch', leg: 'claw', tex: 'tuft_back', tilt: -2 },
  { rx: 25, ry: 11, shape: 'elongated', leg: 'web', tex: 'fin_flange', tilt: 0 },
  { rx: 23, ry: 11, shape: 'taper', leg: 'hoof', tex: 'saddle_patch', tilt: 1 },
  { rx: 26, ry: 12, shape: 'segment', leg: 'stub', tex: 'rib_segments', tilt: 0 },
  { rx: 17, ry: 16, shape: 'plump', leg: 'stub', tex: 'smooth', tilt: 0 },
  { rx: 18, ry: 16, shape: 'plump', leg: 'wide', tex: 'cheek_puff', tilt: -1 },
  { rx: 16, ry: 17, shape: 'pear', leg: 'claw', tex: 'ruff', tilt: 1 },
  { rx: 19, ry: 15, shape: 'dome', leg: 'pillar', tex: 'hex_plates', tilt: 0 },
  { rx: 17, ry: 15, shape: 'plump', leg: 'web', tex: 'scallop_belly', tilt: -1 },
  { rx: 20, ry: 16, shape: 'egg', leg: 'hoof', tex: 'dorsal_dots', tilt: 0 },
  { rx: 21, ry: 14, shape: 'bastion', leg: 'pillar', tex: 'hex_plates', tilt: 0 },
  { rx: 23, ry: 13, shape: 'bastion', leg: 'wide', tex: 'pauldron', tilt: 1 },
  { rx: 20, ry: 15, shape: 'trapezoid', leg: 'pillar', tex: 'rib_segments', tilt: -1 },
  { rx: 24, ry: 14, shape: 'dome', leg: 'claw', tex: 'fin_flange', tilt: 0 },
  { rx: 22, ry: 15, shape: 'bastion', leg: 'hoof', tex: 'tuft_back', tilt: 1 },
];

function drawTorso(c, spec) {
  const { rx, ry, shape, tilt } = spec;
  const cx = 32;
  const cy = 24;
  for (let y = 3; y < 44; y++) {
    for (let x = 3; x < 61; x++) {
      const dx = x - cx;
      const dy = y - cy - (dx * tilt) / 28;
      let nx = dx / rx;
      let ny = dy / ry;

      if (shape === 'pear') nx /= 0.85 + 0.25 * Math.max(-1, Math.min(1, ny));
      else if (shape === 'taper') ny /= 0.95 + 0.22 * Math.max(-1, Math.min(1, nx));
      else if (shape === 'arch') ny += Math.sin((nx * Math.PI) * 0.5) * 0.16;
      else if (shape === 'dome' && ny < 0) ny *= 0.88;
      else if (shape === 'trapezoid') nx /= 1.0 + 0.18 * ny;

      let inside;
      if (shape === 'bastion' || shape === 'trapezoid') {
        inside = Math.abs(nx) <= 0.92 && Math.abs(ny) <= 0.88 && (Math.abs(nx) + Math.abs(ny) <= 1.62);
      } else if (shape === 'segment') {
        const lobe = Math.sin(nx * 5.2) * 0.08;
        inside = nx * nx + (ny + lobe) * (ny + lobe) <= 1.0;
      } else {
        inside = nx * nx + ny * ny <= 1.0;
      }
      if (!inside) continue;

      let col = PAL.MID;
      if (ny > 0.28 && Math.abs(nx) < 0.68) col = PAL.BELLY;
      else if (nx + ny < -0.35) col = PAL.HI;
      else if (nx + ny > 0.44) col = PAL.SHADOW;
      setPx(c, x, y, col);
    }
  }
}

function drawLegs(c, spec) {
  const { rx, ry, leg } = spec;
  const baseY = Math.min(41, Math.round(24 + ry * 0.78));
  const xs = [
    Math.round(32 - rx * 0.68),
    Math.round(32 - rx * 0.24),
    Math.round(32 + rx * 0.28),
    Math.round(32 + rx * 0.68),
  ];
  xs.forEach((lx, idx) => {
    const col = idx >= 2 ? PAL.MID : PAL.SHADOW;
    if (leg === 'stub') fillEllipse(c, lx, baseY, 3.0, 4.0, col);
    else if (leg === 'wide') fillEllipse(c, lx, baseY, 4.2, 3.6, col);
    else if (leg === 'pillar') fillRect(c, lx - 3, baseY - 3, 6, 7, col);
    else if (leg === 'claw') {
      fillEllipse(c, lx, baseY - 1, 3.2, 3.8, col);
      setPx(c, lx + 2, baseY + 3, PAL.GLINT);
      setPx(c, lx, baseY + 3, PAL.GLINT);
    } else if (leg === 'hoof') {
      fillRect(c, lx - 2.5, baseY - 3, 5, 5, col);
      fillRect(c, lx - 2.5, baseY + 1, 5, 2, PAL.INK);
    } else if (leg === 'web') {
      fillTriangle(c, lx, baseY - 4, lx - 5, baseY + 3, lx + 5, baseY + 3, col);
    }
  });
}

function drawTexture(c, spec, idx) {
  const { rx, ry, tex } = spec;
  if (tex === 'belly_band') {
    drawLine(c, 32 - rx * 0.5, 27, 32 + rx * 0.5, 27, PAL.ACCENT, 2);
  } else if (tex === 'tuft_neck') {
    fillTriangle(c, 32 + rx * 0.45, 26, 32 + rx * 0.75, 20, 32 + rx * 0.72, 30, PAL.HI);
  } else if (tex === 'tuft_back') {
    for (let k = -1; k <= 1; k++) {
      fillTriangle(c, 30 + k * 7, 24 - ry - 3, 27 + k * 7, 24 - ry + 3, 34 + k * 7, 24 - ry + 3, PAL.ACCENT);
    }
  } else if (tex === 'dorsal_dots') {
    for (let k = -1; k <= 1; k++) fillEllipse(c, 30 + k * 7, 19, 2.2, 2.2, PAL.ACCENT);
  } else if (tex === 'ruff') {
    for (let k = -2; k <= 2; k++) fillEllipse(c, 32 + rx * 0.48, 22 + k * 3, 3, 2.2, PAL.ACCENT);
  } else if (tex === 'gill_stripes') {
    for (let k = 0; k < 3; k++) drawLine(c, 32 + k * 4, 21, 32 + k * 4, 27, PAL.ACCENT_DARK, 1);
  } else if (tex === 'rib_segments') {
    for (let k = -2; k <= 1; k++) drawLine(c, 32 + k * 6, 15, 32 + k * 6, 31, PAL.SHADOW, 1.2);
  } else if (tex === 'fin_flange') {
    fillTriangle(c, 32 - 8, 24 - ry, 32 + 4, 24 - ry - 5, 32 + 10, 24 - ry + 2, PAL.ACCENT);
  } else if (tex === 'saddle_patch') {
    fillEllipse(c, 30, 20, rx * 0.45, ry * 0.35, PAL.ACCENT);
  } else if (tex === 'cheek_puff') {
    fillEllipse(c, 32 + rx * 0.55, 25, 4.5, 3.2, PAL.HI);
  } else if (tex === 'hex_plates') {
    for (let k = -1; k <= 1; k++) fillRect(c, 26 + k * 8, 16, 6, 5, PAL.ACCENT);
  } else if (tex === 'scallop_belly') {
    for (let k = -1; k <= 1; k++) fillEllipse(c, 32 + k * 6, 30, 3.2, 2.2, PAL.ACCENT);
  } else if (tex === 'pauldron') {
    fillEllipse(c, 32 + rx * 0.35, 19, 6, 4.5, PAL.ACCENT);
    fillEllipse(c, 32 - rx * 0.35, 19, 6, 4.5, PAL.ACCENT_DARK);
  } else if (idx % 2 === 1) {
    fillEllipse(c, 28, 19, 3, 2, PAL.HI);
  }
}

export function generateBodyCanvas(bodyIndex) {
  const spec = BODY_SPECS[bodyIndex];
  const c = createCanvas(64, 48);
  drawTorso(c, spec);
  drawLegs(c, spec);
  drawTexture(c, spec, bodyIndex);
  applyOutline(c, PAL.INK);
  return c;
}
