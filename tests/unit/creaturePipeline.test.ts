import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { computeHorizontalSliceFrames } from '../../src/animation/sliceMath';
import { createCreatureFromFrame } from '../../src/core/genome';
import { bakeNormalMap, renderPoseFrame } from '../../src/creatures/assembler';
import {
  CLASS_PALETTE_LUTS,
  FACING_Z_ORDER,
  applyPaletteLut,
} from '../../src/creatures/schema';
import { loadStarterRegistry } from '../../src/data/combat/bundle';
import { createPixelGrid, setPixel } from '../../src/game/pixelDraw';
import {
  createSpringState,
  impulseSpring,
  projectGroundShadow,
  stepSpring,
} from '../../src/rendering/springPhysics';

describe('2.5D NeoPixel creature pipeline', () => {
  const registry = loadStarterRegistry();

  it('orders front vs back facing z-layers distinctly', () => {
    const front = FACING_Z_ORDER['front-left'];
    const back = FACING_Z_ORDER['back-left'];
    expect(front.indexOf('tail')).toBeLessThan(front.indexOf('base_body'));
    expect(front.indexOf('eyes')).toBeGreaterThan(front.indexOf('base_body'));
    expect(back.indexOf('tail')).toBeGreaterThan(back.indexOf('base_body'));
    expect(back.indexOf('eyes')).toBeLessThan(back.indexOf('base_body'));
  });

  it('applies elemental palette LUT without altering dark outlines or bright speculars', () => {
    const grid = createPixelGrid(16);
    setPixel(grid, 2, 2, [20, 20, 28]); // dark outline (luma < 0.16)
    setPixel(grid, 4, 4, [252, 250, 248]); // bright specular (luma > 0.90)
    setPixel(grid, 6, 6, [120, 128, 124]); // midtone to be recolored

    applyPaletteLut(grid, CLASS_PALETTE_LUTS.ember);

    const outlineIdx = (2 * 16 + 2) * 4;
    const specIdx = (4 * 16 + 4) * 4;
    const midIdx = (6 * 16 + 6) * 4;
    expect([grid.data[outlineIdx], grid.data[outlineIdx + 1], grid.data[outlineIdx + 2]]).toEqual([20, 20, 28]);
    expect([grid.data[specIdx], grid.data[specIdx + 1], grid.data[specIdx + 2]]).toEqual([252, 250, 248]);
    expect(grid.data[midIdx]).toBeGreaterThan(grid.data[midIdx + 2] ?? 0);
  });

  it('renders poses and bakes valid tangent-space normal maps preserving alpha', () => {
    const creature = createCreatureFromFrame('c1', 'frame_tide', registry);
    const { grid } = renderPoseFrame(creature, registry, 'attack', 'front-left');
    const normals = bakeNormalMap(grid);

    let opaqueCount = 0;
    for (let i = 0; i < grid.data.length; i += 4) {
      expect(normals.data[i + 3]).toBe(grid.data[i + 3]);
      if ((grid.data[i + 3] ?? 0) > 0) {
        opaqueCount++;
        expect(normals.data[i + 2]).toBeGreaterThan(128); // +Z outward normal
      }
    }
    expect(opaqueCount).toBeGreaterThan(250);
  });

  it('slices 4-column horizontal NeoPixel strips cleanly', () => {
    const hd = computeHorizontalSliceFrames(512, 128, 4);
    expect(hd).toHaveLength(4);
    expect(hd[0]).toEqual({ index: 0, pose: 'idle', x: 0, y: 0, width: 128, height: 128 });
    expect(hd[3]).toEqual({ index: 3, pose: 'cast', x: 384, y: 0, width: 128, height: 128 });

    const proc = computeHorizontalSliceFrames(256, 64, 4);
    expect(proc[1]).toEqual({ index: 1, pose: 'ready', x: 64, y: 0, width: 64, height: 64 });
  });

  it('converges damped spring physics and shifts projected ground shadows during hops', () => {
    const spring = createSpringState();
    impulseSpring(spring, 1.4, -1.2);
    let last = { scaleX: 1, scaleY: 1 };
    for (let i = 0; i < 60; i++) {
      last = stepSpring(spring, 0.016);
    }
    expect(last.scaleX).toBeGreaterThan(0.95);
    expect(last.scaleX).toBeLessThan(1.05);

    const cfg = { cols: 7, rows: 5, tileW: 64, tileH: 32, elevStep: 11, originX: 320, originY: 200 };
    const grounded = projectGroundShadow({ gx: 2, gy: 2, elev: 0 }, 0, cfg);
    const airborne = projectGroundShadow({ gx: 2, gy: 2, elev: 1 }, 18, cfg);
    expect(airborne.x).toBeGreaterThan(grounded.x);
    expect(airborne.scaleX).toBeLessThan(grounded.scaleX);
    expect(airborne.alpha).toBeLessThan(grounded.alpha);
  });

  it('generates a complete zero-IP-violation redesign manifest', () => {
    const raw = fs.readFileSync(path.resolve('assets/prompts/creature_redesign_manifest.json'), 'utf8');
    const manifest = JSON.parse(raw) as {
      canonVersion: number;
      targetSpecs: { sheetResolution: { width: number; height: number }; normalMapBaking: { enabled: boolean } };
      creatures: unknown[];
      modularParts: unknown[];
    };
    expect(manifest.canonVersion).toBe(4);
    expect(manifest.targetSpecs.sheetResolution).toEqual({ width: 512, height: 128 });
    expect(manifest.targetSpecs.normalMapBaking.enabled).toBe(true);
    expect(manifest.creatures).toHaveLength(6);
    expect(manifest.modularParts).toHaveLength(36);
    expect(raw.toLowerCase()).not.toContain('axie');
    expect(raw.toLowerCase()).not.toContain('convallaria');
    expect(raw.toLowerCase()).not.toContain('trench crusade');
  });
});
