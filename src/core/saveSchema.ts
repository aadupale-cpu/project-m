import type { SaveFile } from './types';

export const SAVE_SCHEMA_VERSION = 1;
export const DEFAULT_CANON_VERSION = 4;

export interface SaveEnvelope {
  save: SaveFile;
  checksum: string;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

export function createEmptySave(
  savedAt: number,
  playerName = 'Traveler',
): SaveFile {
  return {
    schemaVersion: SAVE_SCHEMA_VERSION,
    canonVersion: DEFAULT_CANON_VERSION,
    savedAt,
    playtimeSec: 0,
    player: {
      name: playerName,
      mapId: 'placeholder_hub',
      x: 0,
      y: 0,
      facing: 'down',
    },
    party: [],
    box: [],
    partInventory: {},
    items: {},
    currencies: {
      coins: 0,
      sigils: 0,
      echo: 0,
      essence: 0,
    },
    pity: [],
    rng: {
      world: 'seed:world:1',
      battle: 'seed:battle:1',
      gacha: 'seed:gacha:1',
      loot: 'seed:loot:1',
    },
    flags: {},
    counters: {},
    quests: {},
    codex: { frames: [], parts: [] },
    clock: { day: 1, minute: 480 },
    settings: { reducedMotion: false, largeText: false },
    summonHistory: [],
  };
}

export function computeSaveChecksum(save: SaveFile): string {
  const input = JSON.stringify(save);
  let hash = 0x811c9dc5;
  for (let i = 0; i < input.length; i++) {
    hash ^= input.charCodeAt(i);
    hash = Math.imul(hash, 0x01000193);
  }
  return (hash >>> 0).toString(16).padStart(8, '0');
}

function isValidPlayer(player: unknown): boolean {
  if (!isRecord(player)) return false;
  return (
    typeof player.name === 'string' &&
    typeof player.mapId === 'string' &&
    typeof player.x === 'number' &&
    typeof player.y === 'number' &&
    (player.facing === 'up' ||
      player.facing === 'down' ||
      player.facing === 'left' ||
      player.facing === 'right')
  );
}

function isValidCurrencies(currencies: unknown): boolean {
  if (!isRecord(currencies)) return false;
  return (
    typeof currencies.coins === 'number' &&
    typeof currencies.sigils === 'number' &&
    typeof currencies.echo === 'number' &&
    typeof currencies.essence === 'number'
  );
}

function isValidRng(rng: unknown): boolean {
  if (!isRecord(rng)) return false;
  return (
    typeof rng.world === 'string' &&
    typeof rng.battle === 'string' &&
    typeof rng.gacha === 'string' &&
    typeof rng.loot === 'string'
  );
}

export function isValidSaveFile(value: unknown): value is SaveFile {
  if (!isRecord(value)) return false;
  return (
    typeof value.schemaVersion === 'number' &&
    typeof value.canonVersion === 'number' &&
    typeof value.savedAt === 'number' &&
    typeof value.playtimeSec === 'number' &&
    isValidPlayer(value.player) &&
    Array.isArray(value.party) &&
    Array.isArray(value.box) &&
    isRecord(value.partInventory) &&
    isRecord(value.items) &&
    isValidCurrencies(value.currencies) &&
    Array.isArray(value.pity) &&
    isValidRng(value.rng) &&
    isRecord(value.flags) &&
    isRecord(value.counters) &&
    isRecord(value.quests) &&
    isRecord(value.codex) &&
    isRecord(value.clock) &&
    isRecord(value.settings) &&
    Array.isArray(value.summonHistory)
  );
}

export function migrateSaveFile(raw: unknown): SaveFile | null {
  if (!isValidSaveFile(raw)) {
    return null;
  }
  if (raw.schemaVersion < 1 || raw.schemaVersion > SAVE_SCHEMA_VERSION) {
    return null;
  }
  return raw;
}

export function serializeSaveEnvelope(save: SaveFile): string {
  const envelope: SaveEnvelope = {
    save,
    checksum: computeSaveChecksum(save),
  };
  return JSON.stringify(envelope, null, 2);
}

export function parseSaveEnvelope(raw: string): SaveFile | null {
  let parsed: unknown;
  try {
    parsed = JSON.parse(raw);
  } catch {
    return null;
  }
  if (!isRecord(parsed) || typeof parsed.checksum !== 'string') {
    return null;
  }
  const migrated = migrateSaveFile(parsed.save);
  if (!migrated) {
    return null;
  }
  if (computeSaveChecksum(migrated) !== parsed.checksum) {
    return null;
  }
  return migrated;
}
