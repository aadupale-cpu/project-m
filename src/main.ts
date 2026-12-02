import './ui/styles.css';
import rawStrings from './data/strings/en.json';
import { loadStarterRegistry } from './data/combat/bundle';
import { createEventBus, type AppEvents, type AppSettingsPayload } from './core/eventBus';
import { createEmptySave } from './core/saveSchema';
import { formatString, getString, isStringTable, type StringTable } from './core/strings';
import { createGame } from './game/createGame';
import { hasAnySave, loadSlot, saveSlot } from './save/db';
import { mountBattleFlow } from './ui/battleController';
import { createPwaUpdateBanner } from './ui/pwaUpdate';
import { createSettingsModal } from './ui/settingsModal';
import { createTitleOverlay, type TitleOverlayHandle } from './ui/titleOverlay';

const AUTOSAVE_SLOT = 'autosave';

function applyAccessibilityAttrs(settings: AppSettingsPayload): void {
  document.documentElement.dataset.reducedMotion = String(settings.reducedMotion);
  document.documentElement.dataset.largeText = String(settings.largeText);
}

function wireSaveEvents(
  bus: ReturnType<typeof createEventBus<AppEvents>>,
  strings: StringTable,
  titleOverlay: TitleOverlayHandle,
): void {
  bus.on('ui:newGame', async () => {
    const freshSave = createEmptySave(Date.now());
    await saveSlot(AUTOSAVE_SLOT, freshSave);
    titleOverlay.setContinueEnabled(true);
    titleOverlay.setStatus(getString(strings, 'title.saveCreated'));
    bus.emit('save:updated', { hasSave: true, savedAt: freshSave.savedAt });
  });

  bus.on('ui:continue', async () => {
    const existing = await loadSlot(AUTOSAVE_SLOT);
    if (!existing) {
      titleOverlay.setContinueEnabled(false);
      return;
    }
    const label = formatString(getString(strings, 'title.saveLoaded'), {
      day: existing.clock.day,
    });
    titleOverlay.setStatus(label);
  });
}

async function bootstrap(): Promise<void> {
  if (!isStringTable(rawStrings)) {
    throw new Error('Invalid string table: src/data/strings/en.json');
  }
  const strings = rawStrings;
  const registry = loadStarterRegistry();
  const stageEl = document.getElementById('game-stage');
  const uiRoot = document.getElementById('ui-root');
  if (!stageEl || !uiRoot) {
    throw new Error('Missing root mount elements.');
  }

  const prefersReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const initialSettings: AppSettingsPayload = {
    reducedMotion: prefersReduced,
    largeText: false,
  };
  applyAccessibilityAttrs(initialSettings);

  const bus = createEventBus<AppEvents>();
  bus.on('ui:settingsChanged', applyAccessibilityAttrs);

  const titleOverlay = createTitleOverlay(strings, bus);
  const pwaBanner = createPwaUpdateBanner(strings);
  const settingsModal = createSettingsModal({
    strings,
    bus,
    initialSettings,
    getActiveSave: () => loadSlot(AUTOSAVE_SLOT),
    onImportSave: async (save) => {
      await saveSlot(AUTOSAVE_SLOT, save);
      titleOverlay.setContinueEnabled(true);
      titleOverlay.setStatus(formatString(getString(strings, 'title.saveLoaded'), { day: save.clock.day }));
    },
  });

  uiRoot.append(titleOverlay.element, pwaBanner.element, settingsModal.element);
  mountBattleFlow({ uiRoot, strings, registry, bus, titleOverlay });
  createGame(stageEl, bus, prefersReduced);

  bus.on('ui:openSettings', () => settingsModal.open());
  wireSaveEvents(bus, strings, titleOverlay);

  titleOverlay.setContinueEnabled(await hasAnySave());
  if ('serviceWorker' in navigator && import.meta.env.PROD) {
    const reg = await navigator.serviceWorker.getRegistration();
    titleOverlay.setOfflineBadgeVisible(Boolean(reg));
  }
}

void bootstrap();
