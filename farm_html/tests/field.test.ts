import assert from 'node:assert/strict';
import {
  CHUNK_COLUMNS, CROP_COLUMNS, CROP_ROWS, CROP_TOTAL, cropAt, cropCenter,
  FIELD_BACK, FIELD_FRONT, FIELD_HECTARES, FIELD_SEED, fieldLeft, fieldRight,
  nextCrop, PLANT_COLUMNS, PLANTS_PER_TILE_SIDE, plantPosition, STALKS_PER_TILE, WHEAT_TOTAL,
} from '../src/farm/data';
import { decodeHarvest, encodeHarvest, SAVE_BYTES } from '../src/farm/harvest';

assert.equal(WHEAT_TOTAL, 4_194_304);
assert.equal(CROP_TOTAL, 65_536);
assert.equal(CHUNK_COLUMNS ** 2, 4096);
assert.equal(FIELD_HECTARES, 26.2144);
assert.equal(SAVE_BYTES, 8192);

for (let index = 0; index < CROP_TOTAL; index++) {
  assert.equal(cropAt(...cropCenter(index)), index, `Tile ${index} must round-trip`);
}
assert.equal(cropAt(fieldLeft(FIELD_BACK), FIELD_BACK), 0);
assert.equal(cropAt(fieldLeft(FIELD_BACK) - .001, FIELD_BACK), -1);
assert.equal(cropAt(fieldRight(FIELD_BACK), FIELD_BACK), -1);
assert.equal(cropAt(100, FIELD_FRONT), -1);
assert.equal(cropAt(NaN, 5), -1);
assert.equal(cropAt(Infinity, 5), -1);
console.log('PASS: all 65,536 tile centers, dimensions, and field boundaries');

const plantsPerTile = new Uint16Array(CROP_TOTAL);
console.time('Verify all 4,194,304 plants');
for (let row = 0; row < CROP_ROWS * PLANTS_PER_TILE_SIDE; row++) {
  for (let column = 0; column < PLANT_COLUMNS; column++) {
    const at = plantPosition(column, row);
    const tile = cropAt(...at);
    const expected = Math.floor(row / PLANTS_PER_TILE_SIDE) * CROP_COLUMNS + Math.floor(column / PLANTS_PER_TILE_SIDE);
    if (tile !== expected) throw new Error(`Plant ${column},${row} is assigned to ${tile}, expected ${expected}`);
    plantsPerTile[tile]++;
  }
}
for (const count of plantsPerTile) assert.equal(count, STALKS_PER_TILE);
console.timeEnd('Verify all 4,194,304 plants');
assert.deepEqual(plantPosition(100, 299), plantPosition(100, 299));
console.log('PASS: every procedural plant is inside its tile; exactly 64 plants per tile');

for (const input of [new Set<number>(), new Set([0, 7, 8, 177, CROP_TOTAL - 1]), new Set(Array.from({ length: CROP_TOTAL }, (_, i) => i))]) {
  const text = encodeHarvest(input);
  const decoded = decodeHarvest(text);
  assert.equal(decoded.size, input.size);
  for (const index of input) assert.ok(decoded.has(index));
  assert.ok(text.length < 11_100, `Save grew to ${text.length} characters`);
}
const partial = new Set([0, 17, 255, 256, 65535]);
const payload = JSON.parse(encodeHarvest(partial));
assert.throws(() => decodeHarvest(JSON.stringify({ ...payload, version: 1 })));
assert.throws(() => decodeHarvest(JSON.stringify({ ...payload, seed: FIELD_SEED + 1 })));
assert.throws(() => decodeHarvest(JSON.stringify({ ...payload, columns: 1 })));
assert.throws(() => decodeHarvest(JSON.stringify({ ...payload, tiles: 'bad#base64' })));
assert.throws(() => decodeHarvest(JSON.stringify({ ...payload, tiles: btoa('short') })));
assert.throws(() => decodeHarvest('null'));
assert.equal(decodeHarvest(encodeHarvest(new Set([-1, NaN, CROP_TOTAL, .25, 1]))).size, 1);
const first = nextCrop(new Set(), ...cropCenter(415));
assert.equal(first, 415);
assert.equal(nextCrop(new Set([415]), ...cropCenter(415)), 416);
assert.equal(nextCrop(new Set(Array.from({ length: CROP_TOTAL }, (_, i) => i)), 5, 5), -1);
console.log('PASS: compact save round-trips, corruption rejection, and next-tile selection');