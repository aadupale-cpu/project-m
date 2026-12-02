import { computeComboMultiplier, computeDamagePreview, getEffectiveSpeed } from '../core/battle/damage';
import {
  findCombatant,
  getValidTargets,
  type BattleCombatant,
  type BattleState,
  type CardInstance,
} from '../core/battle/state';
import type { ContentRegistry } from '../core/contentLoader';
import type { BattleSpeed } from '../core/eventBus';
import { formatString, getString, type StringTable } from '../core/strings';
import type { CardDef, ClassId } from '../core/types';

const CLASS_ICON: Record<ClassId, string> = {
  tide: '●',
  ember: '▲',
  bloom: '✿',
  gale: '◆',
  stone: '■',
  umbra: '☾',
};

export interface BattleHudHandlers {
  onSelectCard(cardInstanceId: string): void;
  onPlayCardOnTarget(cardInstanceId: string, targetUid: string): void;
  onUndo(): void;
  onResolve(): void;
  onCycleSpeed(): void;
  onToggleGrid(): void;
  onQuit(): void;
}

export interface BattleHudHandle {
  element: HTMLElement;
  setVisible(visible: boolean): void;
  render(
    state: BattleState,
    selectedCardId: string | null,
    speed: BattleSpeed,
    gridVisible: boolean,
    busy: boolean,
  ): void;
}

function makeHudButton(label: string, cls: string, testId: string, fn: () => void): HTMLButtonElement {
  const b = document.createElement('button');
  b.type = 'button';
  b.className = cls;
  b.textContent = label;
  b.dataset.testid = testId;
  b.addEventListener('click', fn);
  return b;
}

function buildTopBar(strings: StringTable, handlers: BattleHudHandlers) {
  const bar = document.createElement('header');
  bar.className = 'battle-topbar';

  const left = document.createElement('div');
  left.className = 'battle-top-pills';
  const roundEl = document.createElement('span');
  roundEl.className = 'pill';
  roundEl.dataset.testid = 'battle-round';
  const energyEl = document.createElement('span');
  energyEl.className = 'pill';
  energyEl.dataset.testid = 'battle-energy';
  const turnOrderEl = document.createElement('span');
  turnOrderEl.className = 'pill turn-pill';
  left.append(roundEl, energyEl, turnOrderEl);

  const right = document.createElement('div');
  right.className = 'battle-top-actions';
  const speedBtn = makeHudButton('', 'btn btn-compact', 'btn-speed', handlers.onCycleSpeed);
  const gridBtn = makeHudButton('', 'btn btn-compact', 'btn-grid', handlers.onToggleGrid);
  const quitBtn = makeHudButton(getString(strings, 'battle.quit'), 'btn btn-compact', 'btn-battle-quit', handlers.onQuit);
  right.append(speedBtn, gridBtn, quitBtn);

  bar.append(left, right);
  return { bar, roundEl, energyEl, speedBtn, gridBtn, turnOrderEl };
}

function describeCardPreview(
  state: BattleState,
  cardInst: CardInstance,
  target: BattleCombatant,
  registry: ContentRegistry,
  strings: StringTable,
): string {
  const card = registry.cardsById.get(cardInst.cardId);
  const actor = findCombatant(state, cardInst.ownerUid);
  if (!card || !actor) return '';
  const dmgEff = card.effects.find((e) => e.kind === 'damage');
  if (!dmgEff || dmgEff.kind !== 'damage') {
    return formatString(getString(strings, 'battle.previewSupport'), {
      card: card.name.replace(' [PLACEHOLDER]', ''),
      target: target.name.replace(' [PLACEHOLDER]', ''),
    });
  }
  const ownerCards = state.player.queued
    .filter((q) => q.cardInstance.ownerUid === actor.uid)
    .map((q) => registry.cardsById.get(q.cardInstance.cardId))
    .filter((c): c is CardDef => c !== undefined);
  const combo = computeComboMultiplier([...ownerCards, card]);
  const prev = computeDamagePreview(actor, target, dmgEff.value, card.class, state.player, combo, registry);
  return formatString(getString(strings, 'battle.previewDamage'), {
    card: card.name.replace(' [PLACEHOLDER]', ''),
    target: target.name.replace(' [PLACEHOLDER]', ''),
    dmg: prev.finalDamage,
  });
}

function makeCardBtn(
  state: BattleState,
  inst: CardInstance,
  idx: number,
  selectedCardId: string | null,
  busy: boolean,
  strings: StringTable,
  registry: ContentRegistry,
  handlers: BattleHudHandlers,
): HTMLButtonElement | null {
  const card = registry.cardsById.get(inst.cardId);
  const owner = findCombatant(state, inst.ownerUid);
  if (!card || !owner) return null;

  const btn = document.createElement('button');
  btn.type = 'button';
  btn.className = `card-btn class-${card.class}`;
  if (inst.instanceId === selectedCardId) btn.classList.add('is-selected');
  btn.disabled = busy || owner.hp <= 0 || state.player.energy < card.cost;
  btn.dataset.testid = `hand-card-${idx}`;

  const costLine = document.createElement('div');
  costLine.className = 'card-top';
  costLine.textContent = `${CLASS_ICON[card.class]} ${card.cost}E · ${getString(strings, `battle.${card.reach}`)}`;
  const titleLine = document.createElement('strong');
  titleLine.textContent = card.name.replace(' [PLACEHOLDER]', '');
  const effectLine = document.createElement('span');
  const eff = card.effects[0];
  effectLine.textContent = eff?.kind === 'damage'
    ? `DMG ${eff.value}`
    : eff?.kind === 'shield'
      ? `SHD ${eff.value}`
      : eff?.kind === 'heal'
        ? `HEAL ${eff.value}`
        : 'SKILL';

  btn.append(costLine, titleLine, effectLine);
  btn.addEventListener('click', () => {
    if (inst.instanceId === selectedCardId) {
      const valid = getValidTargets(state, 'player', inst, registry);
      if (valid[0]) handlers.onPlayCardOnTarget(inst.instanceId, valid[0].uid);
      return;
    }
    handlers.onSelectCard(inst.instanceId);
  });
  return btn;
}

function renderHandAndTargets(
  state: BattleState,
  selectedCardId: string | null,
  busy: boolean,
  strings: StringTable,
  registry: ContentRegistry,
  handlers: BattleHudHandlers,
  previewText: HTMLElement,
  targetRow: HTMLElement,
  handRow: HTMLElement,
): void {
  handRow.innerHTML = '';
  targetRow.innerHTML = '';
  const selectedInst = state.player.hand.find((c) => c.instanceId === selectedCardId) ?? null;

  if (selectedInst && !busy) {
    const validTargets = getValidTargets(state, 'player', selectedInst, registry);
    const first = validTargets[0];
    previewText.textContent = first
      ? describeCardPreview(state, selectedInst, first, registry, strings)
      : getString(strings, 'battle.selectCard');

    for (const tgt of validTargets) {
      const label = `${tgt.side === 'player' ? 'Ally' : 'Foe'} ${tgt.position + 1}: ${tgt.name.replace(' [PLACEHOLDER]', '')}`;
      targetRow.append(makeHudButton(label, 'btn btn-compact btn-target', `target-btn-${tgt.uid}`, () => {
        handlers.onPlayCardOnTarget(selectedInst.instanceId, tgt.uid);
      }));
    }
  } else {
    previewText.textContent = state.player.lastStandRounds > 0
      ? getString(strings, 'battle.lastStand')
      : getString(strings, 'battle.selectCard');
  }

  state.player.hand.forEach((inst, idx) => {
    const btn = makeCardBtn(state, inst, idx, selectedCardId, busy, strings, registry, handlers);
    if (btn) handRow.append(btn);
  });
}

export function createBattleHud(
  strings: StringTable,
  registry: ContentRegistry,
  handlers: BattleHudHandlers,
): BattleHudHandle {
  const root = document.createElement('div');
  root.className = 'battle-hud';
  root.hidden = true;
  root.dataset.testid = 'battle-hud';

  const top = buildTopBar(strings, handlers);
  const bottom = document.createElement('section');
  bottom.className = 'battle-bottom';
  const previewRow = document.createElement('div');
  previewRow.className = 'preview-row';
  const previewText = document.createElement('span');
  previewText.className = 'pill preview-pill';
  previewText.dataset.testid = 'damage-preview';
  const targetRow = document.createElement('div');
  targetRow.className = 'target-row';
  previewRow.append(previewText, targetRow);

  const handRow = document.createElement('div');
  handRow.className = 'hand-row';
  const actionRow = document.createElement('div');
  actionRow.className = 'battle-actions';
  const undoBtn = makeHudButton(getString(strings, 'battle.undo'), 'btn', 'btn-undo', handlers.onUndo);
  const resolveBtn = makeHudButton(getString(strings, 'battle.resolve'), 'btn btn-primary', 'btn-resolve', handlers.onResolve);
  actionRow.append(undoBtn, resolveBtn);
  bottom.append(previewRow, handRow, actionRow);
  root.append(top.bar, bottom);

  return {
    element: root,
    setVisible: (visible) => { root.hidden = !visible; },
    render(state, selectedCardId, speed, gridVisible, busy) {
      top.roundEl.textContent = formatString(getString(strings, 'battle.round'), { round: state.round });
      top.energyEl.textContent = formatString(getString(strings, 'battle.energy'), { energy: state.player.energy });
      top.speedBtn.textContent = formatString(getString(strings, 'battle.speed'), { speed });
      top.gridBtn.textContent = getString(strings, gridVisible ? 'battle.gridOn' : 'battle.gridOff');
      const alive = [...state.player.combatants, ...state.enemy.combatants]
        .filter((u) => u.hp > 0)
        .sort((a, b) => getEffectiveSpeed(b) - getEffectiveSpeed(a));
      top.turnOrderEl.textContent = `${getString(strings, 'battle.turnOrder')} ${alive.slice(0, 4).map((u) => `${u.side === 'player' ? 'P' : 'E'}${u.position + 1}`).join('>')}`;
      undoBtn.disabled = busy || state.player.queued.length === 0;
      resolveBtn.disabled = busy || state.phase !== 'planning';
      resolveBtn.textContent = state.player.queued.length > 0
        ? `${getString(strings, 'battle.resolve')} (${state.player.queued.length})`
        : getString(strings, 'battle.resolve');
      renderHandAndTargets(state, selectedCardId, busy, strings, registry, handlers, previewText, targetRow, handRow);
    },
  };
}
