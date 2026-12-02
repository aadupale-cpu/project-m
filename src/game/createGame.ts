import Phaser from 'phaser';
import type { AppEvents, EventBus } from '../core/eventBus';
import { registerHD2DPipeline } from '../rendering/litSpritePipeline';
import { BattleScene } from './BattleScene';
import { BootScene } from './BootScene';
import { TitleScene } from './TitleScene';

export function createGame(
  parent: HTMLElement,
  bus: EventBus<AppEvents>,
  initialReducedMotion: boolean,
): Phaser.Game {
  const titleScene = new TitleScene(bus, initialReducedMotion);
  const battleScene = new BattleScene(bus, initialReducedMotion);

  const game = new Phaser.Game({
    type: Phaser.AUTO,
    parent,
    width: parent.clientWidth || 390,
    height: parent.clientHeight || 844,
    backgroundColor: '#1e2229',
    pixelArt: true,
    roundPixels: true,
    antialias: false,
    scale: {
      mode: Phaser.Scale.RESIZE,
      autoCenter: Phaser.Scale.CENTER_BOTH,
    },
    scene: [BootScene, titleScene, battleScene],
  });

  game.events.once(Phaser.Core.Events.READY, () => {
    registerHD2DPipeline(game);
  });
  return game;
}
