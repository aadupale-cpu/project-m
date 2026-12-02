import { runAutoBattle, type AiTier } from '../src/core/battle/ai';
import type { ContentRegistry } from '../src/core/contentLoader';
import { ALL_SLOTS } from '../src/core/genome';
import { createRng, type RngStream } from '../src/core/rng';
import type { ClassId, CreatureInstance, FrameDef, PartDef, Slot } from '../src/core/types';
import { loadStarterRegistry } from '../src/data/combat/bundle';

interface Tally {
  wins: number;
  total: number;
}

function parseArg(prefix: string, fallback: string): string {
  const hit = process.argv.find((a) => a.startsWith(prefix));
  return hit ? hit.slice(prefix.length) : fallback;
}

function buildRandomTeam(
  prefix: string,
  frames: readonly FrameDef[],
  partsBySlot: ReadonlyMap<Slot, readonly PartDef[]>,
  rng: RngStream,
): CreatureInstance[] {
  const team: CreatureInstance[] = [];
  for (let i = 0; i < 3; i++) {
    const frame = rng.pick(frames);
    const parts = {} as Record<Slot, string>;
    for (const slot of ALL_SLOTS) {
      const slotPool = partsBySlot.get(slot) ?? [];
      parts[slot] = rng.pick(slotPool).id;
    }
    team.push({
      uid: `${prefix}_${i}`,
      genome: { frameId: frame.id, parts, palette: '#7dcfa6' },
      level: 1,
      xp: 0,
      stars: 1,
      bond: 0,
      fusedCount: 0,
      acquiredFrom: 'sim',
    });
  }
  return team;
}

function recordCounts(
  tallies: Map<string, Tally>,
  playerIds: readonly string[],
  enemyIds: readonly string[],
  winner: 'player' | 'enemy',
): void {
  const pCounts = new Map<string, number>();
  const eCounts = new Map<string, number>();
  for (const id of playerIds) pCounts.set(id, (pCounts.get(id) ?? 0) + 1);
  for (const id of enemyIds) eCounts.set(id, (eCounts.get(id) ?? 0) + 1);

  const keys = new Set([...pCounts.keys(), ...eCounts.keys()]);
  for (const key of keys) {
    const pN = pCounts.get(key) ?? 0;
    const eN = eCounts.get(key) ?? 0;
    if (pN === eN) continue;
    const entry = tallies.get(key) ?? { wins: 0, total: 0 };
    if (pN > eN) {
      entry.total += 1;
      if (winner === 'player') entry.wins += 1;
    } else {
      entry.total += 1;
      if (winner === 'enemy') entry.wins += 1;
    }
    tallies.set(key, entry);
  }
}

function extractTeamMetrics(
  team: readonly CreatureInstance[],
  registry: ContentRegistry,
): { classes: ClassId[]; frames: string[]; parts: string[]; cards: string[] } {
  const classes: ClassId[] = [];
  const frames: string[] = [];
  const parts: string[] = [];
  const cards: string[] = [];
  for (const c of team) {
    const frame = registry.framesById.get(c.genome.frameId);
    if (frame) classes.push(frame.class);
    frames.push(c.genome.frameId);
    for (const slot of ALL_SLOTS) {
      const partId = c.genome.parts[slot];
      parts.push(partId);
      const part = registry.partsById.get(partId);
      if (part?.cardId) cards.push(part.cardId);
    }
  }
  return { classes, frames, parts, cards };
}

function maxDeviation(tallies: ReadonlyMap<string, Tally>): { id: string; delta: number; rate: number } {
  let worst = { id: 'none', delta: 0, rate: 50 };
  for (const [id, t] of tallies.entries()) {
    if (t.total === 0) continue;
    const rate = (t.wins / t.total) * 100;
    const delta = Math.abs(rate - 50);
    if (delta > worst.delta) {
      worst = { id, delta, rate };
    }
  }
  return worst;
}

function main(): void {
  const battleCount = Number(parseArg('--battles=', '10000'));
  const seed = parseArg('--seed=', 'menagerie-sim-1');
  const aiTier = parseArg('--ai=', 'normal') as AiTier;

  const registry = loadStarterRegistry();
  const frames = [...registry.framesById.values()];
  const partsBySlot = new Map<Slot, PartDef[]>();
  for (const slot of ALL_SLOTS) partsBySlot.set(slot, []);
  for (const part of registry.partsById.values()) {
    partsBySlot.get(part.slot)?.push(part);
  }

  const rng = createRng(seed);
  const classTallies = new Map<string, Tally>();
  const frameTallies = new Map<string, Tally>();
  const partTallies = new Map<string, Tally>();
  const cardTallies = new Map<string, Tally>();
  const rounds: number[] = [];

  const startMs = performance.now();
  for (let i = 0; i < battleCount; i++) {
    const pTeam = buildRandomTeam('p', frames, partsBySlot, rng);
    const eTeam = buildRandomTeam('e', frames, partsBySlot, rng);
    const result = runAutoBattle(pTeam, eTeam, registry, `${seed}:${i}`, aiTier, aiTier);
    const winner = result.winner ?? 'enemy';
    rounds.push(result.round);

    const pm = extractTeamMetrics(pTeam, registry);
    const em = extractTeamMetrics(eTeam, registry);
    recordCounts(classTallies, pm.classes, em.classes, winner);
    recordCounts(frameTallies, pm.frames, em.frames, winner);
    recordCounts(partTallies, pm.parts, em.parts, winner);
    recordCounts(cardTallies, pm.cards, em.cards, winner);
  }
  const elapsedSec = (performance.now() - startMs) / 1000;

  rounds.sort((a, b) => a - b);
  const medianRounds = rounds[Math.floor(rounds.length / 2)] ?? 0;
  const p25Rounds = rounds[Math.floor(rounds.length * 0.25)] ?? 0;
  const p75Rounds = rounds[Math.floor(rounds.length * 0.75)] ?? 0;

  console.log(`sim:battle (${battleCount} battles, ai=${aiTier}, elapsed=${elapsedSec.toFixed(2)}s)`);
  console.log(`Rounds: median=${medianRounds}, IQR=[${p25Rounds}, ${p75Rounds}], min=${rounds[0]}, max=${rounds[rounds.length - 1]}`);

  let failed = elapsedSec >= 60 || medianRounds < 4 || medianRounds > 9;
  for (const c of registry.classesById.keys()) {
    const t = classTallies.get(c) ?? { wins: 0, total: 0 };
    const pct = t.total > 0 ? (t.wins / t.total) * 100 : 50;
    const inBand = pct >= 45 && pct <= 55;
    if (!inBand) failed = true;
    console.log(`  class ${c.padEnd(6)} ${pct.toFixed(2)}% (${t.wins}/${t.total}) ${inBand ? 'OK' : 'OUT'}`);
  }

  const worstFrame = maxDeviation(frameTallies);
  const worstPart = maxDeviation(partTallies);
  const worstCard = maxDeviation(cardTallies);
  console.log(`Max delta from 50%: frame=${worstFrame.id} (${worstFrame.rate.toFixed(2)}%), part=${worstPart.id} (${worstPart.rate.toFixed(2)}%), card=${worstCard.id} (${worstCard.rate.toFixed(2)}%)`);
  if (worstFrame.delta > 8 || worstPart.delta > 8 || worstCard.delta > 8) {
    failed = true;
  }

  if (failed) {
    process.exitCode = 1;
  }
}

main();
