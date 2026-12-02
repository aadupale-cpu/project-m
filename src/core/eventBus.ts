import type { AiTier } from './battle/ai';
import type { BattleState } from './battle/state';

export interface AppSettingsPayload {
  reducedMotion: boolean;
  largeText: boolean;
}

export type BattleSpeed = 1 | 2 | 3;

export interface AppEvents {
  'scene:ready': { scene: string };
  'ui:newGame': undefined;
  'ui:continue': undefined;
  'ui:openSettings': undefined;
  'ui:settingsChanged': AppSettingsPayload;
  'ui:openTeamSelect': undefined;
  'ui:startBattle': { playerFrames: string[]; aiTier: AiTier };
  'ui:quitToTitle': undefined;
  'save:updated': { hasSave: boolean; savedAt: number };
  'pwa:updateAvailable': undefined;
  'battle:stateSync': { state: BattleState; aiTier: AiTier };
  'battle:animateLog': {
    fromState: BattleState;
    toState: BattleState;
    startLogIdx: number;
    speed: BattleSpeed;
  };
  'battle:animationDone': undefined;
  'battle:highlightTargets': {
    validTargetUids: string[];
    selectedTargetUid: string | null;
  };
  'battle:toggleGrid': { visible: boolean };
  'battle:setSpeed': { speed: BattleSpeed };
  'battle:unitClicked': { uid: string };
  [key: string]: unknown;
}

type Handler<T> = (payload: T) => void;

export interface EventBus<Events extends Record<string, unknown>> {
  on<K extends keyof Events>(event: K, handler: Handler<Events[K]>): () => void;
  off<K extends keyof Events>(event: K, handler: Handler<Events[K]>): void;
  emit<K extends keyof Events>(event: K, payload: Events[K]): void;
}

export function createEventBus<
  Events extends Record<string, unknown>,
>(): EventBus<Events> {
  const listeners = new Map<keyof Events, Set<Handler<unknown>>>();

  function on<K extends keyof Events>(
    event: K,
    handler: Handler<Events[K]>,
  ): () => void {
    let set = listeners.get(event);
    if (!set) {
      set = new Set();
      listeners.set(event, set);
    }
    set.add(handler as Handler<unknown>);
    return () => off(event, handler);
  }

  function off<K extends keyof Events>(
    event: K,
    handler: Handler<Events[K]>,
  ): void {
    listeners.get(event)?.delete(handler as Handler<unknown>);
  }

  function emit<K extends keyof Events>(event: K, payload: Events[K]): void {
    const set = listeners.get(event);
    if (!set) return;
    for (const handler of [...set]) {
      handler(payload);
    }
  }

  return { on, off, emit };
}
