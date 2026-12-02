import type { AiTier } from '../core/battle/ai';
import type { ContentRegistry } from '../core/contentLoader';
import type { AppEvents, EventBus } from '../core/eventBus';
import { computeCreatureStats, createCreatureFromFrame } from '../core/genome';
import { formatString, getString, type StringTable } from '../core/strings';
import type { ClassId, FrameDef } from '../core/types';

const CLASS_ICON: Record<ClassId, string> = {
  tide: '●',
  ember: '▲',
  bloom: '✿',
  gale: '◆',
  stone: '■',
  umbra: '☾',
};

export interface TeamSelectHandle {
  element: HTMLElement;
  open(): void;
  close(): void;
}

function buildFooter(
  strings: StringTable,
  onStart: () => void,
  onBack: () => void,
): { footer: HTMLElement; startBtn: HTMLButtonElement; countEl: HTMLElement } {
  const footer = document.createElement('div');
  footer.className = 'team-footer';

  const countEl = document.createElement('span');
  countEl.className = 'pill';
  countEl.dataset.testid = 'team-selected-count';

  const actions = document.createElement('div');
  actions.className = 'team-actions';

  const backBtn = document.createElement('button');
  backBtn.type = 'button';
  backBtn.className = 'btn';
  backBtn.textContent = getString(strings, 'team.back');
  backBtn.dataset.testid = 'btn-team-back';
  backBtn.addEventListener('click', onBack);

  const startBtn = document.createElement('button');
  startBtn.type = 'button';
  startBtn.className = 'btn btn-primary';
  startBtn.textContent = getString(strings, 'team.startBattle');
  startBtn.dataset.testid = 'btn-start-battle';
  startBtn.addEventListener('click', onStart);

  actions.append(backBtn, startBtn);
  footer.append(countEl, actions);
  return { footer, startBtn, countEl };
}

function createDifficultyBar(
  strings: StringTable,
  onSelect: (tier: AiTier) => void,
): { row: HTMLElement; buttons: Map<AiTier, HTMLButtonElement> } {
  const row = document.createElement('div');
  row.className = 'diff-row';
  const label = document.createElement('span');
  label.textContent = getString(strings, 'team.difficulty');
  row.append(label);

  const buttons = new Map<AiTier, HTMLButtonElement>();
  for (const tier of ['easy', 'normal', 'hard'] as const) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'btn btn-compact';
    btn.textContent = getString(strings, `team.${tier}`);
    btn.dataset.testid = `ai-${tier}`;
    btn.addEventListener('click', () => onSelect(tier));
    buttons.set(tier, btn);
    row.append(btn);
  }
  return { row, buttons };
}

function createFramePickButton(
  frame: FrameDef,
  strings: StringTable,
  registry: ContentRegistry,
  onToggle: (frameId: string) => void,
): { btn: HTMLButtonElement; role: HTMLElement } {
  const sample = createCreatureFromFrame(`box_${frame.id}`, frame.id, registry);
  const stats = computeCreatureStats(sample, registry);
  const classDef = registry.classesById.get(frame.class);
  const btn = document.createElement('button');
  btn.type = 'button';
  btn.className = 'creature-pick-btn';
  btn.dataset.testid = `pick-${frame.id}`;

  const portrait = document.createElement('div');
  portrait.className = 'creature-portrait creature-portrait-hd';
  portrait.setAttribute('role', 'img');
  portrait.setAttribute('aria-label', frame.name);
  portrait.style.backgroundImage = `url('/assets/processed/creatures/${frame.id}.png')`;

  const info = document.createElement('div');
  info.className = 'creature-pick-info';
  const nameEl = document.createElement('strong');
  nameEl.textContent = `${CLASS_ICON[frame.class]} ${frame.name.replace(' [PLACEHOLDER]', '')} · ${classDef?.name ?? frame.class}`;
  const statEl = document.createElement('span');
  statEl.textContent = `HP ${stats.hp} · SPD ${stats.speed} · PWR ${stats.power}`;
  const role = document.createElement('span');
  role.className = 'pill role-pill';
  role.hidden = true;

  info.append(nameEl, statEl);
  if (frame.loreKey) {
    const loreEl = document.createElement('small');
    loreEl.className = 'creature-lore';
    loreEl.textContent = getString(strings, frame.loreKey);
    info.append(loreEl);
  }
  info.append(role);
  btn.append(portrait, info);
  btn.addEventListener('click', () => onToggle(frame.id));
  return { btn, role };
}

function updateTeamSelectState(
  strings: StringTable,
  selected: readonly string[],
  aiTier: AiTier,
  diffButtons: ReadonlyMap<AiTier, HTMLButtonElement>,
  frameBtns: ReadonlyMap<string, HTMLButtonElement>,
  roleBadges: ReadonlyMap<string, HTMLElement>,
  countEl: HTMLElement,
  startBtn: HTMLButtonElement,
): void {
  countEl.textContent = formatString(getString(strings, 'team.selectedCount'), {
    count: selected.length,
  });
  startBtn.disabled = selected.length !== 3;
  for (const [tier, btn] of diffButtons.entries()) {
    btn.classList.toggle('btn-secondary', tier === aiTier);
    btn.setAttribute('aria-pressed', String(tier === aiTier));
  }
  for (const [id, btn] of frameBtns.entries()) {
    const idx = selected.indexOf(id);
    const isSel = idx !== -1;
    btn.classList.toggle('is-selected', isSel);
    btn.setAttribute('aria-pressed', String(isSel));
    const badge = roleBadges.get(id);
    if (badge) {
      badge.textContent = idx === 0
        ? getString(strings, 'team.roleFront')
        : idx > 0
          ? `${getString(strings, 'team.roleBack')} ${idx}`
          : '';
      badge.hidden = !isSel;
    }
  }
}

function populateFrameGrid(
  grid: HTMLElement,
  strings: StringTable,
  registry: ContentRegistry,
  onToggle: (id: string) => void,
): {
  frameBtns: Map<string, HTMLButtonElement>;
  roleBadges: Map<string, HTMLElement>;
} {
  const frameBtns = new Map<string, HTMLButtonElement>();
  const roleBadges = new Map<string, HTMLElement>();
  for (const frame of registry.framesById.values()) {
    const item = createFramePickButton(frame, strings, registry, onToggle);
    frameBtns.set(frame.id, item.btn);
    roleBadges.set(frame.id, item.role);
    grid.append(item.btn);
  }
  return { frameBtns, roleBadges };
}

function createTeamModalShell(strings: StringTable): {
  backdrop: HTMLElement;
  card: HTMLElement;
  grid: HTMLElement;
} {
  const backdrop = document.createElement('section');
  backdrop.className = 'modal-backdrop';
  backdrop.hidden = true;
  backdrop.dataset.testid = 'team-select';
  const card = document.createElement('div');
  card.className = 'modal-card team-card';
  const title = document.createElement('h2');
  title.textContent = getString(strings, 'team.heading');
  const sub = document.createElement('p');
  sub.className = 'title-subtitle';
  sub.textContent = getString(strings, 'team.subtitle');
  const grid = document.createElement('div');
  grid.className = 'team-grid';
  card.append(title, sub, grid);
  backdrop.append(card);
  return { backdrop, card, grid };
}

export function createTeamSelect(
  strings: StringTable,
  registry: ContentRegistry,
  bus: EventBus<AppEvents>,
  onCancel: () => void,
): TeamSelectHandle {
  const { backdrop, card, grid } = createTeamModalShell(strings);
  let selected: string[] = [];
  let aiTier: AiTier = 'normal';

  const { frameBtns, roleBadges } = populateFrameGrid(grid, strings, registry, (id) => {
    selected = selected.includes(id)
      ? selected.filter((f) => f !== id)
      : selected.length < 3
        ? [...selected, id]
        : selected;
    syncUi();
  });

  const diff = createDifficultyBar(strings, (tier) => {
    aiTier = tier;
    syncUi();
  });
  const footer = buildFooter(
    strings,
    () => {
      if (selected.length !== 3) return;
      backdrop.hidden = true;
      bus.emit('ui:startBattle', { playerFrames: [...selected], aiTier });
    },
    () => {
      backdrop.hidden = true;
      onCancel();
    },
  );

  const syncUi = (): void =>
    updateTeamSelectState(strings, selected, aiTier, diff.buttons, frameBtns, roleBadges, footer.countEl, footer.startBtn);

  card.append(diff.row, footer.footer);
  syncUi();

  return {
    element: backdrop,
    open() {
      selected = [];
      backdrop.hidden = false;
      syncUi();
    },
    close() {
      backdrop.hidden = true;
    },
  };
}
