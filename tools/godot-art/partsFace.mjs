import {
  PAL,
  applyOutline,
  createCanvas,
  drawArc,
  drawLine,
  fillEllipse,
  fillRect,
  fillTriangle,
  mirrorHorizontalToRight,
  setPx,
} from './drawPrimitives.mjs';

export function generateEyesCanvas(classIdx, varIdx) {
  const c = createCanvas(44, 24);
  const lx = 13;
  const ly = 13;

  // 6 distinct eye silhouette families (classIdx 0..5)
  if (classIdx === 0) {
    fillEllipse(c, lx, ly, 4.0, 4.4, PAL.INK);
    fillRect(c, lx - 2, ly - 3, 2, 2, PAL.GLINT);
    setPx(c, lx + 1, ly + 1, PAL.ACCENT);
  } else if (classIdx === 1) {
    fillEllipse(c, lx, ly, 4.4, 3.4, PAL.GLINT);
    fillEllipse(c, lx + 1, ly, 2.0, 3.0, PAL.INK);
    setPx(c, lx, ly - 1, PAL.ACCENT);
  } else if (classIdx === 2) {
    fillEllipse(c, lx, ly + 1, 4.2, 2.6, PAL.INK);
    fillRect(c, lx - 4, ly - 2, 9, 2, PAL.MID);
    setPx(c, lx - 1, ly + 1, PAL.GLINT);
  } else if (classIdx === 3) {
    fillEllipse(c, lx, ly, 4.6, 4.6, PAL.INK);
    fillRect(c, lx - 1, ly - 2, 3, 1, PAL.GLINT);
    fillRect(c, lx, ly - 3, 1, 3, PAL.GLINT);
    setPx(c, lx + 2, ly + 2, PAL.ACCENT);
  } else if (classIdx === 4) {
    fillTriangle(c, lx - 5, ly - 3, lx + 5, ly, lx - 3, ly + 4, PAL.INK);
    fillRect(c, lx - 1, ly - 1, 2, 2, PAL.ACCENT);
  } else {
    fillEllipse(c, lx, ly, 4.2, 4.2, PAL.ACCENT);
    fillEllipse(c, lx, ly, 2.4, 2.4, PAL.INK);
    setPx(c, lx - 1, ly - 1, PAL.GLINT);
  }

  // 6 distinct eye accessories/markings (varIdx 0..5)
  if (varIdx === 0) {
    fillEllipse(c, lx - 4, ly + 4, 2.2, 1.2, PAL.CHEEK);
  } else if (varIdx === 1) {
    drawLine(c, lx - 5, ly - 3, lx - 7, ly - 5, PAL.INK, 1);
    drawLine(c, lx - 3, ly - 4, lx - 4, ly - 7, PAL.INK, 1);
  } else if (varIdx === 2) {
    drawArc(c, lx, ly, 5.5, 5.5, 0, 360, PAL.ACCENT, 1);
  } else if (varIdx === 3) {
    drawLine(c, lx - 4, ly + 5, lx + 4, ly + 5, PAL.RUBY, 1.2);
    setPx(c, lx - 2, ly + 4, PAL.INK);
    setPx(c, lx + 2, ly + 4, PAL.INK);
  } else if (varIdx === 4) {
    drawLine(c, lx - 5, ly - 6, lx + 4, ly - 5, PAL.HI, 1.6);
  } else {
    drawLine(c, lx - 4, ly - 5, lx + 4, ly - 7, PAL.ACCENT, 1.5);
    fillEllipse(c, lx - 4, ly + 4, 2.4, 1.4, PAL.RUBY);
  }

  mirrorHorizontalToRight(c, 21);

  // Center forehead structural detail for variety differentiation
  if (varIdx === 2) fillEllipse(c, 22, 6, 2.6, 2.2, PAL.RUBY);
  else if (varIdx === 4) fillTriangle(c, 22, 3, 19, 8, 25, 8, PAL.ACCENT);
  else if (varIdx === 5) {
    fillEllipse(c, 22, 5, 3.0, 2.2, PAL.INK);
    setPx(c, 22, 5, PAL.GLINT);
  }
  return c;
}

export function generateEarsCanvas(classIdx, varIdx) {
  const c = createCanvas(48, 32);
  // Draw left ear cleanly, then mirror symmetrically across x=23..24
  if (classIdx === 0) {
    fillTriangle(c, 8, 4 + varIdx, 3, 25, 17, 25, PAL.MID);
    fillTriangle(c, 9, 10 + varIdx, 6, 23, 14, 23, PAL.ACCENT);
  } else if (classIdx === 1) {
    fillEllipse(c, 9, 18, 5.5, 9.5 - varIdx * 0.5, PAL.MID);
    fillEllipse(c, 10, 20, 3.0, 5.5, PAL.ACCENT);
  } else if (classIdx === 2) {
    fillTriangle(c, 4, 7, 16, 14, 6, 26, PAL.HI);
    drawLine(c, 4, 7, 16, 14, PAL.ACCENT, 1.5);
    drawLine(c, 5, 16, 16, 18, PAL.ACCENT, 1.5);
  } else if (classIdx === 3) {
    fillEllipse(c, 8, 12, 4.5, 8.5, PAL.HI);
    fillEllipse(c, 12, 16, 4.0, 7.0, PAL.MID);
    fillEllipse(c, 6, 8, 3.0, 4.5, PAL.ACCENT);
  } else if (classIdx === 4) {
    fillEllipse(c, 11, 14, 6.8, 6.8, PAL.MID);
    fillEllipse(c, 11, 15, 3.6, 3.6, PAL.ACCENT);
  } else {
    fillTriangle(c, 4, 5, 18, 14, 14, 26, PAL.SHADOW);
    fillTriangle(c, 4, 5, 10, 21, 5, 22, PAL.ACCENT);
  }

  // 6 structural ear modifiers (varIdx 0..5)
  if (varIdx === 1) fillTriangle(c, 4, 10, 1, 5, 9, 8, PAL.HI);
  else if (varIdx === 2) drawArc(c, 4, 21, 3.6, 3.6, 0, 360, PAL.GLINT, 1.3);
  else if (varIdx === 3) fillEllipse(c, 10, 5, 3.8, 2.6, PAL.ACCENT);
  else if (varIdx === 4) {
    fillRect(c, 2, 11, 13, 2, PAL.GLINT);
    fillRect(c, 3, 17, 13, 2, PAL.GLINT);
  } else if (varIdx === 5) {
    fillTriangle(c, 11, 1, 6, 10, 16, 10, PAL.ACCENT);
  }

  mirrorHorizontalToRight(c, 23);
  applyOutline(c, PAL.INK);
  return c;
}

export function generateMouthCanvas(classIdx, varIdx) {
  const c = createCanvas(28, 18);
  const cx = 14;
  const cy = 9;

  if (classIdx === 0) {
    drawArc(c, cx - 3, cy, 3.2, 2.6, 10, 170, PAL.INK, 1.4);
    drawArc(c, cx + 3, cy, 3.2, 2.6, 10, 170, PAL.INK, 1.4);
  } else if (classIdx === 1) {
    fillRect(c, cx - 7, cy - 2, 14, 5, PAL.INK);
    for (let x = cx - 5; x <= cx + 5; x += 3) fillRect(c, x, cy - 1, 2, 3, PAL.GLINT);
  } else if (classIdx === 2) {
    fillTriangle(c, cx, cy - 4, cx - 6, cy + 2, cx + 6, cy + 2, PAL.ACCENT);
    fillTriangle(c, cx, cy + 5, cx - 4, cy + 1, cx + 4, cy + 1, PAL.ACCENT_DARK);
  } else if (classIdx === 3) {
    fillEllipse(c, cx, cy, 7, 3.6, PAL.INK);
    fillTriangle(c, cx - 5, cy + 2, cx - 7, cy - 4, cx - 3, cy + 1, PAL.GLINT);
    fillTriangle(c, cx + 5, cy + 2, cx + 7, cy - 4, cx + 3, cy + 1, PAL.GLINT);
  } else if (classIdx === 4) {
    fillEllipse(c, cx, cy, 5.5, 3.2, PAL.BELLY);
    fillEllipse(c, cx, cy - 1, 2.2, 1.4, PAL.INK);
  } else {
    fillEllipse(c, cx, cy, 4.0, 4.2, PAL.INK);
    fillEllipse(c, cx, cy + 1, 2.2, 1.6, PAL.RUBY);
  }

  // 6 structural mouth details (varIdx 0..5)
  if (varIdx === 1) {
    fillRect(c, cx - 4, cy + 2, 2, 3, PAL.GLINT);
    fillRect(c, cx + 2, cy + 2, 2, 3, PAL.GLINT);
  } else if (varIdx === 2) {
    fillEllipse(c, cx, cy + 4, 2.8, 2.2, PAL.RUBY);
  } else if (varIdx === 3) {
    drawLine(c, cx - 6, cy, cx - 11, cy - 2, PAL.INK, 1);
    drawLine(c, cx + 6, cy, cx + 11, cy - 2, PAL.INK, 1);
  } else if (varIdx === 4) {
    fillTriangle(c, cx, cy + 7, cx - 3, cy + 3, cx + 3, cy + 3, PAL.HI);
  } else if (varIdx === 5) {
    drawLine(c, cx - 8, cy - 2, cx - 8, cy + 3, PAL.RUBY, 1.2);
    drawLine(c, cx + 8, cy - 2, cx + 8, cy + 3, PAL.RUBY, 1.2);
  }

  applyOutline(c, PAL.INK);
  return c;
}
