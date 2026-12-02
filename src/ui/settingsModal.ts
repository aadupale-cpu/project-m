import type { AppEvents, AppSettingsPayload, EventBus } from '../core/eventBus';
import { getString, type StringTable } from '../core/strings';
import type { SaveFile } from '../core/types';
import { exportSaveJson, importSaveJson } from '../save/db';

export interface SettingsModalOptions {
  strings: StringTable;
  bus: EventBus<AppEvents>;
  initialSettings: AppSettingsPayload;
  getActiveSave: () => Promise<SaveFile | null>;
  onImportSave: (save: SaveFile) => Promise<void>;
}

export interface SettingsModalHandle {
  element: HTMLElement;
  open(): void;
  close(): void;
}

function createCheckboxRow(
  label: string,
  checked: boolean,
  testId: string,
): { row: HTMLLabelElement; input: HTMLInputElement } {
  const row = document.createElement('label');
  row.className = 'setting-row';
  const span = document.createElement('span');
  span.textContent = label;
  const input = document.createElement('input');
  input.type = 'checkbox';
  input.checked = checked;
  input.dataset.testid = testId;
  row.append(span, input);
  return { row, input };
}

function createDialogHeader(strings: StringTable): {
  header: HTMLElement;
  closeBtn: HTMLButtonElement;
} {
  const header = document.createElement('div');
  header.className = 'modal-header';
  const heading = document.createElement('h2');
  heading.id = 'settings-heading';
  heading.textContent = getString(strings, 'settings.heading');

  const closeBtn = document.createElement('button');
  closeBtn.type = 'button';
  closeBtn.className = 'btn';
  closeBtn.textContent = getString(strings, 'settings.close');
  closeBtn.dataset.testid = 'btn-close-settings';
  header.append(heading, closeBtn);
  return { header, closeBtn };
}

function createImportControl(strings: StringTable): {
  label: HTMLLabelElement;
  input: HTMLInputElement;
} {
  const label = document.createElement('label');
  label.className = 'btn file-label';
  label.textContent = getString(strings, 'settings.importSave');
  const input = document.createElement('input');
  input.type = 'file';
  input.accept = '.json,application/json';
  input.className = 'file-input-hidden';
  label.append(input);
  return { label, input };
}

function triggerDownload(filename: string, content: string): void {
  const blob = new Blob([content], { type: 'application/json' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  document.body.append(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}

function wireSaveControls(
  options: SettingsModalOptions,
  exportBtn: HTMLButtonElement,
  importInput: HTMLInputElement,
  msg: HTMLElement,
): void {
  exportBtn.addEventListener('click', async () => {
    const active = await options.getActiveSave();
    if (active) {
      triggerDownload('menagerie-save.json', exportSaveJson(active));
    }
  });

  importInput.addEventListener('change', async () => {
    const file = importInput.files?.[0];
    if (!file) return;
    const imported = importSaveJson(await file.text());
    msg.textContent = imported
      ? getString(options.strings, 'settings.importSuccess')
      : getString(options.strings, 'settings.importError');
    if (imported) {
      await options.onImportSave(imported);
    }
    importInput.value = '';
  });
}

export function createSettingsModal(
  options: SettingsModalOptions,
): SettingsModalHandle {
  const { strings, bus } = options;
  const state: AppSettingsPayload = { ...options.initialSettings };

  const backdrop = document.createElement('div');
  backdrop.className = 'modal-backdrop';
  backdrop.hidden = true;
  backdrop.dataset.testid = 'settings-modal';

  const card = document.createElement('div');
  card.className = 'modal-card';
  card.setAttribute('role', 'dialog');
  card.setAttribute('aria-modal', 'true');
  card.setAttribute('aria-labelledby', 'settings-heading');

  const { header, closeBtn } = createDialogHeader(strings);
  const motion = createCheckboxRow(getString(strings, 'settings.reducedMotion'), state.reducedMotion, 'toggle-reduced-motion');
  const large = createCheckboxRow(getString(strings, 'settings.largeText'), state.largeText, 'toggle-large-text');

  const exportBtn = document.createElement('button');
  exportBtn.type = 'button';
  exportBtn.className = 'btn';
  exportBtn.textContent = getString(strings, 'settings.exportSave');
  exportBtn.dataset.testid = 'btn-export-save';

  const importer = createImportControl(strings);
  const msg = document.createElement('p');
  msg.className = 'status-note';
  msg.setAttribute('aria-live', 'polite');

  card.append(header, motion.row, large.row, exportBtn, importer.label, msg);
  backdrop.append(card);

  const emitSettings = (): void => bus.emit('ui:settingsChanged', { ...state });
  motion.input.addEventListener('change', () => {
    state.reducedMotion = motion.input.checked;
    emitSettings();
  });
  large.input.addEventListener('change', () => {
    state.largeText = large.input.checked;
    emitSettings();
  });
  wireSaveControls(options, exportBtn, importer.input, msg);

  const close = (): void => {
    backdrop.hidden = true;
  };
  closeBtn.addEventListener('click', close);
  backdrop.addEventListener('click', (e) => {
    if (e.target === backdrop) close();
  });
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && !backdrop.hidden) close();
  });

  return {
    element: backdrop,
    open() {
      msg.textContent = '';
      backdrop.hidden = false;
      closeBtn.focus();
    },
    close,
  };
}
