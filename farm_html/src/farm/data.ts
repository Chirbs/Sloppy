export const CROP_COLUMNS = 6;
export const CROP_ROWS = 4;
export const CROP_TOTAL = CROP_COLUMNS * CROP_ROWS;
export const FIELD_BACK = 3.0;
export const FIELD_FRONT = 33;
export const FIELD_RIGHT = 23.4;

export function fieldLeft(z: number) {
  return -18.75 + 34.3 * Math.pow(Math.max(0, (z - FIELD_BACK) / (FIELD_FRONT - FIELD_BACK)), 1.05);
}

export function cropAt(x: number, z: number) {
  const left = fieldLeft(z);
  if (z < FIELD_BACK || z >= FIELD_FRONT || x < left || x >= FIELD_RIGHT) return -1;
  return Math.floor(((z - FIELD_BACK) / (FIELD_FRONT - FIELD_BACK)) * CROP_ROWS) * CROP_COLUMNS
    + Math.floor(((x - left) / (FIELD_RIGHT - left)) * CROP_COLUMNS);
}

export function cropCenter(index: number): [number, number] {
  const z = FIELD_BACK + ((Math.floor(index / CROP_COLUMNS) + 0.5) / CROP_ROWS) * (FIELD_FRONT - FIELD_BACK);
  const left = fieldLeft(z);
  return [left + (((index % CROP_COLUMNS) + 0.5) / CROP_COLUMNS) * (FIELD_RIGHT - left), z];
}

export const FARM = {
  house: { name: 'Farmhouse', kind: 'HOMESTEAD', x: -12.8, z: -11.4, description: 'The heart of Golden Acres. The porch looks out over the fields, and the windows are warm when the sun goes down.', action: 'Turn off the lights', alternate: 'Turn on the lights' },
  windmill: { name: 'Windmill', kind: 'FARM LANDMARK', x: -2.65, z: -12.5, description: 'This old wind pump has kept water flowing on the farm for generations. On a breezy day, the wheel hardly rests.', action: 'Stop the wheel', alternate: 'Start the wheel' },
  barn: { name: 'Red Barn', kind: 'FARM LANDMARK', x: 7.65, z: -10.7, description: 'Built from red-painted pine, the barn keeps the tools dry and the hay sweet. Open the doors to peek inside.', action: 'Open the doors', alternate: 'Close the doors' },
  silo: { name: 'Grain Silo', kind: 'GRAIN STORAGE', x: 14.45, z: -13.55, description: 'The tall, ribbed silo keeps the wheat dry. Your harvested sheaves are counted here as you work.', action: 'Check the grain' },
  tractor: { name: 'Tractor', kind: 'FARM EQUIPMENT', x: 14.8, z: -3.95, description: 'A reliable old green tractor. Give it a start and watch it take a slow drive around the barnyard.', action: 'Start the tractor', alternate: 'Park the tractor' },
  orchard: { name: 'Old Orchard', kind: 'FARM LANDMARK', x: -17.35, z: 1.15, description: 'Cool shade and the scent of ripe apples. Give the old tree a gentle shake and see what falls.', action: 'Shake the tree' },
  hay: { name: 'Hay Bales', kind: 'FARM SUPPLIES', x: 17.2, z: -7.6, description: 'Freshly baled hay, drying in the evening sun. Turn a bale to see the spiral left by the baler.', action: 'Roll a bale' },
  gate: { name: 'Farm Gate', kind: 'PASTURE', x: -13.2, z: -5.95, description: 'The wooden gate marks the way from the homestead into the pasture.', action: 'Open the gate', alternate: 'Close the gate' },
  trough: { name: 'Water Trough', kind: 'PASTURE', x: -7.75, z: -6.25, description: 'Clean water from the wind pump collects here. Touch the surface to send ripples across it.', action: 'Make a splash' },
  shed: { name: 'Tool Shed', kind: 'WORKSHOP', x: 23.1, z: -9.95, description: 'A quiet little workshop at the edge of the farmyard, filled with hand tools and spare parts.', action: 'Light the lantern', alternate: 'Dim the lantern' },
  balloon: { name: 'Valley Balloon', kind: 'VALLEY LANDMARK', x: 27.6, z: -48.1, description: 'The evening balloon drifts above the valley on the same breeze that turns the windmill.', action: 'Wave to the balloon' },
  wheat: { name: 'Wheat Field', kind: 'HARVEST', x: 4.5, z: 9.3, description: 'The wheat is golden and ready to pick. Click a patch to gather one sheaf.', action: 'Gather a sheaf' },
} as const;

export type LandmarkId = keyof typeof FARM;
export const LANDMARKS = Object.keys(FARM) as LandmarkId[];
export const MARKERS = ['house', 'windmill', 'barn', 'wheat'] as const;
export type MarkerId = (typeof MARKERS)[number];
export type Hit = { id: LandmarkId; crop?: number };
export type ViewState = { x: number; z: number; heading: number };

export function random(seed: number) {
  return () => {
    seed = (seed * 1664525 + 1013904223) >>> 0;
    return seed / 4294967296;
  };
}