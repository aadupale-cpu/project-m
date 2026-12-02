import classesJson from './classes.json';
import statusesJson from './statuses.json';
import cardsJson from './cards.json';
import passivesJson from './passives.json';
import partsJson from './parts.json';
import framesJson from './frames.json';
import {
  buildContentRegistry,
  type ClassTable,
  type ContentRegistry,
  type StatusDef,
} from '../../core/contentLoader';
import type { CardDef, FrameDef, PartDef, PassiveDef } from '../../core/types';

export function loadStarterRegistry(): ContentRegistry {
  return buildContentRegistry({
    classes: classesJson as ClassTable,
    statuses: statusesJson as StatusDef[],
    cards: cardsJson as CardDef[],
    passives: passivesJson as PassiveDef[],
    parts: partsJson as PartDef[],
    frames: framesJson as FrameDef[],
  });
}
