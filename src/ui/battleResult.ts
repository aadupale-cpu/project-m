import type { AiTier } from '../core/battle/ai';
import type { TeamSide } from '../core/battle/state';
import { formatString, getString, type StringTable } from '../core/strings';

export interface BattleResultHandle {
  element: HTMLElement;
  show(winner: TeamSide, rounds: number, aiTier: AiTier): void;
  hide(): void;
}

export interface BattleResultActions {
  onRetry(): void;
  onSwitchTeam(): void;
  onQuit(): void;
}

export function createBattleResultModal(
  strings: StringTable,
  actions: BattleResultActions,
): BattleResultHandle {
  const backdrop = document.createElement('div');
  backdrop.className = 'modal-backdrop';
  backdrop.hidden = true;
  backdrop.dataset.testid = 'battle-result';

  const card = document.createElement('div');
  card.className = 'modal-card';
  card.setAttribute('role', 'dialog');
  card.setAttribute('aria-modal', 'true');

  const title = document.createElement('h2');
  title.dataset.testid = 'result-title';

  const summary = document.createElement('p');
  summary.className = 'status-note';
  summary.dataset.testid = 'result-summary';

  const makeAction = (labelKey: string, className: string, testId: string, fn: () => void): HTMLButtonElement => {
    const b = document.createElement('button');
    b.type = 'button';
    b.className = className;
    b.textContent = getString(strings, labelKey);
    b.dataset.testid = testId;
    b.addEventListener('click', () => {
      backdrop.hidden = true;
      fn();
    });
    return b;
  };

  const retryBtn = makeAction('result.retry', 'btn btn-primary', 'btn-retry', actions.onRetry);
  const switchBtn = makeAction('result.switchTeam', 'btn btn-secondary', 'btn-switch-team', actions.onSwitchTeam);
  const quitBtn = makeAction('result.quitTitle', 'btn', 'btn-result-quit', actions.onQuit);

  card.append(title, summary, retryBtn, switchBtn, quitBtn);
  backdrop.append(card);

  return {
    element: backdrop,
    show(winner: TeamSide, rounds: number, aiTier: AiTier) {
      title.textContent = getString(
        strings,
        winner === 'player' ? 'result.victory' : 'result.defeat',
      );
      summary.textContent = formatString(getString(strings, 'result.summary'), {
        rounds,
        tier: getString(strings, `team.${aiTier}`),
      });
      backdrop.hidden = false;
    },
    hide() {
      backdrop.hidden = true;
    },
  };
}
