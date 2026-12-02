import { isoToScreen, type IsoConfig, type TileCoord } from './isoMath';

export interface SpringState {
  scaleOffsetX: number;
  scaleOffsetY: number;
  velX: number;
  velY: number;
}

export interface ProjectedShadow {
  readonly x: number;
  readonly y: number;
  readonly scaleX: number;
  readonly scaleY: number;
  readonly alpha: number;
}

const SPRING_STIFFNESS = 180;
const SPRING_DAMPING = 14;

export function createSpringState(): SpringState {
  return { scaleOffsetX: 0, scaleOffsetY: 0, velX: 0, velY: 0 };
}

export function impulseSpring(state: SpringState, vx: number, vy: number): void {
  state.velX += vx;
  state.velY += vy;
}

export function stepSpring(
  state: SpringState,
  dtSec: number,
): { scaleX: number; scaleY: number } {
  const dt = Math.max(0, Math.min(0.05, dtSec));
  const ax = -SPRING_STIFFNESS * state.scaleOffsetX - SPRING_DAMPING * state.velX;
  const ay = -SPRING_STIFFNESS * state.scaleOffsetY - SPRING_DAMPING * state.velY;
  state.velX += ax * dt;
  state.velY += ay * dt;
  state.scaleOffsetX += state.velX * dt;
  state.scaleOffsetY += state.velY * dt;
  return {
    scaleX: Math.max(0.72, Math.min(1.32, 1 + state.scaleOffsetX)),
    scaleY: Math.max(0.72, Math.min(1.32, 1 + state.scaleOffsetY)),
  };
}

export function projectGroundShadow(
  coord: TileCoord,
  hopZ: number,
  cfg: IsoConfig,
): ProjectedShadow {
  const base = isoToScreen(coord.gx, coord.gy, coord.elev, cfg);
  const clampedHop = Math.max(0, hopZ);
  // Top-left sun projects grounded shadows gently toward bottom-right across tiles/steps.
  const shiftX = clampedHop * 0.28 + coord.elev * 2;
  const shiftY = clampedHop * 0.14 + 4;
  const shrink = Math.max(0.42, 1 - clampedHop * 0.015);
  return {
    x: base.x + shiftX,
    y: base.y + shiftY,
    scaleX: shrink,
    scaleY: shrink,
    alpha: Math.max(0.18, 0.5 * shrink),
  };
}
