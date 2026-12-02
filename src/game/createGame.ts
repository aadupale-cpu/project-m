import Phaser from 'phaser';
import type { AppEvents, EventBus } from '../core/eventBus';
import { BootScene } from './BootScene';
import { TitleScene } from './TitleScene';

export function createGame(
  parent: HTMLElement,
  bus: EventBus<AppEvents>,
  initialReducedMotion: boolean,
): Phaser.Game {
  const titleScene = new TitleScene(bus, initialReducedMotion);
  return new Phaser.Game({
    type: Phaser.AUTO,
    parent,
    width: parent.clientWidth || 390,
    height: parent.clientHeight || 844,
    backgroundColor: '#d9efe2',
    antialias: true,
    scale: {
      mode: Phaser.Scale.RESIZE,
      autoCenter: Phaser.Scale.CENTER_BOTH,
    },
    scene: [BootScene, titleScene],
  });
}
