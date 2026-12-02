import { openDB, type IDBPDatabase } from 'idb';
import {
  parseSaveEnvelope,
  serializeSaveEnvelope,
} from '../core/saveSchema';
import type { SaveFile } from '../core/types';

const DB_NAME = 'menagerie-saves';
const DB_VERSION = 1;
const STORE_SLOTS = 'slots';
const STORE_META = 'meta';

let dbPromise: Promise<IDBPDatabase> | null = null;
let persistRequested = false;

function getDb(): Promise<IDBPDatabase> {
  if (!dbPromise) {
    dbPromise = openDB(DB_NAME, DB_VERSION, {
      upgrade(db) {
        if (!db.objectStoreNames.contains(STORE_SLOTS)) {
          db.createObjectStore(STORE_SLOTS);
        }
        if (!db.objectStoreNames.contains(STORE_META)) {
          db.createObjectStore(STORE_META);
        }
      },
    });
  }
  return dbPromise;
}

async function ensurePersistentStorage(): Promise<void> {
  if (persistRequested) return;
  persistRequested = true;
  try {
    if (navigator.storage?.persist) {
      await navigator.storage.persist();
    }
  } catch {
    // Ignore storage persistence rejections on unsupported browsers.
  }
}

export async function saveSlot(slotId: string, save: SaveFile): Promise<void> {
  const db = await getDb();
  const payload = serializeSaveEnvelope(save);
  const tempKey = `temp:${slotId}`;
  const tx = db.transaction([STORE_SLOTS, STORE_META], 'readwrite');
  const slots = tx.objectStore(STORE_SLOTS);
  const meta = tx.objectStore(STORE_META);
  await slots.put(payload, tempKey);
  await slots.put(payload, slotId);
  await slots.delete(tempKey);
  await meta.put({ slotId, savedAt: save.savedAt }, 'latest');
  await tx.done;
  await ensurePersistentStorage();
}

export async function loadSlot(slotId: string): Promise<SaveFile | null> {
  const db = await getDb();
  const raw = await db.get(STORE_SLOTS, slotId);
  if (typeof raw !== 'string') {
    return null;
  }
  return parseSaveEnvelope(raw);
}

export async function hasAnySave(): Promise<boolean> {
  const db = await getDb();
  const keys = await db.getAllKeys(STORE_SLOTS);
  return keys.some((k) => typeof k === 'string' && !k.startsWith('temp:'));
}

export function exportSaveJson(save: SaveFile): string {
  return serializeSaveEnvelope(save);
}

export function importSaveJson(rawText: string): SaveFile | null {
  return parseSaveEnvelope(rawText);
}
