import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { encodePng } from './process-assets.mjs';
import { PIXEL_STYLE_BODY_SPECS, generatePixelStyleBodyCanvas } from './pixel-style/sculptBodies.mjs';
import {
  generatePixelStyleBackCanvas,
  generatePixelStyleHornCanvas,
  generatePixelStyleTailCanvas,
} from './pixel-style/sculptBodyParts.mjs';
import {
  generatePixelStyleEarsCanvas,
  generatePixelStyleEyesCanvas,
  generatePixelStyleMouthCanvas,
} from './pixel-style/sculptFaceParts.mjs';

const CASTE_META = [
  { classId: 'Class_01', caste: 'Ichor', element: 'tide', vessel: 'Brine-Tot' },
  { classId: 'Class_02', caste: 'Pyre', element: 'ember', vessel: 'Fever-Pup' },
  { classId: 'Class_03', caste: 'Spore', element: 'bloom', vessel: 'Moss-Kin' },
  { classId: 'Class_04', caste: 'Nerve', element: 'gale', vessel: 'Twitch-Pip' },
  { classId: 'Class_05', caste: 'Marrow', element: 'stone', vessel: 'Marrow-Cub' },
  { classId: 'Class_06', caste: 'Choir', element: 'umbra', vessel: 'Hymn-Doll' },
];

const SLOTS = [
  { name: 'eyes', enumVal: 0, w: 176, h: 96, gen: generatePixelStyleEyesCanvas, sepX: 0.08, prioOff: 0, dmg: 16, shd: 6, cost: 1 },
  { name: 'ears', enumVal: 1, w: 192, h: 128, gen: generatePixelStyleEarsCanvas, sepX: 0.12, prioOff: 0, dmg: 14, shd: 10, cost: 1 },
  { name: 'mouth', enumVal: 2, w: 112, h: 72, gen: generatePixelStyleMouthCanvas, sepX: 0.0, prioOff: 0, dmg: 28, shd: 0, cost: 1 },
  { name: 'horn', enumVal: 3, w: 160, h: 144, gen: generatePixelStyleHornCanvas, sepX: 0.0, prioOff: 0, dmg: 32, shd: 4, cost: 2 },
  { name: 'back', enumVal: 4, w: 192, h: 152, gen: generatePixelStyleBackCanvas, sepX: 0.0, prioOff: 0, dmg: 10, shd: 24, cost: 1 },
  { name: 'tail', enumVal: 5, w: 160, h: 160, gen: generatePixelStyleTailCanvas, sepX: 0.0, prioOff: 0, dmg: 20, shd: 8, cost: 0 },
];

const TRIGGERS = ['on_play', 'on_hit', 'on_defend', 'on_combo', 'on_crit', 'round_start'];

function sha256(buf) {
  return crypto.createHash('sha256').update(buf).digest('hex');
}

function silhouetteHash(rgba) {
  const mask = Buffer.alloc(rgba.length / 4);
  for (let i = 0; i < mask.length; i++) mask[i] = rgba[i * 4 + 3] > 20 ? 1 : 0;
  return sha256(mask);
}

function fmt(n) {
  return Number(n.toFixed(4));
}

function buildBodyTres(bodyIdx, bodyId) {
  const band = Math.floor(bodyIdx / 6);
  const step = bodyIdx % 6;
  const w = band === 0 ? 0.96 + step * 0.04 : band === 1 ? 1.18 + step * 0.04 : band === 2 ? 0.90 + step * 0.03 : 1.12 + step * 0.05;
  const h = band === 0 ? 0.88 + step * 0.025 : band === 1 ? 0.76 + step * 0.02 : band === 2 ? 1.04 + step * 0.04 : 0.94 + step * 0.035;
  const arch = (step - 2.5) * 0.02;
  const ps = 0.94 + (step % 3) * 0.06;

  const sockets = [
    { key: 0, p: [0.19 * w, (0.09 + arch * 0.5) * h, 0.17], r: [0, 0, 0], s: [ps, ps, 1], pr: 3 },
    { key: 1, p: [-0.02 * w, (0.29 + arch) * h, 0.04], r: [0, 0, 0], s: [ps, ps, 1], pr: 1 },
    { key: 2, p: [0.23 * w, (-0.05 + arch * 0.3) * h, 0.19], r: [0, 0, 0], s: [ps, ps, 1], pr: 4 },
    { key: 3, p: [0.08 * w, (0.35 + arch) * h, 0.07], r: [0, 0, -4 + step], s: [ps, ps, 1], pr: 2 },
    { key: 4, p: [-0.11 * w, (0.17 + arch) * h, -0.16], r: [0, 0, -6 + step], s: [ps, ps, 1], pr: -2 },
    { key: 5, p: [-0.37 * w, (0.03 + arch * 0.5) * h, -0.12], r: [0, 0, 8 - step * 2], s: [ps, ps, 1], pr: -1 },
  ];

  const subRes = sockets
    .map(
      (s) => `[sub_resource type="Resource" id="Socket_${s.key}"]
script = ExtResource("3_sock")
Position = Vector3(${fmt(s.p[0])}, ${fmt(s.p[1])}, ${fmt(s.p[2])})
RotationDegrees = Vector3(${fmt(s.r[0])}, ${fmt(s.r[1])}, ${fmt(s.r[2])})
Scale = Vector3(${fmt(s.s[0])}, ${fmt(s.s[1])}, ${fmt(s.s[2])})
BaseRenderPriority = ${s.pr}`,
    )
    .join('\n\n');

  const dictEntries = sockets.map((s) => `${s.key}: SubResource("Socket_${s.key}")`).join(',\n');

  return `[gd_resource type="Resource" script_class="BodyData" load_steps=10 format=3]

[ext_resource type="Script" path="res://Scripts/Resources/BodyData.cs" id="1_script"]
[ext_resource type="Texture2D" path="res://Assets/pixel_style/bodies/${bodyId}.png" id="2_tex"]
[ext_resource type="Script" path="res://Scripts/Resources/SocketTransformData.cs" id="3_sock"]

${subRes}

[resource]
script = ExtResource("1_script")
BodyId = "${bodyId}"
BodyTexture = ExtResource("2_tex")
BodyScale = Vector3(${fmt(w)}, ${fmt(h)}, 1)
SocketTransforms = {
${dictEntries}
}
`;
}

function buildPartTres(slotInfo, classIdx, varIdx, partId) {
  const classId = `Class_0${classIdx + 1}`;
  const setIndex = varIdx + 1;
  const dmg = Math.max(0, slotInfo.dmg + (classIdx - 2) * 2 + varIdx * 3);
  const shd = Math.max(0, slotInfo.shd + ((classIdx + varIdx) % 3) * 4);
  const cost = slotInfo.name === 'tail' && varIdx % 2 === 0 ? 0 : Math.min(2, slotInfo.cost + (varIdx === 5 ? 1 : 0));
  const trig = TRIGGERS[(classIdx + varIdx) % TRIGGERS.length];
  const pivotY = fmt((varIdx - 2.5) * 0.004);
  const pivotZ = fmt(0.001 * ((classIdx + varIdx) % 3));

  return `[gd_resource type="Resource" script_class="PartData" load_steps=3 format=3]

[ext_resource type="Script" path="res://Scripts/Resources/PartData.cs" id="1_script"]
[ext_resource type="Texture2D" path="res://Assets/pixel_style/parts/${slotInfo.name}/${partId}.png" id="2_tex"]

[resource]
script = ExtResource("1_script")
PartId = "${partId}"
Slot = ${slotInfo.enumVal}
OriginClass = "${classId}"
SetIndex = ${setIndex}
PartTexture = ExtResource("2_tex")
PivotOffset = Vector3(0, ${pivotY}, ${pivotZ})
RenderPriorityOffset = ${slotInfo.prioOff}
InheritClassPalette = true
PairedSeparationX = ${fmt(slotInfo.sepX)}
CardDamage = ${dmg}
CardShield = ${shd}
EnergyCost = ${cost}
EffectTrigger = "${trig}"
ClassInteractionTag = "${classId}"
`;
}

function generateAllPixelStyle() {
  const bodyAssetDir = path.resolve('godot/Assets/pixel_style/bodies');
  const bodyDataDir = path.resolve('godot/Data/pixel_style/bodies');
  fs.mkdirSync(bodyAssetDir, { recursive: true });
  fs.mkdirSync(bodyDataDir, { recursive: true });

  const manifest = {
    style: 'high-res-pixel-style',
    texelScaleMultiplier: 4,
    worldTexelSize: 0.0045,
    filtering: 'nearest',
    castes: CASTE_META,
    bodies: [],
    parts: [],
  };

  const bodySha = new Set();
  const bodySil = new Set();
  for (let i = 0; i < 23; i++) {
    const spec = PIXEL_STYLE_BODY_SPECS[i];
    const bodyId = spec.id;
    const canvas = generatePixelStyleBodyCanvas(i);
    const png = encodePng(canvas.w, canvas.h, canvas.rgba);
    const h = sha256(png);
    const sh = silhouetteHash(canvas.rgba);
    if (bodySha.has(h)) throw new Error(`Duplicate pixel-style body SHA256: ${bodyId}`);
    if (bodySil.has(sh)) throw new Error(`Duplicate pixel-style body silhouette: ${bodyId}`);
    bodySha.add(h);
    bodySil.add(sh);

    fs.writeFileSync(path.join(bodyAssetDir, `${bodyId}.png`), png);
    fs.writeFileSync(path.join(bodyDataDir, `${bodyId}.tres`), buildBodyTres(i, bodyId), 'utf8');
    manifest.bodies.push({
      id: bodyId,
      silhouetteBand: spec.band,
      coatArchetype: spec.coat,
      legArchetype: spec.leg,
      size: [canvas.w, canvas.h],
      sha256: h.slice(0, 16),
      silhouetteSha256: sh.slice(0, 16),
    });
  }

  let totalParts = 0;
  for (const slot of SLOTS) {
    const assetDir = path.resolve(`godot/Assets/pixel_style/parts/${slot.name}`);
    const dataDir = path.resolve(`godot/Data/pixel_style/parts/${slot.name}`);
    fs.mkdirSync(assetDir, { recursive: true });
    fs.mkdirSync(dataDir, { recursive: true });

    const shaSet = new Set();
    const silSet = new Set();
    for (let cIdx = 0; cIdx < 6; cIdx++) {
      for (let vIdx = 0; vIdx < 6; vIdx++) {
        const partId = `${slot.name}_c0${cIdx + 1}_v0${vIdx + 1}`;
        const canvas = slot.gen(cIdx, vIdx);
        const png = encodePng(canvas.w, canvas.h, canvas.rgba);
        const h = sha256(png);
        const sh = silhouetteHash(canvas.rgba);
        if (shaSet.has(h)) throw new Error(`Duplicate pixel-style part SHA256: ${partId}`);
        if (silSet.has(sh)) throw new Error(`Duplicate pixel-style part silhouette: ${partId}`);
        shaSet.add(h);
        silSet.add(sh);

        fs.writeFileSync(path.join(assetDir, `${partId}.png`), png);
        fs.writeFileSync(path.join(dataDir, `${partId}.tres`), buildPartTres(slot, cIdx, vIdx, partId), 'utf8');
        manifest.parts.push({
          id: partId,
          slot: slot.name,
          originClass: CASTE_META[cIdx].classId,
          caste: CASTE_META[cIdx].caste,
          variety: vIdx + 1,
          size: [canvas.w, canvas.h],
          sha256: h.slice(0, 16),
          silhouetteSha256: sh.slice(0, 16),
        });
        totalParts++;
      }
    }
  }

  fs.writeFileSync(
    path.resolve('godot/Data/pixel_style/mapping_manifest.json'),
    JSON.stringify(manifest, null, 2) + '\n',
    'utf8',
  );

  console.log(
    `[OK] Generated 23 unique pixel-style bodies (256x192) & ${totalParts} unique pixel-style parts (4x uniform grid, 100% SHA256 + silhouette unique).`,
  );
}

generateAllPixelStyle();
