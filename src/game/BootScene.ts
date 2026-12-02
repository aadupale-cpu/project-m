import Phaser from 'phaser';
import { computeHorizontalSliceFrames } from '../animation/sliceMath';
import { registerHD2DPipeline } from '../rendering/litSpritePipeline';
import { ARENA_TEXTURE_KEY } from './arenaBackdrop';

const TILE_PROP_COUNT = 8;
const STARTER_FRAME_IDS = [
  'frame_tide',
  'frame_ember',
  'frame_bloom',
  'frame_gale',
  'frame_stone',
  'frame_umbra',
] as const;

export class BootScene extends Phaser.Scene {
  constructor() {
    super({ key: 'BootScene' });
  }

  preload(): void {
    this.load.image(ARENA_TEXTURE_KEY, '/assets/processed/arenas/verdant_ruin_arena.jpg');
    for (const id of STARTER_FRAME_IDS) {
      this.load.image(`hd_sheet_${id}`, `/assets/processed/creatures/${id}.png`);
    }
    for (let i = 0; i < TILE_PROP_COUNT; i++) {
      const id = `sprite_${String(i).padStart(2, '0')}`;
      this.load.image(`tile_prop_${i}`, `/assets/processed/tiles/${id}.png`);
    }
  }

  create(): void {
    registerHD2DPipeline(this.game);
    for (const id of STARTER_FRAME_IDS) {
      const key = `hd_sheet_${id}`;
      if (!this.textures.exists(key)) continue;
      const tex = this.textures.get(key);
      tex.setFilter(Phaser.Textures.FilterMode.NEAREST);
      const src = tex.getSourceImage();
      const w = src && 'width' in src ? Number(src.width) : 512;
      const h = src && 'height' in src ? Number(src.height) : 128;
      for (const rect of computeHorizontalSliceFrames(w, h, 4)) {
        tex.add(rect.pose, 0, rect.x, rect.y, rect.width, rect.height);
      }
    }
    for (let i = 0; i < TILE_PROP_COUNT; i++) {
      const tex = this.textures.get(`tile_prop_${i}`);
      tex?.setFilter(Phaser.Textures.FilterMode.NEAREST);
    }
    this.scene.start('TitleScene');
  }
}
