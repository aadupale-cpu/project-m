import {
  MAT,
  allocPart,
  createSculptBuffer,
  etchCrease,
  finalizePixelStyleCanvas,
  sculptCurveTube,
  sculptLobe,
  sculptPolyPlate,
} from './sculptEngine.mjs';

export const PIXEL_STYLE_BODY_SPECS = [
  // Band 0 (01..06): Balanced Bean-Loaf Vessels
  { id: 'body_01', band: 'bean', rx: 80, ry: 52, power: 2.15, taperX: 0.04, archY: 0.02, tilt: 0, leg: 'paw', coat: 'porcelain_smooth' },
  { id: 'body_02', band: 'bean', rx: 86, ry: 50, power: 2.25, taperX: 0.06, archY: 0.00, tilt: 0, leg: 'wide_pad', coat: 'banded_girdle' },
  { id: 'body_03', band: 'bean', rx: 76, ry: 56, power: 2.05, taperX: 0.14, archY: -0.03, tilt: -2, leg: 'paw', coat: 'plush_collar' },
  { id: 'body_04', band: 'bean', rx: 84, ry: 52, power: 2.10, taperX: 0.05, archY: 0.04, tilt: 2, leg: 'raptor_claw', coat: 'dorsal_nodules' },
  { id: 'body_05', band: 'bean', rx: 74, ry: 56, power: 2.20, taperX: 0.08, archY: 0.02, tilt: 0, leg: 'cloven_hoof', coat: 'fleece_curls' },
  { id: 'body_06', band: 'bean', rx: 88, ry: 55, power: 2.15, taperX: -0.05, archY: -0.02, tilt: -2, leg: 'brine_web', coat: 'gill_pleats' },

  // Band 1 (07..12): Elongated Stalker / Courser Vessels
  { id: 'body_07', band: 'elongated', rx: 98, ry: 44, power: 2.20, taperX: 0.06, archY: 0.03, tilt: 0, leg: 'paw', coat: 'sleek_hound' },
  { id: 'body_08', band: 'elongated', rx: 102, ry: 41, power: 2.35, taperX: 0.03, archY: 0.00, tilt: 2, leg: 'wide_pad', coat: 'rib_carapace' },
  { id: 'body_09', band: 'elongated', rx: 95, ry: 47, power: 2.05, taperX: 0.08, archY: 0.12, tilt: -3, leg: 'raptor_claw', coat: 'spined_ridge' },
  { id: 'body_10', band: 'elongated', rx: 99, ry: 44, power: 2.15, taperX: -0.08, archY: 0.02, tilt: 0, leg: 'brine_web', coat: 'pelagic_flange' },
  { id: 'body_11', band: 'elongated', rx: 92, ry: 45, power: 2.10, taperX: 0.15, archY: 0.04, tilt: 2, leg: 'cloven_hoof', coat: 'saddled_mantle' },
  { id: 'body_12', band: 'elongated', rx: 103, ry: 47, power: 2.30, taperX: 0.00, archY: -0.03, tilt: 0, leg: 'pillar', coat: 'segmented_larva' },

  // Band 2 (13..18): Plump / Reliquary / Cushion Vessels
  { id: 'body_13', band: 'plump', rx: 69, ry: 63, power: 2.10, taperX: 0.04, archY: 0.00, tilt: 0, leg: 'paw', coat: 'cherub_vessel' },
  { id: 'body_14', band: 'plump', rx: 73, ry: 64, power: 2.00, taperX: 0.10, archY: -0.02, tilt: -2, leg: 'wide_pad', coat: 'puffed_jowl' },
  { id: 'body_15', band: 'plump', rx: 66, ry: 67, power: 1.95, taperX: 0.12, archY: 0.03, tilt: 2, leg: 'raptor_claw', coat: 'shaggy_mane' },
  { id: 'body_16', band: 'plump', rx: 76, ry: 60, power: 2.45, taperX: 0.02, archY: 0.05, tilt: 0, leg: 'pillar', coat: 'ossified_dome' },
  { id: 'body_17', band: 'plump', rx: 70, ry: 61, power: 2.15, taperX: -0.04, archY: -0.03, tilt: -2, leg: 'brine_web', coat: 'scallop_sac' },
  { id: 'body_18', band: 'plump', rx: 79, ry: 63, power: 2.20, taperX: 0.06, archY: 0.01, tilt: 0, leg: 'cloven_hoof', coat: 'quilted_suture' },

  // Band 3 (19..23): Heavy Bastion / Armored Vessels
  { id: 'body_19', band: 'bastion', rx: 84, ry: 56, power: 2.75, taperX: 0.04, archY: 0.00, tilt: 0, leg: 'pillar', coat: 'hex_carapace' },
  { id: 'body_20', band: 'bastion', rx: 92, ry: 53, power: 2.65, taperX: 0.09, archY: 0.02, tilt: 2, leg: 'wide_pad', coat: 'pauldron_plate' },
  { id: 'body_21', band: 'bastion', rx: 81, ry: 60, power: 2.85, taperX: -0.06, archY: 0.03, tilt: -2, leg: 'pillar', coat: 'cathedral_rib' },
  { id: 'body_22', band: 'bastion', rx: 96, ry: 56, power: 2.50, taperX: 0.05, archY: 0.06, tilt: 0, leg: 'raptor_claw', coat: 'drake_scutes' },
  { id: 'body_23', band: 'bastion', rx: 88, ry: 60, power: 2.60, taperX: 0.11, archY: 0.02, tilt: 2, leg: 'cloven_hoof', coat: 'yak_bastion' },
];

function sculptSingleLeg(buf, lx, hipY, footY, style, isForeground) {
  const zBase = isForeground ? 2.2 : -2.2;
  const mainMat = isForeground ? MAT.PRIMARY : MAT.DARK;
  const pid = allocPart(buf);

  // Upper thigh/shoulder cushion
  sculptLobe(buf, {
    cx: lx - 2,
    cy: hipY + 4,
    rx: style === 'pillar' || style === 'wide_pad' ? 15 : 12.5,
    ry: 13,
    rotDeg: isForeground ? -8 : 6,
    power: style === 'pillar' ? 2.6 : 2.1,
    z: zBase,
    partId: pid,
    mat: mainMat,
  });

  // Lower shin / foot anatomy
  if (style === 'paw') {
    sculptLobe(buf, { cx: lx + 1, cy: footY - 4, rx: 11, ry: 10, power: 2.2, z: zBase + 0.05, partId: pid, mat: mainMat });
    if (isForeground) {
      sculptLobe(buf, { cx: lx + 6, cy: footY + 1, rx: 5, ry: 4, z: zBase + 0.15, partId: pid, mat: MAT.BELLY });
      etchCrease(buf, [[lx + 4, footY - 2], [lx + 4, footY + 4]], 1.3);
    }
  } else if (style === 'wide_pad') {
    sculptLobe(buf, { cx: lx + 2, cy: footY - 2, rx: 16, ry: 9.5, power: 2.3, z: zBase + 0.05, partId: pid, mat: mainMat });
    if (isForeground) {
      for (let t = -1; t <= 1; t++) {
        sculptLobe(buf, { cx: lx + 6 + t * 5, cy: footY + 2, rx: 3.5, ry: 3, z: zBase + 0.2, partId: allocPart(buf), mat: MAT.BELLY });
      }
    }
  } else if (style === 'pillar') {
    sculptLobe(buf, { cx: lx, cy: (hipY + footY) * 0.5 + 2, rx: 13.5, ry: 15, power: 2.9, z: zBase + 0.06, partId: pid, mat: mainMat });
    sculptLobe(buf, { cx: lx + 1, cy: footY + 2, rx: 15, ry: 5.5, power: 2.8, z: zBase + 0.22, partId: allocPart(buf), mat: MAT.DARK });
  } else if (style === 'raptor_claw') {
    sculptLobe(buf, { cx: lx, cy: footY - 5, rx: 11, ry: 10, rotDeg: 12, z: zBase + 0.05, partId: pid, mat: mainMat });
    const clawMat = isForeground ? MAT.BELLY : MAT.DARK;
    for (let k = 0; k < 2; k++) {
      const ox = lx + 5 + k * 7;
      sculptPolyPlate(buf, {
        verts: [[ox - 4, footY - 4], [ox + 8, footY + 5], [ox - 3, footY + 5]],
        bevel: 3,
        z: zBase + 0.3,
        mat: clawMat,
      });
    }
  } else if (style === 'cloven_hoof') {
    sculptLobe(buf, { cx: lx, cy: footY - 6, rx: 10, ry: 11, z: zBase + 0.05, partId: pid, mat: mainMat });
    sculptPolyPlate(buf, {
      verts: [[lx - 9, footY - 3], [lx + 11, footY - 3], [lx + 13, footY + 5], [lx + 2, footY + 5], [lx, footY], [lx - 2, footY + 5], [lx - 10, footY + 5]],
      bevel: 3.5,
      z: zBase + 0.3,
      mat: MAT.DARK,
    });
  } else if (style === 'brine_web') {
    sculptPolyPlate(buf, {
      verts: [[lx - 5, hipY + 4], [lx + 6, hipY + 4], [lx + 18, footY + 4], [lx + 4, footY + 1], [lx - 3, footY + 5], [lx - 14, footY + 3]],
      bevel: 4,
      z: zBase + 0.1,
      partId: pid,
      mat: isForeground ? MAT.ACCENT : MAT.DARK,
    });
  }
}

function sculptCoatDetails(buf, spec, cx, cy) {
  const { rx, ry, coat } = spec;

  if (coat === 'banded_girdle') {
    sculptCurveTube(buf, {
      points: [[cx - 12, cy - ry + 4], [cx - 4, cy], [cx - 10, cy + ry - 5]],
      rStart: 7, rMid: 9, rEnd: 6, z: 1.1, mat: MAT.ACCENT,
    });
    sculptCurveTube(buf, {
      points: [[cx + 18, cy - ry + 6], [cx + 24, cy], [cx + 16, cy + ry - 6]],
      rStart: 6, rMid: 8, rEnd: 5, z: 1.1, mat: MAT.ACCENT,
    });
  } else if (coat === 'plush_collar') {
    for (let k = -2; k <= 2; k++) {
      sculptLobe(buf, {
        cx: cx + rx * 0.44 - Math.abs(k) * 4,
        cy: cy + k * 11,
        rx: 15, ry: 10, rotDeg: k * 12, z: 1.35, mat: k % 2 === 0 ? MAT.BELLY : MAT.ACCENT,
      });
    }
  } else if (coat === 'dorsal_nodules') {
    for (let k = -2; k <= 1; k++) {
      sculptLobe(buf, {
        cx: cx + k * 20, cy: cy - ry * 0.62 + Math.abs(k) * 4,
        rx: 9, ry: 6.5, rotDeg: -8, z: 1.25, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'fleece_curls') {
    for (let k = -2; k <= 2; k++) {
      sculptLobe(buf, {
        cx: cx + k * 21, cy: cy - ry * 0.82 + Math.abs(k) * 5,
        rx: 14, ry: 11, z: 1.2, mat: MAT.BELLY,
      });
    }
  } else if (coat === 'gill_pleats') {
    for (let k = 0; k < 3; k++) {
      const gx = cx + 10 + k * 14;
      sculptCurveTube(buf, {
        points: [[gx, cy - 18], [gx + 6, cy + 2], [gx - 2, cy + 20]],
        rStart: 3.2, rMid: 4.5, rEnd: 2.8, z: 1.25, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'sleek_hound') {
    sculptLobe(buf, { cx: cx + rx * 0.48, cy: cy + 8, rx: 26, ry: 16, rotDeg: -10, z: 0.9, mat: MAT.BELLY });
    etchCrease(buf, [[cx - 32, cy - 8], [cx + 4, cy - 14], [cx + 36, cy - 6]], 1.4);
  } else if (coat === 'rib_carapace') {
    for (let k = -2; k <= 2; k++) {
      const kx = cx + k * 22;
      sculptCurveTube(buf, {
        points: [[kx - 4, cy - ry + 5], [kx + 5, cy - 2], [kx - 2, cy + 20]],
        rStart: 4.5, rMid: 5.5, rEnd: 3.0, z: 1.2, mat: MAT.BELLY,
      });
    }
  } else if (coat === 'spined_ridge') {
    for (let k = -2; k <= 2; k++) {
      const sx = cx - 6 + k * 21;
      const sy = cy - ry * 0.88 + Math.abs(k) * 4;
      sculptPolyPlate(buf, {
        verts: [[sx - 9, sy + 12], [sx + 3, sy - 12], [sx + 11, sy + 12]],
        bevel: 4, z: 1.3, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'pelagic_flange') {
    sculptPolyPlate(buf, {
      verts: [[cx - 46, cy - ry + 6], [cx - 8, cy - ry - 16], [cx + 34, cy - ry - 8], [cx + 44, cy - ry + 10]],
      bevel: 5, z: 1.15, mat: MAT.ACCENT,
    });
  } else if (coat === 'saddled_mantle') {
    sculptLobe(buf, { cx: cx - 8, cy: cy - 16, rx: rx * 0.48, ry: ry * 0.52, power: 2.3, z: 1.2, mat: MAT.ACCENT });
  } else if (coat === 'segmented_larva') {
    for (let k = -2; k <= 2; k++) {
      sculptLobe(buf, { cx: cx + k * 24, cy: cy, rx: 24, ry: ry * 0.96, z: 0.4 + k * 0.08, mat: MAT.PRIMARY });
    }
  } else if (coat === 'cherub_vessel') {
    sculptLobe(buf, { cx: cx + rx * 0.52, cy: cy + 12, rx: 14, ry: 10, z: 1.3, mat: MAT.BLUSH });
  } else if (coat === 'puffed_jowl') {
    sculptLobe(buf, { cx: cx + rx * 0.54, cy: cy + 14, rx: 22, ry: 16, rotDeg: 10, z: 1.4, mat: MAT.BELLY });
  } else if (coat === 'shaggy_mane') {
    for (let k = -2; k <= 2; k++) {
      const my = cy - 26 + k * 14;
      sculptPolyPlate(buf, {
        verts: [[cx + 12, my - 9], [cx + rx * 0.85, my], [cx + 18, my + 11]],
        bevel: 4, z: 1.35, mat: k % 2 === 0 ? MAT.ACCENT : MAT.BELLY,
      });
    }
  } else if (coat === 'ossified_dome') {
    for (let k = -1; k <= 1; k++) {
      sculptPolyPlate(buf, {
        verts: [
          [cx + k * 28 - 13, cy - 8],
          [cx + k * 28 - 6, cy - 26],
          [cx + k * 28 + 10, cy - 26],
          [cx + k * 28 + 15, cy - 8],
          [cx + k * 28 + 4, cy + 4],
        ],
        bevel: 4.5, z: 1.3, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'scallop_sac') {
    for (let k = -2; k <= 2; k++) {
      sculptLobe(buf, { cx: cx + k * 18, cy: cy + ry * 0.68, rx: 13, ry: 9, z: 1.25, mat: MAT.ACCENT });
    }
  } else if (coat === 'quilted_suture') {
    etchCrease(buf, [[cx - 38, cy - 18], [cx + 2, cy + 6], [cx + 42, cy - 14]], 1.8);
    for (let k = -2; k <= 2; k++) {
      etchCrease(buf, [[cx + k * 16 - 3, cy - 14], [cx + k * 16 + 3, cy + 4]], 1.5);
    }
    sculptLobe(buf, { cx: cx - 18, cy: cy - 22, rx: 14, ry: 9, z: 1.15, mat: MAT.ACCENT });
  } else if (coat === 'hex_carapace') {
    for (let k = -1; k <= 1; k++) {
      const hx = cx - 4 + k * 28;
      sculptPolyPlate(buf, {
        verts: [[hx - 12, cy - 14], [hx, cy - 28], [hx + 13, cy - 14], [hx + 10, cy + 4], [hx - 10, cy + 4]],
        bevel: 5, z: 1.35, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'pauldron_plate') {
    sculptLobe(buf, { cx: cx + rx * 0.34, cy: cy - 10, rx: 24, ry: 20, rotDeg: -15, power: 2.5, z: 1.45, mat: MAT.ACCENT });
    sculptLobe(buf, { cx: cx - rx * 0.38, cy: cy - 8, rx: 22, ry: 18, rotDeg: 15, power: 2.5, z: 1.35, mat: MAT.BELLY });
  } else if (coat === 'cathedral_rib') {
    for (let k = -1; k <= 1; k++) {
      const rxp = cx + k * 24;
      sculptPolyPlate(buf, {
        verts: [[rxp - 7, cy - ry + 2], [rxp + 7, cy - ry + 2], [rxp + 5, cy + 16], [rxp, cy + 24], [rxp - 5, cy + 16]],
        bevel: 4, z: 1.35, mat: k === 0 ? MAT.GOLD : MAT.ACCENT,
      });
    }
  } else if (coat === 'drake_scutes') {
    for (let k = -2; k <= 2; k++) {
      const sx = cx + k * 22;
      sculptPolyPlate(buf, {
        verts: [[sx - 12, cy - ry + 12], [sx - 2, cy - ry - 10], [sx + 12, cy - ry + 10]],
        bevel: 3.5, z: 1.3, mat: MAT.ACCENT,
      });
    }
  } else if (coat === 'yak_bastion') {
    sculptLobe(buf, { cx: cx + 10, cy: cy - 14, rx: rx * 0.68, ry: ry * 0.56, power: 2.3, z: 1.25, mat: MAT.ACCENT });
    for (let k = -2; k <= 2; k++) {
      const fx = cx + k * 22;
      sculptPolyPlate(buf, {
        verts: [[fx - 10, cy + 12], [fx + 10, cy + 12], [fx + 2, cy + 34]],
        bevel: 3.5, z: 1.4, mat: MAT.BELLY,
      });
    }
  } else {
    // porcelain_smooth subtle specular brow/shoulder pad
    sculptLobe(buf, { cx: cx + 18, cy: cy - 18, rx: 18, ry: 9, rotDeg: -12, z: 0.85, mat: MAT.BELLY });
  }
}

export function generatePixelStyleBodyCanvas(bodyIndex) {
  const spec = PIXEL_STYLE_BODY_SPECS[bodyIndex];
  const buf = createSculptBuffer(256, 192);
  const cx = 128;
  const cy = 96;
  const hipY = Math.round(cy + spec.ry * 0.52);
  const footY = Math.min(172, Math.round(cy + spec.ry * 0.86 + 12));

  // 1. Far-side rear & front legs (occluded behind torso, z < 0, slightly offset forward in 3/4 view so all 4 legs read clearly!)
  sculptSingleLeg(buf, Math.round(cx - spec.rx * 0.44), hipY + 1, footY - 1, spec.leg, false);
  sculptSingleLeg(buf, Math.round(cx + spec.rx * 0.36), hipY + 1, footY - 1, spec.leg, false);

  // 2. Main sculpted quadruped bean-loaf torso (z = 0)
  const torsoId = allocPart(buf);
  sculptLobe(buf, {
    cx,
    cy,
    rx: spec.rx,
    ry: spec.ry,
    rotDeg: spec.tilt * 2.2,
    power: spec.power,
    taperX: spec.taperX,
    archY: spec.archY,
    z: 0,
    partId: torsoId,
    mat: MAT.PRIMARY,
  });

  // 3. Soft countershaded underbelly merged onto torso (same partId -> smooth shading without hard ink cut)
  sculptLobe(buf, {
    cx: cx + 6,
    cy: cy + spec.ry * 0.44,
    rx: spec.rx * 0.72,
    ry: spec.ry * 0.44,
    rotDeg: spec.tilt * 1.5,
    power: 2.2,
    z: 0.35,
    partId: torsoId,
    mat: MAT.BELLY,
  });

  // 4. Distinct silhouette / coat structures
  sculptCoatDetails(buf, spec, cx, cy);

  // 5. Near-side hind & fore legs (in front of torso, z > 2 -> clean hip socket separation & contact AO!)
  sculptSingleLeg(buf, Math.round(cx - spec.rx * 0.68), hipY, footY, spec.leg, true);
  sculptSingleLeg(buf, Math.round(cx + spec.rx * 0.62), hipY, footY, spec.leg, true);

  return finalizePixelStyleCanvas(buf, { outlineThickness: 2, internalContours: true });
}
