import { describe, expect, it, vi } from 'vitest';
import { createEventBus, type AppEvents } from '../../src/core/eventBus';

describe('eventBus', () => {
  it('subscribes, emits, and unsubscribes handlers', () => {
    const bus = createEventBus<AppEvents>();
    const handler = vi.fn();

    const unsub = bus.on('scene:ready', handler);
    bus.emit('scene:ready', { scene: 'TitleScene' });
    expect(handler).toHaveBeenCalledTimes(1);
    expect(handler).toHaveBeenCalledWith({ scene: 'TitleScene' });

    unsub();
    bus.emit('scene:ready', { scene: 'WorldScene' });
    expect(handler).toHaveBeenCalledTimes(1);
  });

  it('supports off() and multiple listeners', () => {
    const bus = createEventBus<AppEvents>();
    const a = vi.fn();
    const b = vi.fn();

    bus.on('ui:newGame', a);
    bus.on('ui:newGame', b);
    bus.off('ui:newGame', a);
    bus.emit('ui:newGame', undefined);

    expect(a).not.toHaveBeenCalled();
    expect(b).toHaveBeenCalledTimes(1);
  });
});
