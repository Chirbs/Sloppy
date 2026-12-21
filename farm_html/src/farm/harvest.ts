import { CROP_COLUMNS, CROP_ROWS, CROP_TOTAL, FIELD_SEED } from './data';

export const SAVE_KEY = 'golden-acres-field-v2';
export const SAVE_BYTES = Math.ceil(CROP_TOTAL / 8);

export function encodeHarvest(harvested: Set<number>) {
  const bytes = new Uint8Array(SAVE_BYTES);
  for (const index of harvested) {
    if (Number.isInteger(index) && index >= 0 && index < CROP_TOTAL) bytes[index >> 3] |= 1 << (index & 7);
  }
  let binary = '';
  for (const byte of bytes) binary += String.fromCharCode(byte);
  return JSON.stringify({ version: 2, seed: FIELD_SEED, columns: CROP_COLUMNS, rows: CROP_ROWS, tiles: btoa(binary) });
}

export function decodeHarvest(text: string) {
  const save = JSON.parse(text) as Record<string, unknown>;
  if (save.version !== 2 || save.seed !== FIELD_SEED || save.columns !== CROP_COLUMNS || save.rows !== CROP_ROWS || typeof save.tiles !== 'string') {
    throw new Error('Incompatible field save');
  }
  const binary = atob(save.tiles);
  if (binary.length !== SAVE_BYTES) throw new Error('Invalid harvest bitmap size');
  const harvested = new Set<number>();
  for (let i = 0; i < binary.length; i++) {
    const byte = binary.charCodeAt(i);
    for (let bit = 0; bit < 8; bit++) if (byte & (1 << bit)) harvested.add(i * 8 + bit);
  }
  return harvested;
}

export function restoreHarvest() {
  try {
    const save = localStorage.getItem(SAVE_KEY);
    if (save) return decodeHarvest(save);
  } catch { /* A missing or invalid save starts a fresh field. */ }
  return new Set<number>();
}

export function storeHarvest(harvested: Set<number>) {
  try {
    localStorage.setItem(SAVE_KEY, encodeHarvest(harvested));
    return true;
  } catch {
    return false;
  }
}