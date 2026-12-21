export const FIELD_SEED = 20260814;
export const CROP_COLUMNS = 256;
export const CROP_ROWS = 256;
export const CROP_TOTAL = CROP_COLUMNS * CROP_ROWS;
export const TILE_SIZE = 2;
export const PLANTS_PER_TILE_SIDE = 8;
export const STALKS_PER_TILE = PLANTS_PER_TILE_SIDE ** 2;
export const WHEAT_TOTAL = CROP_TOTAL * STALKS_PER_TILE;
export const PLANT_SPACING = TILE_SIZE / PLANTS_PER_TILE_SIDE;
export const PLANT_COLUMNS = CROP_COLUMNS * PLANTS_PER_TILE_SIDE;
export const FIELD_WIDTH = CROP_COLUMNS * TILE_SIZE;
export const FIELD_BACK = 3.0;
export const FIELD_FRONT = FIELD_BACK + CROP_ROWS * TILE_SIZE;
export const FIELD_LEFT = -18.75;
export const FIELD_EDGE_SHIFT = 34.3;
export const FIELD_BEND_LENGTH = 30;
export const FIELD_BEND_POWER = 1.05;
export const FIELD_RIGHT = FIELD_LEFT + FIELD_EDGE_SHIFT + FIELD_WIDTH;
export const FIELD_HECTARES = (FIELD_WIDTH * (FIELD_FRONT - FIELD_BACK)) / 10000;
export const CHUNK_SIZE = 8;
export const CHUNK_COLUMNS = FIELD_WIDTH / CHUNK_SIZE;
export type FieldQuality = 'auto' | 'low' | 'high';
export type FieldStats = { chunks: number; instances: number; cached: number; budget: number; quality: 'low' | 'high' };

export const formatNumber = (n: number) => new Intl.NumberFormat('ru-RU').format(n);

export function fieldLeft(z: number) {
  return FIELD_LEFT + FIELD_EDGE_SHIFT * Math.pow(Math.max(0, Math.min(1, (z - FIELD_BACK) / FIELD_BEND_LENGTH)), FIELD_BEND_POWER);
}

export function fieldRight(z: number) {
  return fieldLeft(z) + FIELD_WIDTH;
}

export function fieldPoint(u: number, v: number): [number, number] {
  const z = FIELD_BACK + v * (FIELD_FRONT - FIELD_BACK);
  return [fieldLeft(z) + u * FIELD_WIDTH, z];
}

export function cropAt(x: number, z: number) {
  const left = fieldLeft(z);
  if (!Number.isFinite(x) || !Number.isFinite(z) || z < FIELD_BACK || z >= FIELD_FRONT || x < left || x >= fieldRight(z)) return -1;
  return Math.floor((z - FIELD_BACK) / TILE_SIZE) * CROP_COLUMNS + Math.floor((x - left) / TILE_SIZE);
}

export function cropCenter(index: number): [number, number] {
  const z = FIELD_BACK + ((Math.floor(index / CROP_COLUMNS) + 0.5) / CROP_ROWS) * (FIELD_FRONT - FIELD_BACK);
  const left = fieldLeft(z);
  return [left + ((index % CROP_COLUMNS) + 0.5) * TILE_SIZE, z];
}

export function plantNoise(index: number, salt = 0) {
  let n = Math.imul(index + FIELD_SEED + salt, 1664525) + 1013904223;
  n = Math.imul(n ^ (n >>> 16), 2246822519);
  return ((n ^ (n >>> 13)) >>> 0) / 4294967296;
}

export function plantPosition(column: number, row: number): [number, number] {
  const index = row * PLANT_COLUMNS + column;
  const z = FIELD_BACK + (row + 0.17 + plantNoise(index, 19) * 0.66) * PLANT_SPACING;
  return [fieldLeft(z) + (column + 0.17 + plantNoise(index, 73) * 0.66) * PLANT_SPACING, z];
}

export function nextCrop(harvested: Set<number>, x: number, z: number) {
  const row = Math.max(0, Math.min(CROP_ROWS - 1, Math.floor((z - FIELD_BACK) / TILE_SIZE)));
  const column = Math.max(0, Math.min(CROP_COLUMNS - 1, Math.floor((x - fieldLeft(z)) / TILE_SIZE)));
  const start = row * CROP_COLUMNS + column;
  for (let i = 0; i < CROP_TOTAL; i++) {
    const candidate = (start + i) % CROP_TOTAL;
    if (!harvested.has(candidate)) return candidate;
  }
  return -1;
}

export const FARM = {
  house: { name: 'Фермерский дом', kind: 'УСАДЬБА', x: -12.8, z: -11.4, description: 'Сердце Golden Acres. С крыльца видны поля, а в окнах горит теплый свет. Его можно включить и выключить.', action: 'Выключить свет', alternate: 'Включить свет' },
  windmill: { name: 'Ветряная мельница', kind: 'ВОДЯНОЙ НАСОС', x: -2.65, z: -12.5, description: 'Старый ветронасос снабжает ферму водой. Остановите колесо или позвольте ветру снова его вращать.', action: 'Остановить колесо', alternate: 'Запустить колесо' },
  barn: { name: 'Красный амбар', kind: 'ХОЗЯЙСТВО', x: 7.65, z: -10.7, description: 'Красные сосновые доски, инструменты и запас сена. Откройте двери, чтобы заглянуть внутрь.', action: 'Открыть двери', alternate: 'Закрыть двери' },
  silo: { name: 'Зернохранилище', kind: 'УРОЖАЙ', x: 14.45, z: -13.55, description: 'Здесь учитывается весь собранный урожай. Один участок содержит 64 колоса. Повторно собрать его нельзя.', action: 'Проверить запас' },
  tractor: { name: 'Трактор', kind: 'ТЕХНИКА', x: 14.8, z: -3.95, description: 'Заведите зеленый трактор: он медленно проедет по двору. Пока это демонстрационная поездка, без управления и автоматической жатвы.', action: 'Завести трактор', alternate: 'Остановить трактор' },
  orchard: { name: 'Старый сад', kind: 'САД', x: -17.35, z: 1.15, description: 'Тень, тишина и спелые яблоки. Слегка потрясите дерево и посмотрите, что упадет с веток.', action: 'Потрясти дерево' },
  hay: { name: 'Тюки сена', kind: 'ЗАПАСЫ', x: 17.2, z: -7.6, description: 'Свежие тюки сохнут на вечернем солнце. Перекатите один из них, чтобы увидеть спираль соломы.', action: 'Перекатить тюк' },
  gate: { name: 'Калитка', kind: 'ПАСТБИЩЕ', x: -13.2, z: -5.95, description: 'Деревянная калитка между усадьбой и пастбищем. Ее можно открыть и закрыть.', action: 'Открыть калитку', alternate: 'Закрыть калитку' },
  trough: { name: 'Поилка', kind: 'ПАСТБИЩЕ', x: -7.75, z: -6.25, description: 'Чистая вода от ветронасоса. Коснитесь поверхности, чтобы пустить круги по воде.', action: 'Плеснуть воду' },
  shed: { name: 'Мастерская', kind: 'ИНСТРУМЕНТЫ', x: 23.1, z: -9.95, description: 'Небольшая мастерская на краю двора. Зажгите фонарь у входа.', action: 'Зажечь фонарь', alternate: 'Погасить фонарь' },
  balloon: { name: 'Воздушный шар', kind: 'ДОЛИНА', x: 27.6, z: -48.1, description: 'Вечерний шар парит над долиной. Помашите ему: он поднимется на воздушном потоке.', action: 'Помахать шару' },
  wheat: { name: 'Пшеничное поле', kind: '26,2 ГЕКТАРА', x: 4.5, z: 9.3, description: '4 194 304 процедурных колоса на 65 536 участках. Клик собирает участок 2 × 2 м, то есть 64 колоса. Откройте карту всего поля, чтобы отправиться дальше.', action: 'Собрать 64 колоса' },
} as const;

export type LandmarkId = keyof typeof FARM;
export const LANDMARKS = Object.keys(FARM) as LandmarkId[];
export const MARKERS = ['house', 'windmill', 'barn', 'wheat'] as const;
export type MarkerId = (typeof MARKERS)[number];
export type Hit = { id: LandmarkId; crop?: number };
export type ViewState = { x: number; z: number; heading: number; altitude?: number };

export function random(seed: number) {
  return () => {
    seed = (seed * 1664525 + 1013904223) >>> 0;
    return seed / 4294967296;
  };
}