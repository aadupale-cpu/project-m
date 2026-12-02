import {
  PAL,
  applyOutline,
  createCanvas,
  drawArc,
  drawLine,
  fillEllipse,
  fillRect,
  fillTriangle,
} from './drawPrimitives.mjs';

export function generateHornCanvas(classIdx, varIdx) {
  const c = createCanvas(40, 36);
  const cx = 20;

  if (classIdx === 0) {
    fillTriangle(c, cx, 4 + varIdx, cx - 7, 30, cx + 7, 30, PAL.BELLY);
    if (varIdx >= 3) fillTriangle(c, cx, 4 + varIdx, cx - 3, 18, cx + 3, 18, PAL.ACCENT);
  } else if (classIdx === 1) {
    drawArc(c, cx - 8, 22, 7, 10, 140, 290, PAL.BELLY, 4.2);
    drawArc(c, cx + 8, 22, 7, 10, -110, 40, PAL.BELLY, 4.2);
  } else if (classIdx === 2) {
    drawLine(c, cx, 31, cx, 16, PAL.SHADOW, 2.4);
    fillEllipse(c, cx - 7, 15, 7, 4.2, PAL.ACCENT);
    fillEllipse(c, cx + 7, 13, 7, 4.2, PAL.HI);
  } else if (classIdx === 3) {
    drawArc(c, cx, 14, 12, 4.5, 0, 360, PAL.ACCENT, 2.8);
    if (varIdx % 2 === 0) fillRect(c, cx - 2, 8, 4, 12, [0, 0, 0], 0);
  } else if (classIdx === 4) {
    fillTriangle(c, cx, 5, cx - 6, 28, cx + 6, 28, PAL.ACCENT);
    fillTriangle(c, cx - 9, 12, cx - 14, 29, cx - 4, 29, PAL.HI);
    fillTriangle(c, cx + 9, 12, cx + 4, 29, cx + 14, 29, PAL.HI);
  } else {
    drawLine(c, cx - 5, 30, cx - 11, 10, PAL.MID, 3);
    drawLine(c, cx + 5, 30, cx + 11, 10, PAL.MID, 3);
    drawLine(c, cx - 8, 20, cx - 15, 14, PAL.HI, 2);
    drawLine(c, cx + 8, 20, cx + 15, 14, PAL.HI, 2);
  }

  // 6 distinct structural modifiers (varIdx 0..5)
  if (varIdx === 1) {
    drawLine(c, cx - 12, 22, cx + 12, 22, PAL.SHADOW, 2.0);
    drawLine(c, cx - 10, 15, cx + 10, 15, PAL.SHADOW, 2.0);
  } else if (varIdx === 2) {
    fillEllipse(c, cx, 5, 4.5, 4.5, PAL.GLINT);
  } else if (varIdx === 3) {
    fillTriangle(c, cx - 16, 20, cx - 7, 29, cx - 4, 21, PAL.ACCENT);
    fillTriangle(c, cx + 16, 20, cx + 7, 29, cx + 4, 21, PAL.ACCENT);
  } else if (varIdx === 4) {
    fillRect(c, cx - 16, 27, 32, 4, PAL.ACCENT);
  } else if (varIdx === 5) {
    fillEllipse(c, cx - 11, 7, 3.6, 3.6, PAL.GLINT);
    fillEllipse(c, cx + 11, 7, 3.6, 3.6, PAL.GLINT);
  }

  applyOutline(c, PAL.INK);
  return c;
}

export function generateBackCanvas(classIdx, varIdx) {
  const c = createCanvas(48, 38);
  const cx = 24;
  const cy = 20;

  if (classIdx === 0) {
    fillEllipse(c, cx, cy, 16, 11, PAL.BELLY);
    fillEllipse(c, cx - 2, cy - 2, 11, 7, PAL.MID);
  } else if (classIdx === 1) {
    fillTriangle(c, cx - 2, cy, 4, 6 + varIdx, 10, 30, PAL.HI);
    fillTriangle(c, cx + 2, cy, 44, 6 + varIdx, 38, 30, PAL.MID);
  } else if (classIdx === 2) {
    for (let k = -1; k <= 1; k++) {
      fillTriangle(c, cx + k * 9, 5 + Math.abs(k) * 3, cx + k * 9 - 6, 28, cx + k * 9 + 6, 28, PAL.ACCENT);
    }
  } else if (classIdx === 3) {
    fillEllipse(c, cx, cy - 2, 17, 10, PAL.ACCENT);
    fillRect(c, cx - 14, cy + 2, 28, 7, PAL.BELLY);
  } else if (classIdx === 4) {
    fillTriangle(c, cx, 7, 5, 31, 43, 31, PAL.SHADOW);
    fillTriangle(c, cx, 11, 11, 28, 37, 28, PAL.MID);
  } else {
    fillRect(c, cx - 12, cy - 8, 24, 18, PAL.MID);
    fillTriangle(c, cx - 6, 4, cx - 12, 16, cx, 16, PAL.ACCENT);
    fillTriangle(c, cx + 6, 4, cx, 16, cx + 12, 16, PAL.ACCENT);
  }

  // 6 distinct structural back details (varIdx 0..5)
  if (varIdx === 1) {
    fillEllipse(c, cx - 12, cy - 10, 4.0, 3.5, PAL.GLINT);
    fillEllipse(c, cx + 12, cy - 10, 4.0, 3.5, PAL.GLINT);
    fillEllipse(c, cx, cy - 12, 4.0, 3.5, PAL.GLINT);
  } else if (varIdx === 2) {
    for (let k = -2; k <= 2; k++) fillEllipse(c, cx + k * 6, cy + 12, 3.6, 3.6, PAL.HI);
  } else if (varIdx === 3) {
    fillRect(c, cx - 20, cy - 2, 40, 4, PAL.ACCENT);
  } else if (varIdx === 4) {
    fillTriangle(c, cx, 2, cx - 6, 13, cx + 6, 13, PAL.GLINT);
  } else if (varIdx === 5) {
    drawLine(c, cx - 17, cy - 12, cx + 17, cy + 12, PAL.RUBY, 2.4);
    drawLine(c, cx + 17, cy - 12, cx - 17, cy + 12, PAL.RUBY, 2.4);
  }

  applyOutline(c, PAL.INK);
  return c;
}

export function generateTailCanvas(classIdx, varIdx) {
  const c = createCanvas(40, 40);
  const bx = 32;
  const by = 29;

  if (classIdx === 0) {
    drawLine(c, bx, by, 15, 17, PAL.SHADOW, 3.5);
    fillEllipse(c, 13, 14, 8, 6.5, PAL.MID);
    fillEllipse(c, 10, 11, 4.5, 4.0, PAL.GLINT);
  } else if (classIdx === 1) {
    drawLine(c, bx, by, 18, 20, PAL.MID, 3.5);
    fillTriangle(c, 18, 20, 4, 8, 12, 22, PAL.ACCENT);
    fillTriangle(c, 18, 20, 5, 29, 15, 25, PAL.HI);
  } else if (classIdx === 2) {
    drawArc(c, 18, 22, 11, 9, 130, 350, PAL.MID, 3.2);
    fillEllipse(c, 12, 13, 4.5, 4.5, PAL.ACCENT);
  } else if (classIdx === 3) {
    drawLine(c, bx, by, 14, 16, PAL.SHADOW, 3);
    fillEllipse(c, 12, 14, 7.5, 7.5, PAL.BELLY);
    fillEllipse(c, 11, 13, 3.2, 3.2, PAL.ACCENT);
  } else if (classIdx === 4) {
    for (let k = -1; k <= 1; k++) {
      fillTriangle(c, bx - 4, by - 3, 6 + k * 4, 8 + Math.abs(k) * 5, 14 + k * 4, 21, k === 0 ? PAL.ACCENT : PAL.HI);
    }
  } else {
    drawLine(c, bx, by, 16, 20, PAL.INK, 2.6);
    fillEllipse(c, 13, 15, 6, 7.5, PAL.ACCENT);
    fillEllipse(c, 13, 13, 3.2, 4.0, PAL.GLINT);
  }

  // 6 distinct structural tail tips/modifiers (varIdx 0..5)
  if (varIdx === 1) {
    drawLine(c, 22, 26, 28, 17, PAL.GLINT, 2.0);
    drawLine(c, 17, 23, 23, 14, PAL.GLINT, 2.0);
  } else if (varIdx === 2) {
    fillTriangle(c, 3, 4, 12, 9, 8, 15, PAL.GLINT);
  } else if (varIdx === 3) {
    fillEllipse(c, 6, 23, 4.5, 4.0, PAL.ACCENT);
  } else if (varIdx === 4) {
    drawArc(c, 12, 13, 10.5, 10.5, 175, 325, PAL.HI, 1.8);
  } else if (varIdx === 5) {
    fillEllipse(c, 18, 7, 4.0, 4.0, PAL.RUBY);
    fillEllipse(c, 6, 18, 4.0, 4.0, PAL.RUBY);
  }

  applyOutline(c, PAL.INK);
  return c;
}
