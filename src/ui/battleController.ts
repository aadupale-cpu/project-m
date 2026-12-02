import { applyAiTurn, type AiTier } from '../core/battle/ai';
import { createBattleState, queueCard, resolveRound, undoLastQueued } from '../core/battle/engine';
import { getValidTargets, type BattleState } from '../core/battle/state';
import type { ContentRegistry } from '../core/contentLoader';
import type { AppEvents, BattleSpeed, EventBus } from '../core/eventBus';
import { createCreatureFromFrame } from '../core/genome';
import { createRng, deserializeRng } from '../core/rng';
import { createEmptySave } from '../core/saveSchema';
import type { StringTable } from '../core/strings';
import { loadSlot, saveSlot } from '../save/db';
import { createBattleHud, type BattleHudHandle } from './battleHud';
import { createBattleResultModal, type BattleResultHandle } from './battleResult';
import { createTeamSelect, type TeamSelectHandle } from './teamSelect';
import type { TitleOverlayHandle } from './titleOverlay';

const AUTOSAVE_SLOT = 'autosave';

interface BattleSession {
  state: BattleState | null;
  lastPlayerFrames: string[];
  currentTier: AiTier;
  speed: BattleSpeed;
  gridVisible: boolean;
  selectedCardId: string | null;
  busy: boolean;
  battleSeq: number;
  hud?: BattleHudHandle;
  resultModal?: BattleResultHandle;
  teamSelect?: TeamSelectHandle;
}

function pickEnemyFrames(
  registry: ContentRegistry,
  playerFrames: readonly string[],
  seed: string,
): string[] {
  const rng = createRng(`${seed}:foe`);
  const all = [...registry.framesById.keys()];
  const others = all.filter((id) => !playerFrames.includes(id));
  const pool = others.length >= 3 ? others : all;
  return [rng.pick(pool), rng.pick(pool), rng.pick(pool)];
}

async function recordBattleResult(won: boolean, onSaved: () => void): Promise<void> {
  const existing = (await loadSlot(AUTOSAVE_SLOT)) ?? createEmptySave(Date.now());
  const updated = {
    ...existing,
    savedAt: Date.now(),
    counters: {
      ...existing.counters,
      battlesPlayed: (existing.counters.battlesPlayed ?? 0) + 1,
      battlesWon: (existing.counters.battlesWon ?? 0) + (won ? 1 : 0),
    },
  };
  await saveSlot(AUTOSAVE_SLOT, updated);
  onSaved();
}

function syncView(s: BattleSession, registry: ContentRegistry, bus: EventBus<AppEvents>): void {
  if (!s.state || !s.hud) return;
  s.hud.render(s.state, s.selectedCardId, s.speed, s.gridVisible, s.busy);
  const inst = s.selectedCardId
    ? s.state.player.hand.find((c) => c.instanceId === s.selectedCardId)
    : undefined;
  const valid = inst ? getValidTargets(s.state, 'player', inst, registry).map((u) => u.uid) : [];
  bus.emit('battle:highlightTargets', { validTargetUids: valid, selectedTargetUid: valid[0] ?? null });
}

function beginBattle(
  s: BattleSession,
  playerFrames: string[],
  aiTier: AiTier,
  registry: ContentRegistry,
  bus: EventBus<AppEvents>,
  titleOverlay: TitleOverlayHandle,
): void {
  s.battleSeq += 1;
  s.lastPlayerFrames = [...playerFrames];
  s.currentTier = aiTier;
  s.selectedCardId = null;
  s.busy = false;
  const seed = `battle:${s.battleSeq}:${aiTier}:${playerFrames.join('-')}`;
  const pTeam = playerFrames.map((f, i) => createCreatureFromFrame(`p_${i}`, f, registry));
  const eTeam = pickEnemyFrames(registry, playerFrames, seed).map((f, i) =>
    createCreatureFromFrame(`e_${i}`, f, registry),
  );
  s.state = createBattleState(pTeam, eTeam, registry, seed);
  titleOverlay.setVisible(false);
  s.teamSelect?.close();
  s.resultModal?.hide();
  s.hud?.setVisible(true);
  bus.emit('battle:stateSync', { state: s.state, aiTier });
  syncView(s, registry, bus);
}

function createHudCallbacks(
  s: BattleSession,
  registry: ContentRegistry,
  bus: EventBus<AppEvents>,
  quitToTitle: () => void,
) {
  return {
    onSelectCard(cardInstId: string) {
      if (s.busy) return;
      s.selectedCardId = cardInstId;
      syncView(s, registry, bus);
    },
    onPlayCardOnTarget(cardInstId: string, targetUid: string) {
      if (!s.state || s.busy) return;
      const next = queueCard(s.state, 'player', cardInstId, targetUid, registry);
      if (next === s.state) return;
      s.state = next;
      s.selectedCardId = null;
      bus.emit('battle:stateSync', { state: s.state, aiTier: s.currentTier });
      syncView(s, registry, bus);
    },
    onUndo() {
      if (!s.state || s.busy) return;
      s.state = undoLastQueued(s.state, 'player', registry);
      s.selectedCardId = null;
      bus.emit('battle:stateSync', { state: s.state, aiTier: s.currentTier });
      syncView(s, registry, bus);
    },
    onResolve() {
      if (!s.state || s.busy || s.state.phase !== 'planning') return;
      s.busy = true;
      s.selectedCardId = null;
      const prevState = s.state;
      const startLogIdx = prevState.log.length;
      const aiRng = deserializeRng(prevState.rngState);
      const withEnemy = applyAiTurn(prevState, 'enemy', s.currentTier, registry, aiRng);
      withEnemy.rngState = aiRng.serialize();
      s.state = resolveRound(withEnemy, registry);
      syncView(s, registry, bus);
      bus.emit('battle:animateLog', { fromState: prevState, toState: s.state, startLogIdx, speed: s.speed });
    },
    onCycleSpeed() {
      s.speed = s.speed === 1 ? 2 : s.speed === 2 ? 3 : 1;
      bus.emit('battle:setSpeed', { speed: s.speed });
      syncView(s, registry, bus);
    },
    onToggleGrid() {
      s.gridVisible = !s.gridVisible;
      bus.emit('battle:toggleGrid', { visible: s.gridVisible });
      syncView(s, registry, bus);
    },
    onQuit: quitToTitle,
  };
}

function wireBattleBus(
  s: BattleSession,
  registry: ContentRegistry,
  bus: EventBus<AppEvents>,
  titleOverlay: TitleOverlayHandle,
): void {
  bus.on('ui:openTeamSelect', () => {
    titleOverlay.setVisible(false);
    s.teamSelect?.open();
  });
  bus.on('ui:startBattle', (p) => beginBattle(s, p.playerFrames, p.aiTier, registry, bus, titleOverlay));
  bus.on('battle:unitClicked', (p) => {
    if (!s.state || !s.selectedCardId || s.busy) return;
    const inst = s.state.player.hand.find((c) => c.instanceId === s.selectedCardId);
    if (!inst) return;
    if (getValidTargets(s.state, 'player', inst, registry).some((u) => u.uid === p.uid)) {
      s.state = queueCard(s.state, 'player', s.selectedCardId, p.uid, registry);
      s.selectedCardId = null;
      bus.emit('battle:stateSync', { state: s.state, aiTier: s.currentTier });
      syncView(s, registry, bus);
    }
  });
  bus.on('battle:animationDone', () => {
    s.busy = false;
    syncView(s, registry, bus);
    if (s.state?.phase === 'ended' && s.state.winner) {
      const { winner, round } = s.state;
      void recordBattleResult(winner === 'player', () => titleOverlay.setContinueEnabled(true));
      s.resultModal?.show(winner, round, s.currentTier);
    }
  });
}

export function mountBattleFlow(options: {
  uiRoot: HTMLElement;
  strings: StringTable;
  registry: ContentRegistry;
  bus: EventBus<AppEvents>;
  titleOverlay: TitleOverlayHandle;
}): void {
  const { uiRoot, strings, registry, bus, titleOverlay } = options;
  const s: BattleSession = {
    state: null,
    lastPlayerFrames: [],
    currentTier: 'normal',
    speed: 1,
    gridVisible: true,
    selectedCardId: null,
    busy: false,
    battleSeq: 0,
  };

  const quitToTitle = (): void => {
    s.state = null;
    s.busy = false;
    s.hud?.setVisible(false);
    s.resultModal?.hide();
    s.teamSelect?.close();
    titleOverlay.setVisible(true);
    bus.emit('ui:quitToTitle', undefined);
  };

  s.hud = createBattleHud(strings, registry, createHudCallbacks(s, registry, bus, quitToTitle));
  s.resultModal = createBattleResultModal(strings, {
    onRetry: () => beginBattle(s, s.lastPlayerFrames, s.currentTier, registry, bus, titleOverlay),
    onSwitchTeam: () => {
      s.hud?.setVisible(false);
      s.teamSelect?.open();
    },
    onQuit: quitToTitle,
  });
  s.teamSelect = createTeamSelect(strings, registry, bus, quitToTitle);
  uiRoot.append(s.teamSelect.element, s.hud.element, s.resultModal.element);
  wireBattleBus(s, registry, bus, titleOverlay);
}
