import type { AppEvents, EventBus } from '../core/eventBus';
import { getString, type StringTable } from '../core/strings';

export interface TitleOverlayHandle {
  element: HTMLElement;
  setContinueEnabled(enabled: boolean): void;
  setStatus(message: string): void;
  setOfflineBadgeVisible(visible: boolean): void;
  setVisible(visible: boolean): void;
}

function makeButton(label: string, className: string, testId: string): HTMLButtonElement {
  const btn = document.createElement('button');
  btn.type = 'button';
  btn.className = className;
  btn.textContent = label;
  btn.dataset.testid = testId;
  return btn;
}

function createTitleHeader(strings: StringTable): {
  badgeRow: HTMLElement;
  offlineBadge: HTMLElement;
  heading: HTMLElement;
  subtitle: HTMLElement;
} {
  const badgeRow = document.createElement('div');
  badgeRow.className = 'badge-row';

  const buildBadge = document.createElement('span');
  buildBadge.className = 'pill';
  buildBadge.textContent = getString(strings, 'app.buildBadge');

  const offlineBadge = document.createElement('span');
  offlineBadge.className = 'pill';
  offlineBadge.textContent = getString(strings, 'title.offlineReady');
  offlineBadge.hidden = true;
  badgeRow.append(buildBadge, offlineBadge);

  const heading = document.createElement('h1');
  heading.id = 'app-title';
  heading.className = 'title-heading';
  heading.textContent = getString(strings, 'app.title');

  const subtitle = document.createElement('p');
  subtitle.className = 'title-subtitle';
  subtitle.textContent = getString(strings, 'app.subtitle');
  return { badgeRow, offlineBadge, heading, subtitle };
}

export function createTitleOverlay(
  strings: StringTable,
  bus: EventBus<AppEvents>,
): TitleOverlayHandle {
  const wrapper = document.createElement('main');
  wrapper.className = 'title-top';

  const card = document.createElement('section');
  card.className = 'title-card';
  card.setAttribute('aria-labelledby', 'app-title');

  const header = createTitleHeader(strings);
  const actions = document.createElement('div');
  actions.className = 'title-actions';

  const battleBtn = makeButton(getString(strings, 'title.battleArena'), 'btn btn-primary', 'btn-battle');
  const newBtn = makeButton(getString(strings, 'title.newGame'), 'btn', 'btn-new-game');
  const continueBtn = makeButton(getString(strings, 'title.continue'), 'btn btn-secondary', 'btn-continue');
  continueBtn.disabled = true;
  const settingsBtn = makeButton(getString(strings, 'title.settings'), 'btn', 'btn-settings');

  actions.append(battleBtn, newBtn, continueBtn, settingsBtn);

  const statusNote = document.createElement('p');
  statusNote.className = 'status-note';
  statusNote.dataset.testid = 'status-note';
  statusNote.setAttribute('aria-live', 'polite');
  statusNote.textContent = getString(strings, 'phase0.previewNotice');

  card.append(header.badgeRow, header.heading, header.subtitle, actions, statusNote);
  wrapper.append(card);

  battleBtn.addEventListener('click', () => bus.emit('ui:openTeamSelect', undefined));
  newBtn.addEventListener('click', () => bus.emit('ui:newGame', undefined));
  continueBtn.addEventListener('click', () => bus.emit('ui:continue', undefined));
  settingsBtn.addEventListener('click', () => bus.emit('ui:openSettings', undefined));

  return {
    element: wrapper,
    setContinueEnabled(enabled: boolean) {
      continueBtn.disabled = !enabled;
    },
    setStatus(message: string) {
      statusNote.textContent = message;
    },
    setOfflineBadgeVisible(visible: boolean) {
      header.offlineBadge.hidden = !visible;
    },
    setVisible(visible: boolean) {
      wrapper.hidden = !visible;
    },
  };
}
