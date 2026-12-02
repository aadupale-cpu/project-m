import Phaser from 'phaser';

const TILE_PROP_COUNT = 8;

export class BootScene extends Phaser.Scene {
  constructor() {
    super({ key: 'BootScene' });
  }

  preload(): void {
    for (let i = 0; i < TILE_PROP_COUNT; i++) {
      const id = `sprite_${String(i).padStart(2, '0')}`;
      this.load.image(`tile_prop_${i}`, `/assets/processed/tiles/${id}.png`);
    }
  }

  create(): void {
    for (let i = 0; i < TILE_PROP_COUNT; i++) {
      const tex = this.textures.get(`tile_prop_${i}`);
      tex?.setFilter(Phaser.Textures.FilterMode.NEAREST);
    }
    this.scene.start('TitleScene');
  }
}
