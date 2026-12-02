import {
  MAT,
  allocPart,
  carveHole,
  createSculptBuffer,
  etchCrease,
  finalizePixelStyleCanvas,
  sculptCurveTube,
  sculptLobe,
  sculptPolyPlate,
} from './sculptEngine.mjs';

export function generatePixelStyleHornCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(160, 144);
  const cx = 80;
  const by = 114;

  // Root cranial socket cushion
  sculptLobe(buf, { cx, cy: by + 2, rx: 24, ry: 9, power: 2.3, z: 0, mat: MAT.PRIMARY });

  if (classIdx === 0) {
    // Ichor spiraled lance + bioluminescent lure
    sculptCurveTube(buf, {
      points: [[cx - 2, by], [cx + 6, 70], [cx + 14, 22 + varIdx * 2]],
      rStart: 18, rMid: 10, rEnd: 2.5, z: 0.5, mat: MAT.BELLY,
    });
    for (let k = 0; k < 3; k++) {
      const ry = 96 - k * 20;
      etchCrease(buf, [[cx - 12 + k * 2, ry + 4], [cx + 14 - k, ry - 5]], 2.0);
    }
    if (varIdx >= 2) {
      sculptCurveTube(buf, {
        points: [[cx + 8, 44], [cx + 34, 26], [cx + 38, 48]],
        rStart: 3.5, rEnd: 2.0, z: 0.4, mat: MAT.ACCENT,
      });
      sculptLobe(buf, { cx: 38 + cx, cy: 52, rx: 8, ry: 8, z: 0.9, mat: MAT.ACCENT });
    }
  } else if (classIdx === 1) {
    // Pyre twin swept furnace horns
    sculptCurveTube(buf, {
      points: [[cx - 14, by - 2], [cx - 46, 78], [cx - 28, 22 + varIdx * 2]],
      rStart: 15, rMid: 11, rEnd: 3.0, z: 0.5, mat: MAT.BELLY,
    });
    sculptCurveTube(buf, {
      points: [[cx + 14, by - 2], [cx + 46, 78], [cx + 28, 22 + varIdx * 2]],
      rStart: 15, rMid: 11, rEnd: 3.0, z: 0.5, mat: MAT.BELLY,
    });
    sculptPolyPlate(buf, { verts: [[cx, 68], [cx - 12, by], [cx + 12, by]], bevel: 3.5, z: 1.0, mat: MAT.ACCENT });
  } else if (classIdx === 2) {
    // Spore arched stem + twin leaves + blossom bud
    sculptCurveTube(buf, {
      points: [[cx, by], [cx - 6, 76], [cx + 4, 42]],
      rStart: 8, rMid: 6, rEnd: 4, z: 0.4, mat: MAT.PRIMARY,
    });
    sculptLobe(buf, { cx: cx - 26, cy: 62, rx: 24, ry: 12, rotDeg: 24, taperX: -0.25, z: 0.8, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: cx + 26, cy: 56, rx: 24, ry: 12, rotDeg: -24, taperX: 0.25, z: 0.8, mat: MAT.BELLY });
    sculptLobe(buf, { cx: cx + 4, cy: 32, rx: 14, ry: 16, z: 1.2, mat: MAT.ACCENT });
  } else if (classIdx === 3) {
    // Nerve synaptic halo-ring + twin arc prongs
    sculptLobe(buf, { cx, cy: 52, rx: 42, ry: 18, z: 0.7, mat: MAT.ACCENT });
    carveHole(buf, cx, 52, 27, 9, 0, 1.0);
    sculptPolyPlate(buf, { verts: [[cx - 18, by], [cx - 8, 76], [cx - 2, by]], bevel: 3, z: 0.9, mat: MAT.BELLY });
    sculptPolyPlate(buf, { verts: [[cx + 2, by], [cx + 8, 76], [cx + 18, by]], bevel: 3, z: 0.9, mat: MAT.BELLY });
  } else if (classIdx === 4) {
    // Marrow tri-spired bone/crystal juggernaut crest
    sculptPolyPlate(buf, { verts: [[cx, 16], [cx - 22, by], [cx + 22, by]], bevel: 6, z: 0.8, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[cx - 38, 42], [cx - 52, by + 2], [cx - 16, by]], bevel: 4.5, z: 0.5, mat: MAT.BELLY });
    sculptPolyPlate(buf, { verts: [[cx + 38, 42], [cx + 16, by], [cx + 52, by + 2]], bevel: 4.5, z: 0.5, mat: MAT.BELLY });
  } else {
    // Choir branching reliquary antlers
    sculptCurveTube(buf, { points: [[cx - 12, by], [cx - 28, 70], [cx - 44, 24]], rStart: 9, rEnd: 3, z: 0.5, mat: MAT.PRIMARY });
    sculptCurveTube(buf, { points: [[cx + 12, by], [cx + 28, 70], [cx + 44, 24]], rStart: 9, rEnd: 3, z: 0.5, mat: MAT.PRIMARY });
    sculptCurveTube(buf, { points: [[cx - 28, 68], [cx - 52, 54], [cx - 60, 36]], rStart: 6, rEnd: 2, z: 0.6, mat: MAT.BELLY });
    sculptCurveTube(buf, { points: [[cx + 28, 68], [cx + 52, 54], [cx + 60, 36]], rStart: 6, rEnd: 2, z: 0.6, mat: MAT.BELLY });
    sculptLobe(buf, { cx, cy: 52, rx: 10, ry: 14, z: 1.1, mat: MAT.GOLD });
  }

  // 6 structural horn modifiers (v01..v06)
  if (varIdx === 1) {
    // Twin bone-ring clasps around base
    sculptLobe(buf, { cx, cy: 96, rx: 32, ry: 6, power: 2.5, z: 1.4, mat: MAT.GOLD });
  } else if (varIdx === 2) {
    // Floating crown pearl-star at apex
    sculptLobe(buf, { cx, cy: 20, rx: 13, ry: 13, z: 1.6, mat: MAT.GOLD });
    sculptLobe(buf, { cx: cx - 3, cy: 17, rx: 4.5, ry: 4.5, z: 1.9, mat: MAT.GLINT });
  } else if (varIdx === 3) {
    // Lateral cheek-wing sweeps
    sculptPolyPlate(buf, { verts: [[cx - 64, 76], [cx - 22, 114], [cx - 16, 86]], bevel: 4, z: 1.3, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[cx + 64, 76], [cx + 16, 86], [cx + 22, 114]], bevel: 4, z: 1.3, mat: MAT.ACCENT });
  } else if (varIdx === 4) {
    // Heavy diadem brow-band with ruby core
    sculptLobe(buf, { cx, cy: 112, rx: 52, ry: 9, power: 2.7, z: 1.5, mat: MAT.ACCENT });
    sculptLobe(buf, { cx, cy: 110, rx: 9, ry: 9, z: 1.8, mat: MAT.CRIMSON });
  } else if (varIdx === 5) {
    // Twin glowing satellite bulbs anchored on curved filaments
    sculptCurveTube(buf, { points: [[cx - 14, by - 4], [cx - 34, 72], [cx - 42, 32]], rStart: 4.0, rEnd: 2.5, z: 1.4, mat: MAT.PRIMARY });
    sculptCurveTube(buf, { points: [[cx + 14, by - 4], [cx + 34, 72], [cx + 42, 32]], rStart: 4.0, rEnd: 2.5, z: 1.4, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx: cx - 42, cy: 28, rx: 11, ry: 11, z: 1.7, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: cx + 42, cy: 28, rx: 11, ry: 11, z: 1.7, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: cx - 44, cy: 25, rx: 3.5, ry: 3.5, z: 2.0, mat: MAT.GLINT });
    sculptLobe(buf, { cx: cx + 40, cy: 25, rx: 3.5, ry: 3.5, z: 2.0, mat: MAT.GLINT });
  }

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}

export function generatePixelStyleBackCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(192, 152);
  const cx = 96;
  const cy = 84;

  if (classIdx === 0) {
    // Ichor coiled nautilus shell + dorsal sail
    const shellId = allocPart(buf);
    sculptLobe(buf, { cx: cx - 4, cy, rx: 58, ry: 42, rotDeg: -10, z: 0, partId: shellId, mat: MAT.BELLY });
    sculptLobe(buf, { cx: cx - 10, cy: cy + 4, rx: 36, ry: 26, rotDeg: -10, z: 0.6, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx: cx - 12, cy: cy + 6, rx: 16, ry: 13, z: 1.1, mat: MAT.ACCENT });
  } else if (classIdx === 1) {
    // Pyre twin swept volcanic wings / furnace vents
    sculptPolyPlate(buf, { verts: [[cx - 8, cy + 28], [18, 22 + varIdx * 3], [52, 116]], bevel: 6, z: 0.3, mat: MAT.BELLY });
    sculptPolyPlate(buf, { verts: [[cx + 8, cy + 28], [174, 22 + varIdx * 3], [140, 116]], bevel: 6, z: 0.5, mat: MAT.PRIMARY });
    sculptPolyPlate(buf, { verts: [[cx, 28], [cx - 24, 112], [cx + 24, 112]], bevel: 5, z: 0.9, mat: MAT.ACCENT });
  } else if (classIdx === 2) {
    // Spore three-lobed myco-blossom / succulent rosette
    sculptLobe(buf, { cx: cx - 36, cy: cy + 4, rx: 28, ry: 36, rotDeg: -22, z: 0.3, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx: cx + 36, cy: cy + 4, rx: 28, ry: 36, rotDeg: 22, z: 0.3, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx, cy: cy - 10, rx: 34, ry: 46, z: 0.8, mat: MAT.ACCENT });
    sculptLobe(buf, { cx, cy: cy + 26, rx: 56, ry: 15, z: 1.2, mat: MAT.BELLY });
  } else if (classIdx === 3) {
    // Nerve layered seraph-feather wing-pack
    for (let f = 0; f < 3; f++) {
      sculptCurveTube(buf, {
        points: [[cx, cy + 24], [cx - 34 - f * 12, cy - 8 - f * 10], [20 + f * 10, 26 + f * 22]],
        rStart: 14, rMid: 12, rEnd: 4, z: 0.3 * (3 - f), mat: f === 0 ? MAT.ACCENT : MAT.BELLY,
      });
      sculptCurveTube(buf, {
        points: [[cx, cy + 24], [cx + 34 + f * 12, cy - 8 - f * 10], [172 - f * 10, 26 + f * 22]],
        rStart: 14, rMid: 12, rEnd: 4, z: 0.3 * (3 - f), mat: f === 0 ? MAT.ACCENT : MAT.BELLY,
      });
    }
  } else if (classIdx === 4) {
    // Marrow armored fortress carapace + dorsal ridge
    sculptPolyPlate(buf, { verts: [[cx, 22], [22, 118], [170, 118]], bevel: 8, z: 0.2, mat: MAT.PRIMARY });
    sculptPolyPlate(buf, { verts: [[cx, 40], [46, 110], [146, 110]], bevel: 6, z: 0.8, mat: MAT.BELLY });
  } else {
    // Choir gothic cathedral reliquary + twin organ-spires
    sculptLobe(buf, { cx, cy: cy + 6, rx: 46, ry: 38, power: 2.8, z: 0.2, mat: MAT.PRIMARY });
    sculptPolyPlate(buf, { verts: [[cx - 26, 16], [cx - 44, 72], [cx - 8, 72]], bevel: 4.5, z: 0.8, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[cx + 26, 16], [cx + 8, 72], [cx + 44, 72]], bevel: 4.5, z: 0.8, mat: MAT.ACCENT });
    sculptLobe(buf, { cx, cy: cy + 6, rx: 16, ry: 22, z: 1.1, mat: MAT.GOLD });
  }

  // 6 structural back modifiers (v01..v06)
  if (varIdx === 1) {
    // Three glowing dorsal spore-pearls
    for (let k = -1; k <= 1; k++) {
      sculptLobe(buf, { cx: cx + k * 42, cy: cy - 36 + Math.abs(k) * 8, rx: 14, ry: 12, z: 1.6, mat: MAT.GOLD });
      sculptLobe(buf, { cx: cx + k * 42 - 3, cy: cy - 39 + Math.abs(k) * 8, rx: 4, ry: 4, z: 1.9, mat: MAT.GLINT });
    }
  } else if (varIdx === 2) {
    // Scalloped base skirt of 5 osteoderm plates
    for (let k = -2; k <= 2; k++) {
      sculptLobe(buf, { cx: cx + k * 24, cy: cy + 38, rx: 14, ry: 12, z: 1.6, mat: MAT.BELLY });
    }
  } else if (varIdx === 3) {
    // Wide horizontal stabilizer wing-bar
    sculptLobe(buf, { cx, cy: cy - 4, rx: 76, ry: 10, power: 2.6, z: 1.6, mat: MAT.ACCENT });
  } else if (varIdx === 4) {
    // Tall central dorsal spire crystal
    sculptPolyPlate(buf, { verts: [[cx, 8], [cx - 22, 58], [cx, 70], [cx + 22, 58]], bevel: 5, z: 1.7, mat: MAT.GLINT });
  } else if (varIdx === 5) {
    // Crossed crimson bio-straps + central seal
    sculptCurveTube(buf, { points: [[34, 42], [cx, cy], [158, 122]], rStart: 5.5, rEnd: 5.5, z: 1.7, mat: MAT.CRIMSON });
    sculptCurveTube(buf, { points: [[158, 42], [cx, cy], [34, 122]], rStart: 5.5, rEnd: 5.5, z: 1.8, mat: MAT.CRIMSON });
    sculptLobe(buf, { cx, cy, rx: 14, ry: 14, z: 2.0, mat: MAT.GOLD });
  }

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}

export function generatePixelStyleTailCanvas(classIdx, varIdx) {
  const buf = createSculptBuffer(160, 160);
  // Root attaches into creature's left rump at (126, 114), sweeping left-and-up
  const bx = 126;
  const by = 114;

  sculptLobe(buf, { cx: bx, cy: by, rx: 15, ry: 13, z: 0, mat: MAT.PRIMARY });

  if (classIdx === 0) {
    // Ichor sweeping leviathan tail-stem + twin fluke blades
    sculptCurveTube(buf, {
      points: [[bx, by], [88, 96], [54, 62]],
      rStart: 15, rMid: 11, rEnd: 7, z: 0.3, mat: MAT.PRIMARY,
    });
    sculptPolyPlate(buf, { verts: [[58, 66], [14, 24], [38, 72]], bevel: 4.5, z: 0.8, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[58, 66], [16, 108], [52, 86]], bevel: 4.5, z: 0.7, mat: MAT.BELLY });
  } else if (classIdx === 1) {
    // Pyre lush S-curved kitsune / flame plume
    sculptCurveTube(buf, {
      points: [[bx, by], [78, 124], [66, 56], [22, 26]],
      rStart: 16, rMid: 24, rEnd: 5, z: 0.4, mat: MAT.PRIMARY,
    });
    sculptCurveTube(buf, {
      points: [[92, 108], [62, 74], [28, 36]],
      rStart: 8, rMid: 13, rEnd: 3, z: 0.9, mat: MAT.ACCENT,
    });
  } else if (classIdx === 2) {
    // Spore curled botanical vine + glowing seed-lantern
    sculptCurveTube(buf, {
      points: [[bx, by], [72, 122], [32, 82], [58, 42]],
      rStart: 13, rMid: 9, rEnd: 5, z: 0.4, mat: MAT.PRIMARY,
    });
    sculptLobe(buf, { cx: 58, cy: 42, rx: 22, ry: 20, z: 0.9, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: 52, cy: 36, rx: 8, ry: 7, z: 1.3, mat: MAT.GLINT });
  } else if (classIdx === 3) {
    // Nerve triple feather-fan tail
    for (let k = -1; k <= 1; k++) {
      sculptCurveTube(buf, {
        points: [[bx, by], [78, 86 + k * 14], [22 + Math.abs(k) * 10, 34 + (k + 1) * 28]],
        rStart: 10, rMid: 13, rEnd: 4, z: 0.5 + (1 - Math.abs(k)) * 0.4, mat: k === 0 ? MAT.ACCENT : MAT.BELLY,
      });
    }
  } else if (classIdx === 4) {
    // Marrow armored tail + heavy osteoderm mace club
    sculptCurveTube(buf, {
      points: [[bx, by], [86, 94], [48, 58]],
      rStart: 16, rMid: 12, rEnd: 9, z: 0.3, mat: MAT.PRIMARY,
    });
    sculptLobe(buf, { cx: 44, cy: 54, rx: 25, ry: 21, rotDeg: 32, power: 2.4, z: 0.9, mat: MAT.ACCENT });
    sculptPolyPlate(buf, { verts: [[26, 44], [12, 24], [40, 32]], bevel: 3.5, z: 1.2, mat: MAT.BELLY });
  } else {
    // Choir curved chain-rod + weeping reliquary eye-censer
    sculptCurveTube(buf, {
      points: [[bx, by], [92, 54], [46, 48]],
      rStart: 11, rMid: 7, rEnd: 5, z: 0.3, mat: MAT.DARK,
    });
    sculptLobe(buf, { cx: 44, cy: 66, rx: 22, ry: 26, z: 0.9, mat: MAT.GOLD });
    sculptLobe(buf, { cx: 44, cy: 66, rx: 12, ry: 14, z: 1.2, mat: MAT.SCLERA });
    sculptLobe(buf, { cx: 44, cy: 66, rx: 6, ry: 8, z: 1.5, mat: MAT.CRIMSON });
  }

  // 6 structural tail modifiers (v01..v06)
  if (varIdx === 1) {
    // Twin dorsal spine-fins along mid-stem
    sculptPolyPlate(buf, { verts: [[98, 98], [108, 66], [82, 88]], bevel: 3.5, z: 1.4, mat: MAT.BELLY });
    sculptPolyPlate(buf, { verts: [[76, 84], [86, 52], [60, 74]], bevel: 3.5, z: 1.4, mat: MAT.BELLY });
  } else if (varIdx === 2) {
    // Sharp stinger barb at outer tip
    sculptPolyPlate(buf, { verts: [[38, 44], [10, 14], [24, 52]], bevel: 3.5, z: 1.5, mat: MAT.GLINT });
  } else if (varIdx === 3) {
    // Secondary ventral counterweight bulb
    sculptLobe(buf, { cx: 34, cy: 102, rx: 17, ry: 14, z: 1.4, mat: MAT.ACCENT });
  } else if (varIdx === 4) {
    // Crescent halo-blade framing tail tip
    sculptCurveTube(buf, {
      points: [[20, 82], [18, 34], [68, 22]],
      rStart: 4.5, rMid: 7.5, rEnd: 4.5, z: 1.5, mat: MAT.BELLY,
    });
  } else if (varIdx === 5) {
    // Twin crimson bio-nodes anchored by tendril stems
    sculptCurveTube(buf, { points: [[86, 86], [78, 56], [68, 34]], rStart: 4.0, rEnd: 2.5, z: 1.3, mat: MAT.PRIMARY });
    sculptCurveTube(buf, { points: [[72, 92], [50, 88], [30, 78]], rStart: 4.0, rEnd: 2.5, z: 1.3, mat: MAT.PRIMARY });
    sculptLobe(buf, { cx: 68, cy: 32, rx: 12, ry: 12, z: 1.6, mat: MAT.CRIMSON });
    sculptLobe(buf, { cx: 28, cy: 76, rx: 12, ry: 12, z: 1.6, mat: MAT.CRIMSON });
    sculptLobe(buf, { cx: 65, cy: 29, rx: 3.8, ry: 3.8, z: 1.9, mat: MAT.GLINT });
  }

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}
