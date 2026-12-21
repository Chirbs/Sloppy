import { useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ArrowUpRight, Boxes, Camera, Check, ChevronRight, CircleHelp, Compass, Crosshair, Cylinder, Droplets,
  Cloud, Fence, House, Map as MapIcon, MapPin, Maximize, Minimize, Mouse, MousePointer2, Move, RotateCcw,
  Sun, Target, Tractor, TreeDeciduous, Volume2, VolumeX, Warehouse, Wheat, Wind, X,
} from 'lucide-react';
import { FarmMap } from './FarmMap';
import { CROP_TOTAL, FARM, LANDMARKS, MARKERS, type Hit, type LandmarkId, type MarkerId, type ViewState } from './farm/data';
import { startFarmSound, type FarmSound } from './farm/sound';
import { createFarm, type FarmWorld } from './farm/world';

const SAVE_KEY = 'golden-acres-harvest-v1';
const ICONS = { house: House, windmill: Wind, barn: Warehouse, silo: Cylinder, tractor: Tractor, orchard: TreeDeciduous, hay: Boxes, gate: Fence, trough: Droplets, shed: Warehouse, balloon: Cloud, wheat: Wheat };
const alternates: Partial<Record<LandmarkId, string>> = {
  house: 'Farmhouse lights are off.', windmill: 'The windmill is resting.', barn: 'The barn doors are open.',
  tractor: 'The tractor is on its way.', gate: 'The pasture gate is open.', shed: 'The shed lantern is lit.',
};
const defaults: Partial<Record<LandmarkId, string>> = {
  house: 'The farmhouse lights are on.', windmill: 'The windmill is turning again.', barn: 'The barn doors are closed.',
  tractor: 'The tractor is parked.', gate: 'The pasture gate is closed.', shed: 'The shed lantern is off.',
  orchard: 'A few apples fell from the tree.', trough: 'Ripples spread across the trough.', hay: 'You rolled a hay bale.', balloon: 'The balloon rises on the breeze.',
};

function restoreHarvest() {
  try {
    const saved = JSON.parse(localStorage.getItem(SAVE_KEY) ?? '[]') as unknown;
    if (Array.isArray(saved)) return new Set<number>(saved.filter((n) => Number.isInteger(n) && n >= 0 && n < CROP_TOTAL));
  } catch { /* The farm also works without storage. */ }
  return new Set<number>();
}

function IconButton({ label, onClick, children, pressed, className = '' }: { label: string; onClick: () => void; children: ReactNode; pressed?: boolean; className?: string }) {
  return <button className={`icon-button ${className}`} type="button" title={label} aria-label={label} aria-pressed={pressed} onClick={onClick}>{children}</button>;
}

const winds = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
function Heading({ heading }: { heading: number }) {
  const degrees = (Math.round(heading) + 360) % 360;
  const index = Math.round(degrees / 45) % 8;
  return (
    <div className="heading" aria-label={`Facing ${winds[index]}, ${degrees} degrees`}>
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
          <IconButton className="dialog-close" label={`Close ${title.toLowerCase()}`} onClick={onClose}><X size={19} /></IconButton>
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
  const [mode, setMode] = useState<'explore' | 'harvest'>('explore');
  const [view, setView] = useState<ViewState>({ x: 1.1, z: 25.1, heading: -1.25 });
  const [harvested, setHarvested] = useState(restoreHarvest);
  const currentHarvest = useRef(harvested);
  const [selected, setSelected] = useState<LandmarkId | null>(null);
  const [hovered, setHovered] = useState<Hit | null>(null);
  const [active, setActive] = useState<Partial<Record<LandmarkId, boolean>>>({});
  const currentActions = useRef(active);
  const [modal, setModal] = useState<'map' | 'help' | null>(null);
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
      for (const id of LANDMARKS) if (currentActions.current[id] && 'alternate' in FARM[id]) farm.interact(id, true);
      setWorldStatus('ready');
    }).catch(() => {
      if (!abort.signal.aborted) setWorldStatus('fallback');
    });
    return () => { abort.abort(); instance?.dispose(); if (scene.current === instance) scene.current = null; };
  }, []);

  useEffect(() => {
    try { localStorage.setItem(SAVE_KEY, JSON.stringify([...harvested])); } catch { /* Storage can be disabled. */ }
  }, [harvested]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(null), toast.detail ? 3850 : 2530);
    return () => window.clearTimeout(timer);
  }, [toast]);

  useEffect(() => {
    const keys = (event: KeyboardEvent) => keyHandler.current(event);
    const screen = () => setFullscreen(Boolean(document.fullscreenElement));
    window.addEventListener('keydown', keys);
    document.addEventListener('fullscreenchange', screen);
    return () => {
      window.removeEventListener('keydown', keys);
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
    if (field.size === CROP_TOTAL) { notify('The harvest is complete.', 'wheat', 'Reseed the field to harvest again.'); return; }
    const patch = crop ?? [14, 15, 8, 9, 20, 21, 7, 13, 19, ...Array.from({ length: CROP_TOTAL }, (_, i) => i)].find((i) => !field.has(i));
    if (patch === undefined || patch < 0 || patch >= CROP_TOTAL) return;
    if (field.has(patch)) { notify('This patch is already harvested.', 'wheat'); return; }
    const next = new Set(field).add(patch);
    saveHarvest(next);
    scene.current?.harvestBurst(patch);
    sound.current?.chime(true);
    if (next.size === CROP_TOTAL) notify('Harvest complete!', 'wheat', `All ${CROP_TOTAL} sheaves are in the silo.`);
    else notify('+1 wheat sheaf', 'wheat');
  }

  function reseed() {
    saveHarvest(new Set());
    notify('The field is ready again.', 'wheat');
    setModal(null);
  }

  function inspect(id: LandmarkId) {
    if (id === 'wheat') { harvest(); return; }
    setSelected(id);
    sound.current?.chime();
  }

  function act(id: LandmarkId) {
    if (id === 'wheat') { harvest(); return; }
    if (id === 'silo') { notify('Grain store', 'wheat', `${currentHarvest.current.size} of ${CROP_TOTAL} sheaves stored.`); return; }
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
    if (worldStatus === 'fallback') notify(`${FARM[id].name} selected.`);
  }

  function resetView() {
    if (!scene.current) { notify('The 3D camera is not available.'); return; }
    scene.current?.resetView();
    setSelected(null);
    notify('Camera reset');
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
      try { sound.current = await startFarmSound(); setMuted(false); } catch { notify('Sound is not available in this browser.'); }
      finally { startingSound.current = false; }
    }
  }

  async function toggleFullscreen() {
    try {
      if (document.fullscreenElement) await document.exitFullscreen();
      else await document.documentElement.requestFullscreen();
    } catch { notify('Fullscreen is not available in this browser.'); }
  }

  async function takePhoto() {
    const image = await scene.current?.capture();
    if (!image) { notify('The photo could not be captured.'); return; }
    const url = URL.createObjectURL(image);
    const link = document.createElement('a');
    link.download = 'golden-acres.png';
    link.href = url;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    notify('Photo saved');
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
      if (key === 'p') setPhoto(false);
      return;
    }
    if (key === 'm') setModal('map');
    if (key === 'h' || key === '?') setModal('help');
    if (key === 'r') resetView();
    if (key === 'p' && worldStatus === 'ready') setPhoto(true);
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
  const hint = hovered?.id === 'wheat'
    ? picked ? 'This patch has been harvested' : 'Click to gather a sheaf'
    : hovered ? `Click to inspect ${FARM[hovered.id].name}`
      : mode === 'harvest' ? 'Click the wheat to harvest' : 'Click a landmark to interact';

  return (
    <main className="farm-app" data-world={worldStatus} data-mode={mode} data-photo={photo}>
      <div className="farm-preview" aria-hidden="true" />
      <div ref={host} className="farm-canvas" onClick={(event) => { if (worldStatus === 'fallback' && event.clientY > window.innerHeight * 0.59) harvest(); }} />
      <div className="scene-shade" aria-hidden="true" />

      {!photo && (
        <div className="hud">
          <header className="brand">
            <div className="brand-mark"><Wheat size={29} strokeWidth={1.65} /></div>
            <div><h1>Golden Acres</h1><p>INTERACTIVE FARM</p></div>
          </header>

          <Heading heading={view.heading} />

          <div className="top-tools">
            <div className="weather glass" aria-label="Golden hour, day one, 6:42 PM">
              <Sun size={24} strokeWidth={1.75} />
              <div><strong>Golden hour</strong><span>DAY 01 <i /> 6:42 PM</span></div>
            </div>
            <IconButton className="glass" label={muted ? 'Enable sound' : 'Mute sound'} onClick={() => void toggleSound()} pressed={!muted}>{muted ? <VolumeX size={19} /> : <Volume2 size={19} />}</IconButton>
            <IconButton className="glass fullscreen-control" label={fullscreen ? 'Exit fullscreen' : 'Enter fullscreen'} onClick={() => void toggleFullscreen()} pressed={fullscreen}>{fullscreen ? <Minimize size={18} /> : <Maximize size={18} />}</IconButton>
          </div>

          <section className={`objective glass${isComplete ? ' objective-done' : ''}`} aria-label="Harvest objective">
            <p className="eyebrow objective-kicker">{isComplete ? <Check size={16} /> : <Target size={16} />} {isComplete ? 'OBJECTIVE COMPLETE' : 'CURRENT OBJECTIVE'}</p>
            <h2>{isComplete ? 'Harvest complete' : 'Harvest the wheat'}</h2>
            <p className="objective-copy">{isComplete ? 'Every sheaf is safely stored in the silo.' : 'Click the ripe wheat to gather sheaves.'}</p>
            <div className="progress-meta"><span>Wheat collected</span><strong>{harvested.size} <span>/ {CROP_TOTAL}</span></strong></div>
            <div className="progress-track" role="progressbar" aria-label="Wheat collected" aria-valuemin={0} aria-valuemax={CROP_TOTAL} aria-valuenow={harvested.size}>
              <div style={{ width: `${harvested.size / CROP_TOTAL * 100}%` }} />
            </div>
            {isComplete && <button className="reseed-link" type="button" onClick={reseed}><RotateCcw size={13} /> Reseed the field</button>}
          </section>

          <div className="landmark-layer" aria-label="Farm landmarks">
            {MARKERS.map((id) => {
              const Icon = ICONS[id];
              return (
                <button key={id} ref={(node) => { markerNodes.current[id] = node; }} type="button" className={`world-marker marker-${id}${selected === id ? ' marker-selected' : ''}`} data-visible="false" onClick={() => inspect(id)} aria-label={id === 'wheat' ? 'Harvest wheat' : `Inspect ${FARM[id].name}`}>
                  <span className="marker-face"><Icon size={14} strokeWidth={1.9} /><span>{FARM[id].name}</span></span><span className="marker-stem" /><span className="marker-dot" />
                </button>
              );
            })}
          </div>

          {selected && selectedData && SelectedIcon && (
            <aside className="landmark-detail glass" key={selected} aria-label={`${selectedData.name} details`}>
              <div className="detail-heading"><span className="detail-icon"><SelectedIcon size={20} /></span><p className="eyebrow">{selectedData.kind}</p><IconButton label="Close landmark" onClick={() => setSelected(null)}><X size={17} /></IconButton></div>
              <h2>{selectedData.name}</h2>
              <p className="detail-copy">{selectedData.description}</p>
              <div className="detail-actions">
                <button className="accent-button" type="button" onClick={() => act(selected)}>{active[selected] && 'alternate' in selectedData ? selectedData.alternate : selectedData.action}<ArrowUpRight size={15} /></button>
                {worldStatus === 'ready' && <IconButton label={`Focus on ${selectedData.name}`} onClick={() => scene.current?.focus(selected)}><Crosshair size={17} /></IconButton>}
              </div>
            </aside>
          )}

          <aside className="control-guide glass" aria-label="Camera controls">
            <button className="control-heading" type="button" aria-label="Show farm controls" title="Farm controls (H)" onClick={() => setModal('help')}><span>CONTROLS</span><CircleHelp size={15} /></button>
            <div><Move size={15} /><span>Drag to orbit</span></div>
            <div><Mouse size={15} /><span>Scroll to zoom</span></div>
            <div><MousePointer2 size={15} /><span>Click to interact</span></div>
          </aside>

          <div className="bottom-center">
            <div className="dock-hint"><MousePointer2 size={13} /><span>{hint}</span></div>
            <nav className="tool-dock glass" aria-label="Farm toolbar">
              <button type="button" title="Explore (1)" className="dock-button" aria-pressed={mode === 'explore'} onClick={() => changeMode('explore')}><Compass size={19} /><span>Explore</span></button>
              <button type="button" title="Harvest (2)" className="dock-button" aria-pressed={mode === 'harvest'} onClick={() => changeMode('harvest')}><Wheat size={19} /><span>Harvest</span></button>
              <button type="button" title="Open farm map (M)" className="dock-button" onClick={() => setModal('map')}><MapIcon size={18} /><span>Map</span></button>
              <button type="button" title="Photo mode (P)" className="dock-button" onClick={() => setPhoto(true)} disabled={worldStatus !== 'ready'}><Camera size={18} /><span>Photo</span></button>
              <span className="dock-divider" />
              <IconButton className="dock-reset" label="Reset camera (R)" onClick={resetView}><RotateCcw size={17} /></IconButton>
            </nav>
          </div>

          <button className="mini-map" type="button" onClick={() => setModal('map')} aria-label="Open farm map" title="Open farm map (M)">
            <span className="map-frame"><FarmMap view={view} harvested={harvested} /></span>
            <span className="map-north">N</span>
            <span className="mini-map-caption"><MapPin size={11} /> FARM MAP <ArrowUpRight size={11} /></span>
          </button>
        </div>
      )}

      {photo && (
        <div className="photo-hud">
          <div className="photo-label glass"><Camera size={19} /><span>Photo mode</span></div>
          <div className="photo-actions glass"><button className="accent-button" type="button" onClick={() => void takePhoto()}><Camera size={17} /> Capture photo</button><IconButton label="Exit photo mode" onClick={() => setPhoto(false)}><X size={19} /></IconButton></div>
        </div>
      )}

      {worldStatus !== 'ready' && (
        <div className={`world-message glass ${worldStatus === 'loading' ? 'world-loading' : ''}`} role="status">
          <Wheat size={16} />{worldStatus === 'loading' ? 'Entering the valley...' : '3D is unavailable. The map and harvest controls still work.'}
        </div>
      )}

      <div className="toast-region" aria-live="polite" aria-atomic="true">
        {toast && <div key={toast.id} className="farm-toast glass">{toast.kind === 'wheat' ? <Wheat size={19} /> : <Check size={18} />}<div><strong>{toast.message}</strong>{toast.detail && <span>{toast.detail}</span>}</div></div>}
      </div>

      {modal === 'map' && (
        <Dialog title="Farm map" kicker="GOLDEN ACRES" description="Choose a landmark to move your view." className="map-dialog" onClose={() => setModal(null)}>
          <div className="map-dialog-content">
            <div className="large-map"><FarmMap view={view} harvested={harvested} onSelect={visit} selected={selected} /><span className="large-map-north"><span />N</span></div>
            <div className="landmark-list" aria-label="Visit a farm landmark">
              {LANDMARKS.map((id) => { const Icon = ICONS[id]; return <button key={id} type="button" onClick={() => visit(id)}><Icon size={17} /><span>{FARM[id].name}</span><ChevronRight size={14} /></button>; })}
            </div>
          </div>
          <div className="map-legend"><span className="map-position-key" /> Your view <span className="map-landmark-key" /> Landmark</div>
        </Dialog>
      )}

      {modal === 'help' && (
        <Dialog title="Farm controls" kicker="FIELD GUIDE" description="Take your time and look around the valley." className="help-dialog" onClose={() => setModal(null)}>
          <div className="help-list">
            <div><Move size={18} /><span>Orbit the farm</span><strong>Drag / arrow keys</strong></div>
            <div><Mouse size={18} /><span>Zoom in or out</span><strong>Scroll / pinch</strong></div>
            <div><MousePointer2 size={18} /><span>Interact or harvest</span><strong>Click / tap</strong></div>
            <div><MapIcon size={18} /><span>Open farm map</span><kbd>M</kbd></div>
            <div><Camera size={18} /><span>Photo mode</span><kbd>P</kbd></div>
            <div><RotateCcw size={18} /><span>Reset camera</span><kbd>R</kbd></div>
          </div>
          {harvested.size > 0 && <button type="button" className="reseed-link" onClick={reseed}><Wheat size={15} /> Reseed the field</button>}
        </Dialog>
      )}
    </main>
  );
}