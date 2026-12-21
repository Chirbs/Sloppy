import { useId } from 'react';
import { FARM, FIELD_BACK, FIELD_FRONT, FIELD_RIGHT, CROP_COLUMNS, CROP_ROWS, CROP_TOTAL, LANDMARKS, fieldLeft, random, type LandmarkId, type ViewState } from './farm/data';

const mx = (x: number) => 100 + x * 2.50;
const mz = (z: number) => 83 + z * 2.50;
const point = (x: number, z: number) => `${mx(x).toFixed(2)},${mz(z).toFixed(2)}`;

function plot(row: number, column: number, rows: number, columns: number) {
  const edge = (t: number, side: number) => {
    const z = FIELD_BACK + (FIELD_FRONT - FIELD_BACK) * ((row + t) / rows);
    const left = fieldLeft(z);
    return point(left + (FIELD_RIGHT - left) * ((column + side) / columns), z);
  };
  const edges: string[] = [];
  for (let i = 0; i <= 16; i++) edges.push(edge(i / 16, 0));
  for (let i = 16; i >= 0; i--) edges.push(edge(i / 16, 1));
  return `M${edges.join('L')}Z`;
}

const plotOutline = plot(0, 0, 1, 1);
const segments = Array.from({ length: CROP_TOTAL }, (_, i) => plot(Math.floor(i / CROP_COLUMNS), i % CROP_COLUMNS, CROP_ROWS, CROP_COLUMNS));
const path = `M${point(15.8, 42)} ${Array.from({ length: 24 }, (_, i) => {
  const z = 34 - i * 1.36;
  return `L${point(fieldLeft(Math.min(z, FIELD_FRONT)) - 1.92, z)}`;
}).join(' ')} Q${point(-24, -1.65)} ${point(-15.6, -1.56)} C${point(-2, -2.00)} ${point(14, -1.93)} ${point(29, -5.8)} L${point(44, -8.4)}`;
const branches = `M${point(-16.0, -4.3)} Q${point(-13.3, -5.3)} ${point(-12.8, -13.5)} M${point(20.0, -4.6)} C${point(15.5, -10.4)} ${point(18, -20.0)} ${point(25.5, -23.6)} L${point(27.3, -41.2)} M${point(-32.3, -15.1)} Q${point(-22.3, -24.0)} ${point(-13.6, -24.65)}`;
const rng = random(3356);
const trees = [[FARM.orchard.x, FARM.orchard.z, 5.7], [-23.8, -5.4, 6.4], [-21.4, -15.3, 5.4], [-16.9, -19.1, 4.5], [-8.7, -17.5, 4.7], [0.7, -19.3, 6.1], [4.8, -18.6, 5.3], [17.9, -17.9, 5.1], [27.2, -9.4, 5.5], [31, 0, 5.5]];
for (let k = 0; k < 86; k++) {
  const x = -40 + rng() * 78;
  const z = -36 + rng() * 83;
  if ((z > FIELD_BACK - 2.3 && x > fieldLeft(Math.min(z, FIELD_FRONT)) - 6.4 && x < FIELD_RIGHT + 3.1) || (x > -19.45 && x < 22.0 && z > -19.6 && z < 1.1)) continue;
  trees.push([x, z, 1.4 + rng() * 3.4]);
}

const mapPins: LandmarkId[] = ['house', 'windmill', 'barn', 'silo', 'tractor', 'orchard', 'hay', 'trough', 'shed', 'wheat'];
const mainPins = new Set<LandmarkId>(LANDMARKS.filter((id) => ['house', 'windmill', 'barn', 'wheat'].includes(id)));

type Props = { view: ViewState; harvested: Set<number>; onSelect?: (id: LandmarkId) => void; selected?: LandmarkId | null };

export function FarmMap({ view, harvested, onSelect, selected }: Props) {
  const id = useId();
  let cameraX = mx(view.x);
  let cameraY = mz(view.z);
  const length = Math.hypot(cameraX - 100, cameraY - 100);
  if (!onSelect && length > 86) {
    cameraX = 100 + (cameraX - 100) * 86 / length;
    cameraY = 100 + (cameraY - 100) * 86 / length;
  }
  cameraX = Math.min(191, Math.max(9, cameraX));
  cameraY = Math.min(191, Math.max(9, cameraY));
  return (
    <div className="map-art">
      <svg viewBox="0 0 200 200" aria-hidden="true" focusable="false">
        <defs>
          <linearGradient id={`${id}-grass`} x1="0" x2="1" y1="0" y2="1">
            <stop offset="0%" stopColor="#90965e"/><stop offset="100%" stopColor="#454f32"/>
          </linearGradient>
          <pattern id={`${id}-paper`} width="10" height="13" patternUnits="userSpaceOnUse">
            <path d="M1 6h1m6 4h1M3 1h.6M4 11h.8m4-8h.4" stroke="#f1e2ae" strokeWidth="0.68" opacity=".24"/>
            <path d="M5 4h1m-5 8h1m6-12h.6" stroke="#313b24" strokeWidth="0.65" opacity=".35"/>
          </pattern>
          <pattern id={`${id}-furrows`} width="4.4" height="5.1" patternUnits="userSpaceOnUse" patternTransform="rotate(-4)">
            <path d="M.6 0v5.1m1-2h1.2" stroke="#644727" strokeWidth=".48" opacity=".37"/>
            <path d="M1.8 0v5.1" stroke="#f2d48e" strokeWidth=".39" opacity=".37"/>
          </pattern>
          <radialGradient id={`${id}-edge`}>
            <stop offset="52%" stopColor="#181c15" stopOpacity="0"/><stop offset="100%" stopColor="#181c15" stopOpacity=".32"/>
          </radialGradient>
        </defs>
        <rect width="200" height="200" fill={`url(#${id}-grass)`} />
        <path d="M0 66Q28 65 39 48T82 43Q101 49 112 37T150 30L200 53V0H0Z" fill="#a4a477" opacity=".27"/>
        <path d="M0 111Q37 90 60 103T102 91Q128 88 136 47T200 40V0H0Z" fill="#b9b476" opacity=".18"/>
        <path d="M0 161Q49 154 82 178T155 183T200 162V200H0Z" fill="#303b2b" opacity=".27"/>
        <g fill="none" stroke="#d9d6a9" strokeWidth=".65" opacity=".39">
          <path d="M-9 23C27 9 30 32 63 27S84 42 108 29S128 13 162 23S185 23 210 14"/>
          <path d="M-6 29C28 18 35 39 64 32S85 47 110 34S129 20 159 30S189 31 212 21"/>
          <path d="M-2 36C21 26 41 44 64 39S84 51 110 43S132 26 158 37S189 36 210 27"/>
          <path d="M-10 164Q34 157 68 167T133 183T194 165T220 170M-9 170Q32 162 68 174T133 190T194 172T220 175M-7 177Q32 168 68 181T133 197T194 179T220 182"/>
        </g>
        <rect width="200" height="200" fill={`url(#${id}-paper)`} />
        <path d={plotOutline} fill="#b18b47" stroke="#816642" strokeWidth="2.3" />
        {segments.map((d, i) => <path key={i} d={d} fill={harvested.has(i) ? '#806344' : i % 3 === 1 ? '#ca9d54' : '#c39a52'} stroke="#8e713e" strokeWidth=".35" />)}
        <path d={plotOutline} fill={`url(#${id}-furrows)`} />
        <g fill="none" strokeLinejoin="round" strokeLinecap="round">
          <path d={path} stroke="#655d39" strokeWidth="10" opacity=".36"/>
          <path d={path} stroke="#baa474" strokeWidth="7.2"/>
          <path d={branches} stroke="#ad9969" strokeWidth="4.1"/>
          <path d={path} stroke="#d2bb8b" strokeWidth=".80" strokeDasharray="3 2" opacity=".65"/>
        </g>
        {trees.map(([x, z, size], i) => (
          <g key={i} transform={`translate(${mx(x)} ${mz(z)})`}>
            <ellipse cx="1.6" cy="1.9" rx={size} ry={size * 0.67} fill="#293522" opacity=".59"/>
            <circle r={size} fill={i % 3 ? '#53623b' : '#677047'} stroke="#3e4c32" strokeWidth=".42"/>
            <circle cx={-size * 0.2} cy={-size * 0.27} r={size * 0.62} fill={i % 2 ? '#7c8450' : '#8b8d55'} opacity=".74"/>
          </g>
        ))}
        <g transform={`translate(${mx(FARM.house.x)},${mz(FARM.house.z)}) rotate(-5)`}>
          <rect x="-10.6" y="-7.2" width="24.3" height="18.6" rx="1.2" fill="#514832" opacity=".57"/>
          <rect x="-10.6" y="-8.7" width="22.4" height="17.8" rx="1" fill="#d3bd8e" stroke="#776a4b" strokeWidth=".87"/>
          <path d="M-10.6-8.6H.85V6.5H-10.6Z" fill="#ada27c"/>
          <path d="M.85-8.6V7.8M-10.5 6.6h22.0" stroke="#f0d9a1" strokeWidth=".75"/>
        </g>
        <g transform={`translate(${mx(FARM.barn.x)},${mz(FARM.barn.z)}) rotate(5)`}>
          <rect x="-12.7" y="-9.4" width="29.7" height="20.6" rx="1" fill="#493d2a" opacity=".57"/>
          <rect x="-13.1" y="-10.1" width="26.2" height="19.4" rx=".7" fill="#a26048" stroke="#624631" strokeWidth="1"/>
          <path d="M0-9.7h12.6V8.8H0Z" fill="#7d4b3c"/><path d="M0-9.9V9.1" stroke="#d8976c" strokeWidth="1"/>
          <path d="M-4.4 8.7h8.8" stroke="#dfc89c" strokeWidth="1.0"/>
        </g>
        <circle cx={mx(FARM.silo.x)} cy={mz(FARM.silo.z)} r="4.2" fill="#a4a391" stroke="#686752" strokeWidth=".78" />
        <circle cx={mx(FARM.windmill.x)} cy={mz(FARM.windmill.z)} r="3.15" fill="#b9ad91" stroke="#554a34" strokeWidth=".68" />
        <rect x={mx(FARM.shed.x) - 7.6} y={mz(FARM.shed.z) - 4.9} width="15.4" height="10.3" rx=".67" fill="#866449" stroke="#67523a" strokeWidth=".75"/>
        <circle cx={mx(FARM.hay.x)} cy={mz(FARM.hay.z)} r="2.1" fill="#d4a263"/>
        <rect x={mx(FARM.tractor.x) - 3.7} y={mz(FARM.tractor.z) - 1.7} width="7.4" height="3.4" rx=".5" fill="#4d623d" />
        <rect width="200" height="200" fill={`url(#${id}-edge)`}/>
        <g transform={`translate(${cameraX} ${cameraY}) rotate(${view.heading})`}>
          <path d="M0-22L-12-5Q0 2 12-5Z" fill="#ffdf88" opacity=".22" />
          <circle r="10.2" fill="#f5d58d" opacity=".24" />
          <path d="M0-9.6 6.45 6.6 0 3.9-6.45 6.6Z" fill="#ffda7b" stroke="#473915" strokeWidth="1.65" strokeLinejoin="round"/>
        </g>
      </svg>
      {onSelect && mapPins.map((pin) => (
        <button
          key={pin} type="button" className={`map-pin${mainPins.has(pin) ? ' map-pin-main' : ''}${selected === pin ? ' map-pin-selected' : ''}`}
          style={{ left: `${mx(FARM[pin].x) / 2}%`, top: `${mz(FARM[pin].z) / 2}%` }}
          title={FARM[pin].name} aria-label={`Visit ${FARM[pin].name}`} onClick={() => onSelect(pin)}
        />
      ))}
    </div>
  );
}