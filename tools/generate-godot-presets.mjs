import fs from 'node:fs';
import path from 'node:path';

const SLOTS = [
  { key: 0, name: 'eyes', prop: 'EyesLocus' },
  { key: 1, name: 'ears', prop: 'EarsLocus' },
  { key: 2, name: 'mouth', prop: 'MouthLocus' },
  { key: 3, name: 'horn', prop: 'HornLocus' },
  { key: 4, name: 'back', prop: 'BackLocus' },
  { key: 5, name: 'tail', prop: 'TailLocus' },
];

function buildPureTres(pureIndex) {
  const zeroBased = pureIndex - 1;
  const classIdx = Math.floor(zeroBased / 6); // 0..8
  const classNum = classIdx + 1; // 1..9
  const setIndex = (zeroBased % 6) + 1; // 1..6
  const classId = `Class_${String(classNum).padStart(2, '0')}`;
  const bodyNum = ((classIdx * 4 + (setIndex - 1)) % 23) + 1;
  const bodyId = `body_${String(bodyNum).padStart(2, '0')}`;
  const genomeId = `pure_${String(pureIndex).padStart(2, '0')}`;

  // Rare classes (Class_07/08/09) reuse part graphics from mapped basic class (Class_01/02/03).
  const partClassNum = (() => {
    if (classNum === 7) return 1;
    if (classNum === 8) return 2;
    if (classNum === 9) return 3;
    return classNum;
  })();

  const partIds = SLOTS.map((s) => ({
    ...s,
    id: `${s.name}_c${String(partClassNum).padStart(2, '0')}_v${String(setIndex).padStart(2, '0')}`,
  }));

  const extParts = partIds
    .map(
      (p, idx) =>
        `[ext_resource type="Resource" path="res://Data/parts/${p.name}/${p.id}.tres" id="${4 + idx}_part_${p.name}"]`,
    )
    .join('\n');

  const lociEntries = [
    { id: 'Locus_Class', val: classId },
    { id: 'Locus_Body', val: bodyId },
    ...partIds.map((p) => ({ id: `Locus_${p.prop}`, val: p.id })),
  ];

  const subResources = lociEntries
    .map(
      (l) => `[sub_resource type="Resource" id="${l.id}"]
script = ExtResource("2_locus")
Dominant = "${l.val}"
Recessive1 = "${l.val}"
Recessive2 = "${l.val}"`,
    )
    .join('\n\n');

  const partDict = partIds
    .map((p, idx) => `${p.key}: ExtResource("${4 + idx}_part_${p.name}")`)
    .join(',\n');

  return `[gd_resource type="Resource" script_class="CreatureGenomeResource" load_steps=18 format=3]

[ext_resource type="Script" path="res://Scripts/Resources/CreatureGenomeResource.cs" id="1_script"]
[ext_resource type="Script" path="res://Scripts/Resources/GeneLocusResource.cs" id="2_locus"]
[ext_resource type="Resource" path="res://Data/bodies/${bodyId}.tres" id="3_body"]
${extParts}

${subResources}

[resource]
script = ExtResource("1_script")
GenomeId = "${genomeId}"
ColorHarmonyMode = 0
CreatureClassLocus = SubResource("Locus_Class")
BodyLocus = SubResource("Locus_Body")
EyesLocus = SubResource("Locus_EyesLocus")
EarsLocus = SubResource("Locus_EarsLocus")
MouthLocus = SubResource("Locus_MouthLocus")
HornLocus = SubResource("Locus_HornLocus")
BackLocus = SubResource("Locus_BackLocus")
TailLocus = SubResource("Locus_TailLocus")
Body = ExtResource("3_body")
DominantParts = {
${partDict}
}
Recessive1Parts = {
${partDict}
}
Recessive2Parts = {
${partDict}
}
`;
}

function generatePresets() {
  const outDir = path.resolve('godot/Data/presets');
  fs.mkdirSync(outDir, { recursive: true });
  const coveredBodies = new Set();

  for (let i = 1; i <= 54; i++) {
    const classIdx = Math.floor((i - 1) / 6);
    const setIndex = ((i - 1) % 6) + 1;
    const bodyNum = ((classIdx * 4 + (setIndex - 1)) % 23) + 1;
    coveredBodies.add(bodyNum);

    const filePath = path.join(outDir, `pure_${String(i).padStart(2, '0')}.tres`);
    fs.writeFileSync(filePath, buildPureTres(i), 'utf8');
  }

  console.log(`generate:godot-presets ok (54 pure archetypes covering ${coveredBodies.size}/23 bodies)`);
}

generatePresets();
