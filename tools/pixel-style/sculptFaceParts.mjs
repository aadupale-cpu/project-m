import {
  MAT,
  allocPart,
  carveHole,
  createSculptBuffer,
  etchCrease,
  finalizePixelStyleCanvas,
  mirrorSculptSymmetric,
  sculptCurveTube,
  sculptLobe,
  sculptPolyPlate,
} from './sculptEngine.mjs';

const IRIS_BY_CLASS = [
  MAT.IRIS_0, // Class_01 Ichor: azure human iris
  MAT.IRIS_1, // Class_02 Pyre: amber fever iris
  MAT.IRIS_2, // Class_03 Spore: emerald moss iris
  MAT.IRIS_4, // Class_04 Nerve: pale synaptic slate
  MAT.IRIS_5, // Class_05 Marrow: blood-rose marrow iris
  MAT.IRIS_3, // Class_06 Choir: violet reliquary iris
];

export function generatePixelStyleEyesCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(176, 96);
  const lx = 60;
  const ly = 52;
  const irisMat = IRIS_BY_CLASS[classIdx];

  // 1. Six distinct human-vestige eye anatomy families (drawn on left side, mirrored cleanly)
  const scleraId = allocPart(buf);
  if (classIdx === 0) {
    // Wide dewy abyssal-human eye
    sculptLobe(buf, { cx: lx, cy: ly, rx: 18, ry: 17, rotDeg: -6, z: 0, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 3, cy: ly + 1, rx: 12.5, ry: 13.5, z: 0.4, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 4, cy: ly + 1, rx: 6.5, ry: 8.0, z: 0.7, partId: scleraId, mat: MAT.DARK });
    sculptCurveTube(buf, { points: [[lx - 19, ly - 6], [lx, ly - 18], [lx + 18, ly - 8]], rStart: 2.5, rMid: 4.5, rEnd: 2.5, z: 1.5, mat: MAT.PRIMARY });
  } else if (classIdx === 1) {
    // Fierce upturned almond human eye
    sculptLobe(buf, { cx: lx, cy: ly, rx: 20, ry: 13, rotDeg: -14, power: 1.85, z: 0, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 3, cy: ly, rx: 10.5, ry: 11.5, z: 0.4, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 3, cy: ly, rx: 4.2, ry: 8.5, z: 0.7, partId: scleraId, mat: MAT.DARK });
    sculptPolyPlate(buf, { verts: [[lx - 22, ly - 2], [lx - 2, ly - 16], [lx + 21, ly - 9], [lx + 18, ly - 3]], bevel: 3, z: 1.5, mat: MAT.ACCENT });
  } else if (classIdx === 2) {
    // Heavy-lidded melancholic human eye
    sculptLobe(buf, { cx: lx, cy: ly + 2, rx: 19, ry: 14, z: 0, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 2, cy: ly + 3, rx: 11, ry: 10.5, z: 0.4, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 2, cy: ly + 3, rx: 5.5, ry: 5.5, z: 0.7, partId: scleraId, mat: MAT.DARK });
    // Drooping upper eyelid hood
    sculptLobe(buf, { cx: lx, cy: ly - 7, rx: 20, ry: 8.5, rotDeg: 5, z: 1.6, mat: MAT.PRIMARY });
  } else if (classIdx === 3) {
    // Wide startled synaptic-ring eye
    sculptLobe(buf, { cx: lx, cy: ly, rx: 19, ry: 19, z: 0, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 2, cy: ly, rx: 13, ry: 13, z: 0.4, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 2, cy: ly, rx: 8.5, ry: 8.5, z: 0.55, partId: scleraId, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: lx + 2, cy: ly, rx: 4.8, ry: 4.8, z: 0.75, partId: scleraId, mat: MAT.DARK });
  } else if (classIdx === 4) {
    // Sharp armored-brow stoic eye
    sculptPolyPlate(buf, { verts: [[lx - 20, ly - 6], [lx + 4, ly - 13], [lx + 20, ly + 1], [lx + 4, ly + 13], [lx - 16, ly + 9]], bevel: 4, z: 0, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 2, cy: ly + 1, rx: 10, ry: 10, z: 0.4, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 2, cy: ly + 1, rx: 5, ry: 5, z: 0.7, partId: scleraId, mat: MAT.DARK });
    sculptPolyPlate(buf, { verts: [[lx - 22, ly - 10], [lx + 6, ly - 17], [lx + 22, ly - 4], [lx - 18, ly - 3]], bevel: 3.5, z: 1.7, mat: MAT.PRIMARY });
  } else {
    // Hollowed Choir reliquary eye with concentric ring
    sculptLobe(buf, { cx: lx, cy: ly, rx: 18, ry: 16, z: 0, partId: scleraId, mat: MAT.DARK });
    sculptLobe(buf, { cx: lx, cy: ly, rx: 14, ry: 12.5, z: 0.3, partId: scleraId, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: lx + 2, cy: ly, rx: 9.5, ry: 9.5, z: 0.5, partId: scleraId, mat: irisMat });
    sculptLobe(buf, { cx: lx + 2, cy: ly, rx: 4.2, ry: 6.5, z: 0.75, partId: scleraId, mat: MAT.DARK });
  }

  // Crisp twin specular catchlights (preserved pure white in shader)
  sculptLobe(buf, { cx: lx - 4, cy: ly - 5, rx: 4.2, ry: 3.6, z: 2.4, mat: MAT.GLINT });
  sculptLobe(buf, { cx: lx + 7, cy: ly + 5, rx: 2.3, ry: 2.3, z: 2.4, mat: MAT.GLINT });

  // 2. Six distinct structural variety modifiers (v01..v06)
  if (varIdx === 0) {
    // Tear-duct blush cushion
    sculptLobe(buf, { cx: lx - 13, cy: ly + 16, rx: 10, ry: 5.5, rotDeg: 10, z: 1.8, mat: MAT.BLUSH });
  } else if (varIdx === 1) {
    // Swept triple wing-lashes
    for (let k = 0; k < 3; k++) {
      sculptCurveTube(buf, {
        points: [[lx - 14 + k * 6, ly - 10 - k * 2], [lx - 24 + k * 4, ly - 18 - k * 4], [lx - 31 + k * 5, ly - 24 - k * 3]],
        rStart: 3.2, rEnd: 1.0, z: 1.9, mat: MAT.ACCENT,
      });
    }
  } else if (varIdx === 2) {
    // Brass/bone orbital frame ring + cheek rivet
    sculptCurveTube(buf, {
      points: [[lx - 22, ly + 4], [lx - 12, ly + 22], [lx + 16, ly + 16]],
      rStart: 2.8, rMid: 3.4, rEnd: 2.4, z: 2.0, mat: MAT.GOLD,
    });
  } else if (varIdx === 3) {
    // Wounded surgical suture scar beneath eye
    sculptCurveTube(buf, {
      points: [[lx - 18, ly + 18], [lx, ly + 22], [lx + 16, ly + 17]],
      rStart: 2.2, rMid: 2.6, rEnd: 2.0, z: 2.0, mat: MAT.CRIMSON,
    });
    for (let s = -1; s <= 1; s++) {
      etchCrease(buf, [[lx + s * 9, ly + 14], [lx + s * 9, ly + 25]], 1.8, true, 2.2);
    }
  } else if (varIdx === 4) {
    // Sculpted crest-brow plume
    sculptCurveTube(buf, {
      points: [[lx + 18, ly - 14], [lx - 2, ly - 26], [lx - 28, ly - 22]],
      rStart: 4.5, rMid: 6.5, rEnd: 2.0, z: 2.1, mat: MAT.BELLY,
    });
  } else if (varIdx === 5) {
    // Wounded tear-drop gem + winged brow
    sculptPolyPlate(buf, {
      verts: [[lx - 15, ly + 13], [lx - 11, ly + 26], [lx - 6, ly + 15]],
      bevel: 2.5, z: 2.1, mat: MAT.CRIMSON,
    });
    sculptCurveTube(buf, {
      points: [[lx + 14, ly - 15], [lx - 4, ly - 23], [lx - 22, ly - 28]],
      rStart: 3.5, rMid: 5.0, rEnd: 1.5, z: 2.1, mat: MAT.ACCENT,
    });
  }

  // Mirror with slight 3/4 isometric foreshortening on the far (right) eye so it sits cleanly inside the cheek
  const half = Math.floor(buf.w / 2);
  for (let y = 0; y < buf.h; y++) {
    for (let dx = 0; dx < half; dx++) {
      const rx = half + dx;
      const srcDx = Math.round(dx / 0.84);
      const sx = half - 1 - srcDx;
      if (sx < 0 || sx >= half) continue;
      const src = y * buf.w + sx;
      if (buf.matBuf[src] === MAT.NONE) continue;
      const dst = y * buf.w + rx;
      buf.zBuf[dst] = buf.zBuf[src];
      buf.partBuf[dst] = buf.partBuf[src] + 500;
      buf.matBuf[dst] = buf.matBuf[src];
      buf.nxBuf[dst] = -buf.nxBuf[src];
      buf.nyBuf[dst] = buf.nyBuf[src];
      buf.nzBuf[dst] = buf.nzBuf[src];
      buf.inkBuf[dst] = buf.inkBuf[src];
    }
  }

  // Center bridge / third-eye reliquary accents for extra silhouette richness
  if (varIdx === 2) {
    sculptLobe(buf, { cx: 88, cy: 26, rx: 9, ry: 11, z: 2.2, mat: MAT.GOLD });
    sculptLobe(buf, { cx: 88, cy: 26, rx: 5, ry: 7, z: 2.5, mat: MAT.CRIMSON });
  } else if (varIdx === 4) {
    sculptPolyPlate(buf, { verts: [[88, 10], [77, 30], [88, 36], [99, 30]], bevel: 3.5, z: 2.2, mat: MAT.ACCENT });
  } else if (varIdx === 5) {
    // Awakened vertical third eye on forehead
    sculptLobe(buf, { cx: 88, cy: 24, rx: 8, ry: 14, z: 2.2, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: 88, cy: 24, rx: 4, ry: 8, z: 2.5, mat: MAT.CRIMSON });
    sculptLobe(buf, { cx: 86, cy: 20, rx: 2.2, ry: 2.2, z: 2.8, mat: MAT.GLINT });
  }

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}

export function generatePixelStyleEarsCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(192, 128);

  // Sculpt left ear in [6..86, 8..116], then mirror cleanly to [106..186]
  if (classIdx === 0) {
    // Ichor webbed fin-frill ear
    const finId = allocPart(buf);
    sculptPolyPlate(buf, {
      verts: [[58, 96], [14, 78], [10, 42 - varIdx * 3], [36, 20], [66, 68]],
      bevel: 5, z: 0, partId: finId, mat: MAT.ACCENT,
    });
    for (let r = 0; r < 3; r++) {
      sculptCurveTube(buf, {
        points: [[60, 88 - r * 8], [34, 66 - r * 14], [14 + r * 8, 44 - r * 10]],
        rStart: 4.5, rEnd: 2.0, z: 0.8, mat: MAT.PRIMARY,
      });
    }
  } else if (classIdx === 1) {
    // Pyre swept lupine/lynx tuft ear
    sculptCurveTube(buf, {
      points: [[62, 92], [36, 62], [16, 18 + varIdx * 2]],
      rStart: 19, rMid: 15, rEnd: 4, z: 0, mat: MAT.PRIMARY,
    });
    sculptCurveTube(buf, {
      points: [[58, 90], [38, 66], [24, 32 + varIdx * 2]],
      rStart: 10, rMid: 8, rEnd: 2.5, z: 0.7, mat: MAT.ACCENT,
    });
  } else if (classIdx === 2) {
    // Spore curled botanical leaf-frond ear
    const leafId = allocPart(buf);
    sculptLobe(buf, { cx: 38, cy: 60, rx: 28, ry: 16, rotDeg: 32 - varIdx * 3, power: 1.85, taperX: -0.25, z: 0, partId: leafId, mat: MAT.PRIMARY });
    sculptCurveTube(buf, {
      points: [[64, 84], [38, 60], [12, 42 - varIdx * 2]],
      rStart: 3.5, rEnd: 1.5, z: 0.8, mat: MAT.ACCENT,
    });
  } else if (classIdx === 3) {
    // Nerve triple-layered valkyrie wing-ear
    for (let f = 0; f < 3; f++) {
      sculptCurveTube(buf, {
        points: [[64, 92 - f * 8], [36 - f * 4, 68 - f * 14], [12 + f * 5, 28 + f * 14]],
        rStart: 10 - f * 1.5, rMid: 9 - f, rEnd: 2.5, z: 0.3 * (3 - f), mat: f === 0 ? MAT.BELLY : f === 1 ? MAT.PRIMARY : MAT.ACCENT,
      });
    }
  } else if (classIdx === 4) {
    // Marrow armored calcified shell/horn-ear
    sculptLobe(buf, { cx: 44, cy: 64, rx: 24, ry: 26, rotDeg: -15, power: 2.5, z: 0, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx: 46, cy: 68, rx: 13, ry: 14, rotDeg: -15, power: 2.4, z: 0.7, mat: MAT.ACCENT });
  } else {
    // Choir serrated bat/moth reliquary pinna
    sculptPolyPlate(buf, {
      verts: [[64, 96], [28, 94], [10, 62], [18, 20 + varIdx * 2], [46, 38], [66, 72]],
      bevel: 4.5, z: 0, mat: MAT.DARK,
    });
    sculptPolyPlate(buf, {
      verts: [[58, 88], [30, 82], [20, 56], [26, 32 + varIdx * 2], [52, 66]],
      bevel: 3.5, z: 0.6, mat: MAT.ACCENT,
    });
  }

  // 6 structural silhouette modifiers (v01..v06)
  if (varIdx === 1) {
    // Secondary lower spur lobe
    sculptPolyPlate(buf, { verts: [[44, 86], [8, 96], [28, 110]], bevel: 3.5, z: 1.1, mat: MAT.BELLY });
  } else if (varIdx === 2) {
    // Pierced golden reliquary hoop on outer helix
    sculptLobe(buf, { cx: 18, cy: 78, rx: 11, ry: 11, z: 1.4, mat: MAT.GOLD });
    carveHole(buf, 18, 78, 5, 5, 0, 1.6);
  } else if (varIdx === 3) {
    // Bioluminescent tip bulb / spore pearl
    sculptLobe(buf, { cx: 20, cy: 22, rx: 11, ry: 9, rotDeg: -20, z: 1.4, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: 17, cy: 19, rx: 3.5, ry: 3.5, z: 1.8, mat: MAT.GLINT });
  } else if (varIdx === 4) {
    // Twin transverse armor/gill clasps
    sculptLobe(buf, { cx: 36, cy: 48, rx: 18, ry: 4.5, rotDeg: -18, power: 2.6, z: 1.5, mat: MAT.BELLY });
    sculptLobe(buf, { cx: 40, cy: 68, rx: 18, ry: 4.5, rotDeg: -12, power: 2.6, z: 1.5, mat: MAT.BELLY });
  } else if (varIdx === 5) {
    // Tall dorsal ear-tuft spire
    sculptCurveTube(buf, {
      points: [[40, 44], [32, 20], [42, 8]],
      rStart: 8, rMid: 5.5, rEnd: 1.8, z: 1.5, mat: MAT.ACCENT,
    });
  }

  mirrorSculptSymmetric(buf);
  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}

export function generatePixelStyleMouthCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(112, 72);
  const cx = 56;
  const cy = 36;

  if (classIdx === 0) {
    // Ichor whiskered sea-pup / gill-lip smile
    sculptLobe(buf, { cx: cx - 12, cy: cy - 2, rx: 15, ry: 9, rotDeg: 10, z: 0.4, mat: MAT.BELLY });
    sculptLobe(buf, { cx: cx + 12, cy: cy - 2, rx: 15, ry: 9, rotDeg: -10, z: 0.4, mat: MAT.BELLY });
    etchCrease(buf, [[cx - 22, cy - 3], [cx - 11, cy + 7], [cx, cy - 1]], 2.2);
    etchCrease(buf, [[cx, cy - 1], [cx + 11, cy + 7], [cx + 22, cy - 3]], 2.2);
  } else if (classIdx === 1) {
    // Pyre roaring fanged maw
    sculptLobe(buf, { cx, cy: cy + 1, rx: 28, ry: 14, power: 2.4, z: 0, mat: MAT.DARK });
    sculptLobe(buf, { cx, cy: cy + 8, rx: 16, ry: 7, z: 0.3, mat: MAT.CRIMSON });
    for (let k = -2; k <= 2; k++) {
      const tx = cx + k * 9;
      sculptPolyPlate(buf, { verts: [[tx - 4, cy - 11], [tx + 4, cy - 11], [tx, cy - 1]], bevel: 2, z: 0.9, mat: MAT.GLINT });
    }
  } else if (classIdx === 2) {
    // Spore petal-beak / seed-cracker mandibles
    sculptPolyPlate(buf, { verts: [[cx, cy - 16], [cx - 24, cy + 2], [cx, cy + 6], [cx + 24, cy + 2]], bevel: 4, z: 0.6, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[cx - 16, cy + 3], [cx, cy + 18], [cx + 16, cy + 3]], bevel: 3.5, z: 0.3, mat: MAT.PRIMARY });
  } else if (classIdx === 3) {
    // Nerve hooked raptorial beak / twin upward tusks
    sculptLobe(buf, { cx, cy: cy + 2, rx: 25, ry: 11, z: 0, mat: MAT.DARK });
    sculptPolyPlate(buf, { verts: [[cx - 22, cy + 8], [cx - 28, cy - 14], [cx - 11, cy + 2]], bevel: 3, z: 1.0, mat: MAT.BELLY });
    sculptPolyPlate(buf, { verts: [[cx + 22, cy + 8], [cx + 28, cy - 14], [cx + 11, cy + 2]], bevel: 3, z: 1.0, mat: MAT.BELLY });
  } else if (classIdx === 4) {
    // Marrow riveted ossified jaw-plate
    sculptLobe(buf, { cx, cy: cy + 2, rx: 26, ry: 14, power: 2.7, z: 0, mat: MAT.BELLY });
    for (let k = -1; k <= 1; k++) {
      sculptPolyPlate(buf, { verts: [[cx + k * 13 - 5, cy - 9], [cx + k * 13, cy - 17], [cx + k * 13 + 5, cy - 9]], bevel: 2.5, z: 0.8, mat: MAT.PRIMARY });
    }
    etchCrease(buf, [[cx - 20, cy + 2], [cx, cy - 4], [cx + 20, cy + 2]], 2.0);
  } else {
    // Choir porcelain O-hymn / sutured muzzle
    sculptLobe(buf, { cx, cy, rx: 17, ry: 17, z: 0, mat: MAT.BELLY });
    sculptLobe(buf, { cx, cy: cy + 2, rx: 10, ry: 11, z: 0.4, mat: MAT.DARK });
    sculptLobe(buf, { cx, cy: cy + 7, rx: 6.5, ry: 4.5, z: 0.7, mat: MAT.CRIMSON });
  }

  // 6 structural mouth varieties (v01..v06)
  if (varIdx === 1) {
    // Twin downward saber fangs
    sculptPolyPlate(buf, { verts: [[cx - 19, cy + 2], [cx - 11, cy + 2], [cx - 15, cy + 20]], bevel: 2.5, z: 1.4, mat: MAT.GLINT });
    sculptPolyPlate(buf, { verts: [[cx + 11, cy + 2], [cx + 19, cy + 2], [cx + 15, cy + 20]], bevel: 2.5, z: 1.4, mat: MAT.GLINT });
  } else if (varIdx === 2) {
    // Drooping tongue / nectar droplet
    sculptLobe(buf, { cx: cx + 3, cy: cy + 16, rx: 9, ry: 11, rotDeg: -10, z: 1.3, mat: MAT.CRIMSON });
    sculptLobe(buf, { cx: cx + 1, cy: cy + 13, rx: 2.5, ry: 3.5, z: 1.6, mat: MAT.GLINT });
  } else if (varIdx === 3) {
    // Long sweeping sensory barbels / whiskers
    sculptCurveTube(buf, { points: [[cx - 20, cy], [cx - 36, cy - 6], [cx - 48, cy + 10]], rStart: 3.5, rEnd: 1.2, z: 1.4, mat: MAT.ACCENT });
    sculptCurveTube(buf, { points: [[cx + 20, cy], [cx + 36, cy - 6], [cx + 48, cy + 10]], rStart: 3.5, rEnd: 1.2, z: 1.4, mat: MAT.ACCENT });
  } else if (varIdx === 4) {
    // Armored chin spike / beard-tuft
    sculptPolyPlate(buf, { verts: [[cx - 12, cy + 12], [cx + 12, cy + 12], [cx, cy + 29]], bevel: 3.5, z: 1.3, mat: MAT.ACCENT });
  } else if (varIdx === 5) {
    // Cheek tusks + stitched corners
    sculptCurveTube(buf, { points: [[cx - 24, cy + 6], [cx - 36, cy - 2], [cx - 32, cy - 18]], rStart: 5.0, rEnd: 1.5, z: 1.5, mat: MAT.GOLD });
    sculptCurveTube(buf, { points: [[cx + 24, cy + 6], [cx + 36, cy - 2], [cx + 32, cy - 18]], rStart: 5.0, rEnd: 1.5, z: 1.5, mat: MAT.GOLD });
  }

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}
