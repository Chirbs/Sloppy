import { useId, useMemo } from 'react';
import {
  CROP_COLUMNS, cropAt, FARM, FIELD_BACK, FIELD_FRONT, fieldLeft, fieldPoint, fieldRight,
  formatNumber, LANDMARKS, random, TILE_SIZE, WHEAT_TOTAL, type LandmarkId, type ViewState,
} from './farm/data';

export type MapScope = 'farm' | 'field';
type Props = {
  view: ViewState;
  harvested: Set<number>;
  onSelect?: (id: LandmarkId) => void;
  onTravel?: (x: number, z: number) => void;
  selected?: LandmarkId | null;
  scope?: MapScope;
};

const rng = random(3356);
const trees = [[FARM.orchard.x, FARM.orchard.z, 5.7], [-23.8, -5.4, 6.4], [-21.4, -15.3, 5.4], [-16.9, -19.1, 4.5], [-8.7, -17.5, 4.7], [.7, -19.3, 6.1], [4.8, -18.6, 5.3], [17.9, -17.9, 5.1], [27.2, -9.4, 5.5], [31, 0, 5.5]];
for (let k = 0; k < 86; k++) {
  const x = -40 + rng() * 78;
  const z = -36 + rng() * 83;
  if (cropAt(x, z) >= 0 || (x > -19.45 && x < 22 && z > -19.6 && z < 1.1)) continue;
  trees.push([x, z, 1.4 + rng() * 3.4]);
}

export function FarmMap({ view, harvested, onSelect, onTravel, selected, scope = 'farm' }: Props) {
  const id = useId();
  const wide = scope === 'field' || (!onSelect && (view.altitude ?? 0) > 70);
  const roaming = !onSelect && (view.x > 45 || view.x < -40 || view.z > 47 || view.z < -40);
  const scale = wide ? .316 : 2.5;
  const centerX = roaming ? view.x : 0;
  const centerZ = roaming ? view.z - 7 : 0;
  const mx = (x: number) => wide ? 20 + (x + 25) * scale : 100 + (x - centerX) * scale;
  const mz = (z: number) => wide ? 21 + (z + 30) * scale : 83 + (z - centerZ) * scale;
  const point = (x: number, z: number) => `${mx(x).toFixed(2)},${mz(z).toFixed(2)}`;
  const drawingScale = scale / 2.5;

  const outline = (column: number, row: number, length: number) => {
    const z0 = FIELD_BACK + row * TILE_SIZE;
    const z1 = z0 + TILE_SIZE;
    const x0 = column * TILE_SIZE;
    const x1 = (column + length) * TILE_SIZE;
    return `M${point(fieldLeft(z0) + x0, z0)}L${point(fieldLeft(z1) + x0, z1)}L${point(fieldLeft(z1) + x1, z1)}L${point(fieldLeft(z0) + x1, z0)}Z`;
  };
  const fieldShape = `M${Array.from({ length: 129 }, (_, i) => point(fieldLeft(FIELD_BACK + i * 4), FIELD_BACK + i * 4)).join('L')}L${Array.from({ length: 129 }, (_, i) => {
    const z = FIELD_FRONT - i * 4;
    return point(fieldRight(z), z);
  }).join('L')}Z`;
  const runs = useMemo(() => {
    const sorted = [...harvested].sort((a, b) => a - b);
    const result: { column: number; row: number; length: number }[] = [];
    for (const index of sorted) {
      const column = index % CROP_COLUMNS;
      const row = Math.floor(index / CROP_COLUMNS);
      const last = result[result.length - 1];
      if (last && row === last.row && column === last.column + last.length) last.length++;
      else result.push({ column, row, length: 1 });
    }
    return result;
  }, [harvested]);
  const cut = runs.filter(({ column, row, length }) => {
    const z = FIELD_BACK + row * TILE_SIZE;
    const x = fieldLeft(z) + column * TILE_SIZE;
    return mx(x + length * TILE_SIZE) > -5 && mx(x) < 205 && mz(z) > -6 && mz(z) < 205;
  }).map(({ column, row, length }) => outline(column, row, length)).join('');

  const road = `M${point(14, 43)} ${Array.from({ length: 31 }, (_, i) => {
    const z = 43 - i * 1.3;
    return `L${point(fieldLeft(z) - 1.95, z)}`;
  }).join(' ')} Q${point(-24, -1.65)} ${point(-15.6, -1.56)} C${point(-2, -2)} ${point(14, -1.93)} ${point(29, -5.8)} L${point(44, -8.4)}`;
  const branches = `M${point(-16, -1.8)}Q${point(-13.3, -5.3)}${point(-12.8, -13.5)}M${point(20, -4.6)}C${point(15.5, -10.4)}${point(18, -20)}${point(25.5, -23.6)}L${point(27.3, -41.2)}`;
  let cameraX = mx(view.x);
  let cameraY = mz(view.z);
  const radius = Math.hypot(cameraX - 100, cameraY - 100);
  if (!onSelect && radius > 86) {
    cameraX = 100 + (cameraX - 100) * 86 / radius;
    cameraY = 100 + (cameraY - 100) * 86 / radius;
  }
  cameraX = Math.min(191, Math.max(9, cameraX));
  cameraY = Math.min(191, Math.max(9, cameraY));

  return (
    <div className={`map-art${wide ? ' map-art-wide' : ''}`}>
      <svg viewBox="0 0 200 200" aria-hidden={!wide || !onTravel} role={wide && onTravel ? 'button' : undefined} tabIndex={wide && onTravel ? 0 : undefined}
        aria-label={wide && onTravel ? 'Карта всего поля. Нажмите на точку для перемещения, Enter для перехода в центр.' : undefined}
        onClick={(event) => {
          if (!wide || !onTravel) return;
          const bounds = event.currentTarget.getBoundingClientRect();
          const x = (((event.clientX - bounds.left) / bounds.width * 200) - 20) / scale - 25;
          const z = (((event.clientY - bounds.top) / bounds.height * 200) - 21) / scale - 30;
          if (cropAt(x, z) >= 0) onTravel(x, z);
        }}
        onKeyDown={(event) => {
          if (wide && onTravel && (event.key === 'Enter' || event.key === ' ')) {
            event.preventDefault();
            onTravel(...fieldPoint(.5, .5));
          }
        }}>
        <defs>
          <linearGradient id={`${id}-grass`} x1="0" x2="1" y1="0" y2="1"><stop offset="0%" stopColor="#90965e"/><stop offset="100%" stopColor="#454f32"/></linearGradient>
          <pattern id={`${id}-paper`} width="10" height="13" patternUnits="userSpaceOnUse"><path d="M1 6h1m6 4h1M3 1h.6M4 11h.8m4-8h.4" stroke="#f1e2ae" strokeWidth=".68" opacity=".24"/><path d="M5 4h1m-5 8h1m6-12h.6" stroke="#313b24" strokeWidth=".65" opacity=".35"/></pattern>
          <pattern id={`${id}-furrows`} width={wide ? 1.8 : 4.4} height="5.1" patternUnits="userSpaceOnUse"><path d="M.6 0v5.1" stroke="#644727" strokeWidth=".3" opacity=".33"/></pattern>
          <radialGradient id={`${id}-edge`}><stop offset="52%" stopColor="#181c15" stopOpacity="0"/><stop offset="100%" stopColor="#181c15" stopOpacity=".30"/></radialGradient>
        </defs>
        <rect width="200" height="200" fill={`url(#${id}-grass)`}/>
        <path d="M0 66Q28 65 39 48T82 43Q101 49 112 37T150 30L200 53V0H0Z" fill="#a4a477" opacity=".27"/>
        <g fill="none" stroke="#d9d6a9" strokeWidth=".65" opacity=".28"><path d="M-9 23C27 9 30 32 63 27S84 42 108 29S128 13 162 23S185 23 210 14M-6 29C28 18 35 39 64 32S85 47 110 34S129 20 159 30S189 31 212 21M-2 36C21 26 41 44 64 39S84 51 110 43S132 26 158 37S189 36 210 27"/><path d="M-10 164Q34 157 68 167T133 183T194 165T220 170M-9 170Q32 162 68 174T133 190T194 172T220 175M-7 177Q32 168 68 181T133 197T194 179T220 182"/></g>
        <rect width="200" height="200" fill={`url(#${id}-paper)`}/>
        <path d={fieldShape} fill="#c39a52" stroke="#816642" strokeWidth={wide ? .6 : 1.8}/>
        <path d={fieldShape} fill={`url(#${id}-furrows)`}/>
        <path d={cut} fill="#71553a"/>
        {wide && <g stroke="#7c603a" strokeWidth=".4" opacity=".45">{Array.from({ length: 7 }, (_, i) => {
          const u = (i + 1) / 8;
          const [x0, z0] = fieldPoint(u, 0);
          const [x1, z1] = fieldPoint(u, 1);
          const z = FIELD_BACK + u * (FIELD_FRONT - FIELD_BACK);
          return <path key={i} d={`M${point(x0, z0)}L${point(x1, z1)}M${point(fieldLeft(z), z)}L${point(fieldRight(z), z)}`}/>;
        })}</g>}
        <g fill="none" strokeLinejoin="round" strokeLinecap="round"><path d={road} stroke="#655d39" strokeWidth={10 * drawingScale} opacity=".36"/><path d={road} stroke="#baa474" strokeWidth={7.2 * drawingScale}/><path d={branches} stroke="#ad9969" strokeWidth={4.1 * drawingScale}/></g>
        {trees.map(([x, z, size], i) => <g key={i} transform={`translate(${mx(x)} ${mz(z)}) scale(${drawingScale})`}><ellipse cx="1.6" cy="1.9" rx={size} ry={size * .67} fill="#293522" opacity=".59"/><circle r={size} fill={i % 3 ? '#53623b' : '#677047'} stroke="#3e4c32" strokeWidth=".42"/><circle cx={-size * .2} cy={-size * .27} r={size * .62} fill={i % 2 ? '#7c8450' : '#8b8d55'} opacity=".74"/></g>)}
        <g transform={`translate(${mx(FARM.house.x)} ${mz(FARM.house.z)}) rotate(-5) scale(${drawingScale})`}><rect x="-10.6" y="-7.2" width="24.3" height="18.6" rx="1.2" fill="#514832" opacity=".57"/><rect x="-10.6" y="-8.7" width="22.4" height="17.8" rx="1" fill="#d3bd8e" stroke="#776a4b" strokeWidth=".87"/><path d="M-10.6-8.6H.85V6.5H-10.6Z" fill="#ada27c"/><path d="M.85-8.6V7.8M-10.5 6.6h22" stroke="#f0d9a1" strokeWidth=".75"/></g>
        <g transform={`translate(${mx(FARM.barn.x)} ${mz(FARM.barn.z)}) rotate(5) scale(${drawingScale})`}><rect x="-12.7" y="-9.4" width="29.7" height="20.6" rx="1" fill="#493d2a" opacity=".57"/><rect x="-13.1" y="-10.1" width="26.2" height="19.4" rx=".7" fill="#a26048" stroke="#624631" strokeWidth="1"/><path d="M0-9.7h12.6V8.8H0Z" fill="#7d4b3c"/><path d="M0-9.9V9.1" stroke="#d8976c" strokeWidth="1"/></g>
        <circle cx={mx(FARM.silo.x)} cy={mz(FARM.silo.z)} r={4.2 * drawingScale} fill="#a4a391" stroke="#686752" strokeWidth={.78 * drawingScale}/>
        <circle cx={mx(FARM.windmill.x)} cy={mz(FARM.windmill.z)} r={3.15 * drawingScale} fill="#b9ad91" stroke="#554a34" strokeWidth={.68 * drawingScale}/>
        <rect x={mx(FARM.shed.x) - 7.6 * drawingScale} y={mz(FARM.shed.z) - 4.9 * drawingScale} width={15.4 * drawingScale} height={10.3 * drawingScale} rx=".4" fill="#866449"/>
        {wide && <g fill="#4b3821" fontFamily="Arial, sans-serif" textAnchor="middle" pointerEvents="none"><text x="110" y="93" fontSize="7" fontWeight="700">ПШЕНИЧНОЕ ПОЛЕ</text><text x="110" y="104" fontSize="5.4">{formatNumber(WHEAT_TOTAL)} колоса</text><text x="110" y="113" fontSize="5">512 м по ряду · 512 м в глубину</text><path d="M116 188h63m-63-1.8v3.6m63-3.6v3.6" stroke="#f5d991" strokeWidth=".6"/><text x="148" y="196" fill="#f5d991" fontSize="4.6">200 м</text></g>}
        <rect width="200" height="200" fill={`url(#${id}-edge)`} pointerEvents="none"/>
        <g transform={`translate(${cameraX} ${cameraY}) rotate(${view.heading})`} pointerEvents="none"><path d="M0-22L-12-5Q0 2 12-5Z" fill="#ffdf88" opacity=".22"/><circle r="10.2" fill="#f5d58d" opacity=".24"/><path d="M0-9.6 6.45 6.6 0 3.9-6.45 6.6Z" fill="#ffda7b" stroke="#473915" strokeWidth="1.65" strokeLinejoin="round"/></g>
      </svg>
      {onSelect && !wide && LANDMARKS.filter((pin) => pin !== 'balloon').map((pin) => {
        const x = mx(FARM[pin].x), y = mz(FARM[pin].z);
        if (x < 5 || x > 195 || y < 5 || y > 195) return null;
        return <button key={pin} type="button" className={`map-pin${selected === pin ? ' map-pin-selected' : ''}`} style={{ left: `${x / 2}%`, top: `${y / 2}%` }} title={FARM[pin].name} aria-label={`Посетить: ${FARM[pin].name}`} onClick={() => onSelect(pin)}/>;
      })}
    </div>
  );
}