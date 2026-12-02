import Phaser from 'phaser';
import { registerSlicedCreatureSheet } from '../animation/sheetImporter';
import type { ContentRegistry } from '../core/contentLoader';
import type { CreatureInstance } from '../core/types';
import { assembleCreatureStrip, renderPoseFrame } from '../creatures/assembler';
import {
  CLASS_PALETTE_LUTS,
  type ElementalLut,
  type IsoFacing,
  type NeoPixelPose,
} from '../creatures/schema';
import { gridToCanvas, type PixelGrid } from './pixelDraw';

export type CreaturePose = NeoPixelPose;

export interface CreatureTextureBundle {
  readonly sheetKey: string;
  readonly normalKey: string;
  readonly lut: ElementalLut;
  readonly facing: IsoFacing;
  readonly frames: Record<NeoPixelPose, string>;
  readonly isHdSheet: boolean;
}

export function getGenomeSignature(creature: CreatureInstance): string {
  const p = creature.genome.parts;
  return [
    creature.genome.frameId,
    p.crest,
    p.eyes,
    p.maw,
    p.mantle,
    p.limbs,
    p.tail,
  ].join('|');
}

export function renderCreatureGrid(
  creature: CreatureInstance,
  registry: ContentRegistry,
  pose: CreaturePose,
  facing: IsoFacing = 'front-left',
): PixelGrid {
  return renderPoseFrame(creature, registry, pose, facing).grid;
}

export function ensureCreatureTextures(
  scene: Phaser.Scene,
  creature: CreatureInstance,
  registry: ContentRegistry,
  facing: IsoFacing = 'front-left',
): CreatureTextureBundle {
  const frameDef = registry.framesById.get(creature.genome.frameId);
  const lut = CLASS_PALETTE_LUTS[frameDef?.class ?? 'tide'];
  const hdKey = `hd_sheet_${creature.genome.frameId}`;

  if (scene.textures.exists(hdKey)) {
    return {
      sheetKey: hdKey,
      normalKey: '',
      lut,
      facing,
      frames: { idle: 'idle', ready: 'ready', attack: 'attack', cast: 'cast' },
      isHdSheet: true,
    };
  }

  const sig = `${getGenomeSignature(creature)}:${facing}`;
  const sheetKey = `creature:sheet:${sig}`;
  const normalKey = `creature:normal:${sig}`;
  const assembled = assembleCreatureStrip(creature, registry, facing, 64);

  const sliced = registerSlicedCreatureSheet(
    scene,
    sheetKey,
    assembled.colorCanvas,
    normalKey,
    assembled.normalCanvas,
  );

  return {
    sheetKey: sliced.sheetKey,
    normalKey: sliced.normalKey,
    lut: assembled.lut,
    facing,
    frames: sliced.frames,
    isHdSheet: false,
  };
}

export function renderCreaturePortraitUrl(
  creature: CreatureInstance,
  registry: ContentRegistry,
): string {
  const grid = renderPoseFrame(creature, registry, 'ready', 'front-left').grid;
  return gridToCanvas(grid).toDataURL();
}
