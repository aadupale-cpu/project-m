export interface AppSettingsPayload {
  reducedMotion: boolean;
  largeText: boolean;
}

export interface AppEvents {
  'scene:ready': { scene: string };
  'ui:newGame': undefined;
  'ui:continue': undefined;
  'ui:openSettings': undefined;
  'ui:settingsChanged': AppSettingsPayload;
  'save:updated': { hasSave: boolean; savedAt: number };
  'pwa:updateAvailable': undefined;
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
