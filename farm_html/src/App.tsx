import { useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ArrowUpRight, BookOpen, Boxes, Camera, Check, ChevronRight, CircleHelp, Compass, Crosshair, Cylinder, Droplets,
  Cloud, Fence, House, Map as MapIcon, MapPin, Maximize, Minimize, Mouse, MousePointer2, Move, RotateCcw,
  Sun, Target, Tractor, TreeDeciduous, Volume2, VolumeX, Warehouse, Wheat, Wind, X,
} from 'lucide-react';
import { FarmMap, type MapScope } from './FarmMap';
import { Guide } from './Guide';
import { CROP_TOTAL, FARM, FIELD_HECTARES, fieldPoint, formatNumber, LANDMARKS, MARKERS, nextCrop, STALKS_PER_TILE, WHEAT_TOTAL, type FieldQuality, type FieldStats, type Hit, type LandmarkId, type MarkerId, type ViewState } from './farm/data';
import { restoreHarvest, storeHarvest } from './farm/harvest';
import { startFarmSound, type FarmSound } from './farm/sound';
import { createFarm, type FarmWorld } from './farm/world';

const ICONS = { house: House, windmill: Wind, barn: Warehouse, silo: Cylinder, tractor: Tractor, orchard: TreeDeciduous, hay: Boxes, gate: Fence, trough: Droplets, shed: Warehouse, balloon: Cloud, wheat: Wheat };
const alternates: Partial<Record<LandmarkId, string>> = {
  house: 'Свет в доме выключен.', windmill: 'Колесо мельницы останавливается.', barn: 'Двери амбара открыты.',
  tractor: 'Трактор отправился по двору.', gate: 'Калитка открыта.', shed: 'Фонарь мастерской зажжен.',
};
const defaults: Partial<Record<LandmarkId, string>> = {
  house: 'В доме снова горит свет.', windmill: 'Ветер снова вращает колесо.', barn: 'Двери амбара закрыты.',
  tractor: 'Трактор остановлен.', gate: 'Калитка закрыта.', shed: 'Фонарь мастерской погашен.',
  orchard: 'С дерева упали яблоки.', trough: 'По воде расходятся круги.', hay: 'Тюк сена перекатился.', balloon: 'Шар поднимается над долиной.',
};

function IconButton({ label, onClick, children, pressed, className = '' }: { label: string; onClick: () => void; children: ReactNode; pressed?: boolean; className?: string }) {
  return <button className={`icon-button ${className}`} type="button" title={label} aria-label={label} aria-pressed={pressed} onClick={onClick}>{children}</button>;
}

const winds = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
function Heading({ heading }: { heading: number }) {
  const degrees = (Math.round(heading) + 360) % 360;
  const index = Math.round(degrees / 45) % 8;
  return (
    <div className="heading" aria-label={`Направление ${winds[index]}, ${degrees} градусов`}>
      <div className="heading-points"><span>{winds[(index + 7) % 8]}</span><strong>{winds[index]}</strong><span>{winds[(index + 1) % 8]}</span></div>
      <div className="heading-ruler"><i style={{ left: `calc(50% + ${Math.sin(heading * Math.PI / 180 * 4) * 11}px)` }} /></div>
      <span className="heading-degrees">{String(degrees).padStart(3, '0')}&deg;</span>
    </div>
  );
}

function Dialog({ title, kicker, description, onClose, children, className = '' }: { title: string; kicker: string; description?: string; onClose: () => void; children: ReactNode; className?: string }) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => { dialog.current?.showModal(); }, []);
  return (
    <dialog ref={dialog} className={`farm-dialog glass ${className}`} aria-label={title} onCancel={(event) => { event.preventDefault(); onClose(); }} onClick={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <div className="dialog-inner">
        <header className="dialog-heading">
          <div><p className="eyebrow">{kicker}</p><h2>{title}</h2>{description && <p className="dialog-description">{description}</p>}</div>
          <IconButton className="dialog-close" label={`Закрыть: ${title}`} onClick={onClose}><X size={19} /></IconButton>
        </header>
        {children}
      </div>
    </dialog>
  );
}

export default function App() {
  const host = useRef<HTMLDivElement>(null);
  const scene = useRef<FarmWorld | null>(null);
  const markerNodes = useRef<Partial<Record<MarkerId, HTMLButtonElement | null>>>({});
  const sound = useRef<FarmSound | null>(null);
  const startingSound = useRef(false);
  const [worldStatus, setWorldStatus] = useState<'loading' | 'ready' | 'fallback'>('loading');
  const [stats, setStats] = useState<FieldStats | null>(null);
  const [quality, setQuality] = useState<FieldQuality>('auto');
  const qualityRef = useRef<FieldQuality>('auto');
  const [mode, setMode] = useState<'explore' | 'harvest'>('explore');
  const [view, setView] = useState<ViewState>({ x: 1.1, z: 25.1, heading: -1.25 });
  const [harvested, setHarvested] = useState(restoreHarvest);
  const [saved, setSaved] = useState(true);
  const currentHarvest = useRef(harvested);
  const [selected, setSelected] = useState<LandmarkId | null>(null);
  const [hovered, setHovered] = useState<Hit | null>(null);
  const [active, setActive] = useState<Partial<Record<LandmarkId, boolean>>>({});
  const currentActions = useRef(active);
  const [modal, setModal] = useState<'map' | 'help' | 'reseed' | null>(null);
  const [mapScope, setMapScope] = useState<MapScope>('farm');
  const [photo, setPhoto] = useState(false);
  const [muted, setMuted] = useState(true);
  const [fullscreen, setFullscreen] = useState(false);
  const [toast, setToast] = useState<{ message: string; detail?: string; id: number; kind: 'wheat' | 'info' } | null>(null);
  const toastId = useRef(0);
  const clickHandler = useRef<(hit: Hit | null) => void>(() => {});
  const keyHandler = useRef<(event: KeyboardEvent) => void>(() => {});

  useEffect(() => {
    if (!host.current) return;
    const abort = new AbortController();
    let instance: FarmWorld | null = null;
    createFarm(host.current, {
      hit: (hit) => clickHandler.current(hit),
      hover: setHovered,
      view: setView,
      stats: setStats,
      marker(id, x, y, visible) {
        const node = markerNodes.current[id];
        if (!node) return;
        node.style.setProperty('--marker-x', `${x.toFixed(1)}px`);
        node.style.setProperty('--marker-y', `${y.toFixed(1)}px`);
        node.dataset.visible = visible ? 'true' : 'false';
      },
      lost() {
        setPhoto(false);
        setWorldStatus('fallback');
        instance?.dispose();
        scene.current = null;
      },
    }, abort.signal).then((farm) => {
      if (abort.signal.aborted) { farm.dispose(); return; }
      instance = farm;
      scene.current = farm;
      farm.setHarvested(currentHarvest.current);
      farm.setQuality(qualityRef.current);
      for (const id of LANDMARKS) if (currentActions.current[id] && 'alternate' in FARM[id]) farm.interact(id, true);
      setWorldStatus('ready');
    }).catch(() => {
      if (!abort.signal.aborted) setWorldStatus('fallback');
    });
    return () => { abort.abort(); instance?.dispose(); if (scene.current === instance) scene.current = null; };
  }, []);

  useEffect(() => {
    setSaved(storeHarvest(harvested));
  }, [harvested]);

  useEffect(() => { scene.current?.setPaused(modal !== null); }, [modal, worldStatus]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(null), toast.detail ? 3850 : 2530);
    return () => window.clearTimeout(timer);
  }, [toast]);

  useEffect(() => {
    const keys = (event: KeyboardEvent) => keyHandler.current(event);
    const screen = () => setFullscreen(Boolean(document.fullscreenElement));
    const flushSave = () => { storeHarvest(currentHarvest.current); };
    window.addEventListener('keydown', keys);
    window.addEventListener('pagehide', flushSave);
    document.addEventListener('fullscreenchange', screen);
    return () => {
      window.removeEventListener('keydown', keys);
      window.removeEventListener('pagehide', flushSave);
      document.removeEventListener('fullscreenchange', screen);
      sound.current?.stop();
      sound.current = null;
    };
  }, []);

  function notify(message: string, kind: 'wheat' | 'info' = 'info', detail?: string) {
    setToast({ message, detail, kind, id: ++toastId.current });
  }

  function saveHarvest(next: Set<number>) {
    currentHarvest.current = next;
    setHarvested(next);
    scene.current?.setHarvested(next);
  }

  function harvest(crop?: number) {
    const field = currentHarvest.current;
    if (field.size === CROP_TOTAL) { notify('Весь урожай собран.', 'wheat', 'Засейте поле заново в руководстве.'); return; }
    const patch = crop ?? nextCrop(field, view.x, view.z);
    if (!Number.isInteger(patch) || patch < 0 || patch >= CROP_TOTAL) return;
    if (field.has(patch)) { notify('Этот участок уже убран.', 'wheat'); return; }
    const next = new Set(field).add(patch);
    saveHarvest(next);
    scene.current?.harvestBurst(patch);
    sound.current?.chime(true);
    if (next.size === CROP_TOTAL) notify('Жатва завершена!', 'wheat', `Все ${formatNumber(WHEAT_TOTAL)} колоса собраны.`);
    else notify(`+${STALKS_PER_TILE} колоса`, 'wheat', 'Участок 2 × 2 м убран');
  }

  function reseed() {
    saveHarvest(new Set());
    notify('Поле снова готово к жатве.', 'wheat');
    setModal(null);
  }

  function inspect(id: LandmarkId) {
    if (id === 'wheat') { harvest(); return; }
    setSelected(id);
    sound.current?.chime();
  }

  function act(id: LandmarkId) {
    if (id === 'wheat') { harvest(); return; }
    if (id === 'silo') { notify('Запас урожая', 'wheat', `${formatNumber(currentHarvest.current.size * STALKS_PER_TILE)} из ${formatNumber(WHEAT_TOTAL)} колосьев.`); return; }
    const next = !active[id];
    currentActions.current = { ...currentActions.current, [id]: next };
    setActive(currentActions.current);
    scene.current?.interact(id, next);
    sound.current?.chime();
    notify((next && alternates[id]) || defaults[id] || FARM[id].name);
  }

  function visit(id: LandmarkId) {
    setModal(null);
    setSelected(id);
    setMode(id === 'wheat' ? 'harvest' : 'explore');
    scene.current?.focus(id);
    if (worldStatus === 'fallback') notify(`Выбрано: ${FARM[id].name}`);
  }

  function resetView() {
    if (!scene.current) { notify('3D-камера сейчас недоступна.'); return; }
    scene.current?.resetView();
    setSelected(null);
    notify('Исходный ракурс восстановлен');
  }

  function showWholeField() { setMapScope('field'); setModal('map'); }

  function travel(x: number, z: number) {
    if (!scene.current) { notify('Для перехода нужна работающая 3D-сцена.'); return; }
    setModal(null);
    setSelected(null);
    scene.current.travelTo(x, z);
  }

  function overview() {
    if (!scene.current) { notify('3D-камера сейчас недоступна.'); return; }
    setModal(null);
    setSelected(null);
    scene.current.overview();
  }

  function changeQuality(next: FieldQuality) {
    qualityRef.current = next;
    setQuality(next);
    scene.current?.setQuality(next);
  }

  function changeMode(next: 'explore' | 'harvest') {
    setMode(next);
    setSelected(next === 'harvest' && worldStatus === 'fallback' ? 'wheat' : null);
  }

  async function toggleSound() {
    if (sound.current) {
      sound.current.stop();
      sound.current = null;
      setMuted(true);
    } else if (!startingSound.current) {
      startingSound.current = true;
      try { sound.current = await startFarmSound(); setMuted(false); } catch { notify('Звук недоступен в этом браузере.'); }
      finally { startingSound.current = false; }
    }
  }

  async function toggleFullscreen() {
    try {
      if (document.fullscreenElement) await document.exitFullscreen();
      else await document.documentElement.requestFullscreen();
    } catch { notify('Полный экран недоступен в этом браузере.'); }
  }

  async function takePhoto() {
    const image = await scene.current?.capture();
    if (!image) { notify('Не удалось снять фото.'); return; }
    const url = URL.createObjectURL(image);
    const link = document.createElement('a');
    link.download = 'golden-acres.png';
    link.href = url;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    notify('Фотография сохранена');
  }

  clickHandler.current = (hit) => {
    if (photo || modal) return;
    if (!hit) { setSelected(null); return; }
    if (hit.id === 'wheat') {
      if (selected !== 'wheat') setSelected(null);
      harvest(hit.crop);
    } else inspect(hit.id);
  };

  keyHandler.current = (event) => {
    if (event.altKey || event.ctrlKey || event.metaKey || modal) return;
    const key = event.key.toLowerCase();
    if (key === 'escape') { setPhoto(false); setSelected(null); return; }
    if (['arrowleft', 'arrowright', 'arrowup', 'arrowdown', '+', '=', '-'].includes(key)) {
      event.preventDefault(); scene.current?.steer(event.key); return;
    }
    if (event.repeat) return;
    if (photo) {
      if (event.code === 'KeyP') setPhoto(false);
      return;
    }
    if (event.code === 'KeyM') setModal('map');
    if (event.code === 'KeyH' || key === '?') setModal('help');
    if (event.code === 'KeyR') resetView();
    if (event.code === 'KeyP' && worldStatus === 'ready') setPhoto(true);
    if (key === '1') changeMode('explore');
    if (key === '2') changeMode('harvest');
    if ((key === ' ' || key === 'enter') && event.target instanceof HTMLCanvasElement) {
      event.preventDefault();
      if (hovered?.id === 'wheat' || mode === 'harvest') harvest(hovered?.crop);
      else if (hovered) inspect(hovered.id);
    }
  };

  const isComplete = harvested.size === CROP_TOTAL;
  const picked = hovered?.crop !== undefined && harvested.has(hovered.crop);
  const selectedData = selected ? FARM[selected] : null;
  const SelectedIcon = selected ? ICONS[selected] : null;
  const collected = harvested.size * STALKS_PER_TILE;
  const hint = hovered?.id === 'wheat'
    ? picked ? 'Этот участок уже убран' : 'Клик: собрать 64 колоса'
    : hovered ? `Осмотреть: ${FARM[hovered.id].name}`
      : mode === 'harvest' ? 'Кликните на пшеницу для сбора' : 'Клик: действие · WASD: перемещение';

  return (
    <main className="farm-app" data-world={worldStatus} data-mode={mode} data-photo={photo} data-camera-x={view.x.toFixed(2)} data-camera-z={view.z.toFixed(2)} data-camera-height={view.altitude?.toFixed(2)}>
      <div className="farm-preview" aria-hidden="true" />
      <div ref={host} className="farm-canvas" onClick={(event) => { if (worldStatus === 'fallback' && event.clientY > window.innerHeight * 0.59) harvest(); }} />
      <div className="scene-shade" aria-hidden="true" />

      {!photo && (
        <div className="hud">
          <header className="brand">
            <div className="brand-mark"><Wheat size={29} strokeWidth={1.65} /></div>
            <div><h1>Golden Acres</h1><p>ИНТЕРАКТИВНАЯ ФЕРМА</p></div>
          </header>

          <Heading heading={view.heading} />

          <div className="top-tools">
            <div className="weather glass" aria-label="Золотой час, первый день, 18:42">
              <Sun size={24} strokeWidth={1.75} />
              <div><strong>Золотой час</strong><span>ДЕНЬ 01 <i /> 18:42</span></div>
            </div>
            <IconButton className="glass" label="Открыть руководство (H)" onClick={() => setModal('help')}><BookOpen size={19}/></IconButton>
            <IconButton className="glass" label={muted ? 'Включить звук' : 'Выключить звук'} onClick={() => void toggleSound()} pressed={!muted}>{muted ? <VolumeX size={19} /> : <Volume2 size={19} />}</IconButton>
            <IconButton className="glass fullscreen-control" label={fullscreen ? 'Выйти из полного экрана' : 'Полный экран'} onClick={() => void toggleFullscreen()} pressed={fullscreen}>{fullscreen ? <Minimize size={18} /> : <Maximize size={18} />}</IconButton>
          </div>

          <section className={`objective glass${isComplete ? ' objective-done' : ''}`} aria-label="Цель жатвы">
            <p className="eyebrow objective-kicker">{isComplete ? <Check size={16} /> : <Target size={16} />} {isComplete ? 'ЦЕЛЬ ВЫПОЛНЕНА' : 'БОЛЬШОЙ УРОЖАЙ'}</p>
            <h2>{isComplete ? 'Жатва завершена' : 'Соберите урожай'}</h2>
            <p className="objective-copy">{isComplete ? 'Каждый колос учтен в зернохранилище.' : 'Миллионы колосьев до самого горизонта. Кликните по пшенице для сбора.'}</p>
            <div className="progress-meta"><span>Колосья</span><strong>{formatNumber(collected)} <span>/ {formatNumber(WHEAT_TOTAL)}</span></strong></div>
            <div className="progress-track" role="progressbar" aria-label="Собрано колосьев" aria-valuemin={0} aria-valuemax={WHEAT_TOTAL} aria-valuenow={collected}>
              <div style={{ width: `${harvested.size / CROP_TOTAL * 100}%`, minWidth: collected ? '2px' : 0 }} />
            </div>
            <button className="objective-scale" type="button" onClick={showWholeField}>{FIELD_HECTARES.toFixed(1).replace('.', ',')} га · Показать всё поле <ArrowUpRight size={12}/></button>
            {isComplete && <button className="reseed-link" type="button" onClick={() => setModal('reseed')}><RotateCcw size={13} /> Засеять заново</button>}
          </section>

          <div className="landmark-layer" aria-label="Farm landmarks">
            {MARKERS.map((id) => {
              const Icon = ICONS[id];
              return (
                <button key={id} ref={(node) => { markerNodes.current[id] = node; }} type="button" className={`world-marker marker-${id}${selected === id ? ' marker-selected' : ''}`} data-visible="false" onClick={() => inspect(id)} aria-label={id === 'wheat' ? 'Собрать пшеницу' : `Осмотреть: ${FARM[id].name}`}>
                  <span className="marker-face"><Icon size={14} strokeWidth={1.9} /><span>{FARM[id].name}</span></span><span className="marker-stem" /><span className="marker-dot" />
                </button>
              );
            })}
          </div>

          {selected && selectedData && SelectedIcon && (
            <aside className="landmark-detail glass" key={selected} aria-label={`${selectedData.name}: описание`}>
              <div className="detail-heading"><span className="detail-icon"><SelectedIcon size={20} /></span><p className="eyebrow">{selectedData.kind}</p><IconButton label="Закрыть описание" onClick={() => setSelected(null)}><X size={17} /></IconButton></div>
              <h2>{selectedData.name}</h2>
              <p className="detail-copy">{selectedData.description}</p>
              <div className="detail-actions">
                <button className="accent-button" type="button" onClick={() => act(selected)}>{active[selected] && 'alternate' in selectedData ? selectedData.alternate : selectedData.action}<ArrowUpRight size={15} /></button>
                {worldStatus === 'ready' && <IconButton label={`Приблизить: ${selectedData.name}`} onClick={() => scene.current?.focus(selected)}><Crosshair size={17} /></IconButton>}
              </div>
            </aside>
          )}

          <aside className="control-guide glass" aria-label="Управление камерой">
            <button className="control-heading" type="button" aria-label="Показать управление" title="Руководство (H)" onClick={() => setModal('help')}><span>УПРАВЛЕНИЕ</span><CircleHelp size={15} /></button>
            <div><Move size={15} /><span>Перетащите для обзора</span></div>
            <div><Mouse size={15} /><span>Колесо: приближение</span></div>
            <div><kbd>WASD</kbd><span>Перемещение камеры</span></div>
          </aside>

          <div className="bottom-center">
            <div className="dock-hint"><MousePointer2 size={13} /><span>{hint}</span></div>
            <nav className="tool-dock glass" aria-label="Инструменты фермы">
              <button type="button" title="Осмотр (1)" className="dock-button" aria-pressed={mode === 'explore'} onClick={() => changeMode('explore')}><Compass size={19} /><span>Осмотр</span></button>
              <button type="button" title="Жатва (2)" className="dock-button" aria-pressed={mode === 'harvest'} onClick={() => changeMode('harvest')}><Wheat size={19} /><span>Жатва</span></button>
              <button type="button" title="Открыть карту (M)" className="dock-button" onClick={() => setModal('map')}><MapIcon size={18} /><span>Карта</span></button>
              <button type="button" title="Фоторежим (P)" className="dock-button" onClick={() => setPhoto(true)} disabled={worldStatus !== 'ready'}><Camera size={18} /><span>Фото</span></button>
              <span className="dock-divider" />
              <IconButton className="dock-reset" label="Исходный ракурс (R)" onClick={resetView}><RotateCcw size={17} /></IconButton>
            </nav>
          </div>

          <button className="mini-map" type="button" onClick={() => setModal('map')} aria-label="Открыть карту фермы" title="Карта (M)">
            <span className="map-frame"><FarmMap view={view} harvested={harvested} /></span>
            <span className="map-north">N</span>
            <span className="mini-map-caption"><MapPin size={11} /> КАРТА ФЕРМЫ <ArrowUpRight size={11} /></span>
          </button>
        </div>
      )}

      {photo && (
        <div className="photo-hud">
          <div className="photo-label glass"><Camera size={19} /><span>Фоторежим</span></div>
          <div className="photo-actions glass"><button className="accent-button" type="button" onClick={() => void takePhoto()}><Camera size={17} /> Снять фото</button><IconButton label="Выйти из фоторежима" onClick={() => setPhoto(false)}><X size={19} /></IconButton></div>
        </div>
      )}

      {worldStatus !== 'ready' && (
        <div className={`world-message glass ${worldStatus === 'loading' ? 'world-loading' : ''}`} role="status">
          <Wheat size={16} />{worldStatus === 'loading' ? 'Готовим большое поле...' : '3D недоступно. Карта, жатва и руководство работают.'}
        </div>
      )}

      <div className="toast-region" aria-live="polite" aria-atomic="true">
        {toast && <div key={toast.id} className="farm-toast glass">{toast.kind === 'wheat' ? <Wheat size={19} /> : <Check size={18} />}<div><strong>{toast.message}</strong>{toast.detail && <span>{toast.detail}</span>}</div></div>}
      </div>

      {modal === 'map' && (
        <Dialog title="Карта фермы" kicker="GOLDEN ACRES" description={mapScope === 'field' ? 'Выберите точку на поле для перемещения камеры.' : 'Выберите объект или откройте всё поле.'} className="map-dialog" onClose={() => setModal(null)}>
          <nav className="map-scope" aria-label="Масштаб карты"><button type="button" aria-pressed={mapScope === 'farm'} onClick={() => setMapScope('farm')}>Усадьба</button><button type="button" aria-pressed={mapScope === 'field'} onClick={() => setMapScope('field')}>Всё поле · 26,2 га</button></nav>
          <div className="map-dialog-content">
            <div className="large-map"><FarmMap view={view} harvested={harvested} onSelect={visit} onTravel={worldStatus === 'ready' ? travel : undefined} selected={selected} scope={mapScope}/><span className="large-map-north"><span />N</span></div>
            {mapScope === 'farm' ? <div className="landmark-list" aria-label="Объекты фермы">
              {LANDMARKS.map((id) => { const Icon = ICONS[id]; return <button key={id} type="button" onClick={() => visit(id)}><Icon size={17} /><span>{FARM[id].name}</span><ChevronRight size={14} /></button>; })}
            </div> : <aside className="field-map-info"><Wheat size={24}/><p className="eyebrow">БОЛЬШОЕ ПОЛЕ</p><h3>{formatNumber(WHEAT_TOTAL)}</h3><p>колоса на {formatNumber(CROP_TOTAL)} участках. Каждый ряд длиной 512 м.</p><button className="accent-button" type="button" onClick={overview} disabled={worldStatus !== 'ready'}><Maximize size={15}/> Панорама поля</button><button type="button" className="field-map-link" onClick={() => travel(...fieldPoint(.5, .5))} disabled={worldStatus !== 'ready'}>Перейти в центр <ArrowUpRight size={13}/></button><button type="button" className="field-map-link" onClick={() => { setModal(null); resetView(); }}>Вернуться к усадьбе <House size={13}/></button><p className="field-map-tip">WASD: камера<br/>Shift: быстрее<br/>R: исходный ракурс</p></aside>}
          </div>
          <div className="map-legend"><span className="map-position-key" /> Ваш обзор <span className="map-landmark-key" /> {mapScope === 'farm' ? 'Объект' : 'Убранные участки темнее'}</div>
        </Dialog>
      )}

      {modal === 'help' && (
        <Dialog title="Руководство" kicker="ПОЛЕВОЙ СПРАВОЧНИК" description="Все действия в прототипе и подробный план разработки 3D-игры." className="guide-dialog" onClose={() => setModal(null)}>
          <Guide stats={stats} quality={quality} harvested={harvested.size} saved={saved} onQuality={changeQuality} onVisit={visit} onMap={showWholeField} onReseed={() => setModal('reseed')}/>
        </Dialog>
      )}

      {modal === 'reseed' && (
        <Dialog title="Начать новую жатву?" kicker="ПЕРЕСЕВ ПОЛЯ" description="Это действие сбросит весь собранный урожай и сохранится в этом браузере." className="reseed-dialog" onClose={() => setModal('help')}>
          <p className="reseed-summary">Собрано {formatNumber(collected)} колосьев. После подтверждения все {formatNumber(WHEAT_TOTAL)} колоса снова появятся на поле.</p>
          <div className="reseed-actions"><button className="accent-button" type="button" onClick={reseed}><RotateCcw size={15}/> Засеять заново</button><button type="button" className="field-map-link" onClick={() => setModal('help')}>Отмена</button></div>
        </Dialog>
      )}
    </main>
  );
}