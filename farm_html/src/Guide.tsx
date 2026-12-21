import { useRef, useState } from 'react';
import Markdown from 'react-markdown';
import { ArrowDownToLine, ArrowUpRight, Check, ChevronRight, Gauge, Map, MousePointer2, RotateCcw, Wheat } from 'lucide-react';
import guide from './content/3d-game-guide.ru.md?raw';
import { CROP_TOTAL, FARM, FIELD_HECTARES, formatNumber, LANDMARKS, STALKS_PER_TILE, WHEAT_TOTAL, type FieldQuality, type FieldStats, type LandmarkId } from './farm/data';

type Props = {
  stats: FieldStats | null;
  quality: FieldQuality;
  harvested: number;
  saved: boolean;
  onQuality: (quality: FieldQuality) => void;
  onVisit: (id: LandmarkId) => void;
  onMap: () => void;
  onReseed: () => void;
};

const controls = [
  ['Обзор вокруг точки', 'Перетаскивание / стрелки'],
  ['Приближение и отдаление', 'Колесо / щипок / + и −'],
  ['Перемещение камеры', 'W A S D'],
  ['Ускорение камеры', 'Shift + W A S D'],
  ['Сбор участка из 64 колосьев', 'Клик / касание'],
  ['Карта / руководство', 'M / H'],
  ['Осмотр / жатва', '1 / 2'],
  ['Фоторежим / выход', 'P / Esc'],
  ['Исходный ракурс', 'R'],
];

const chapters = guide.split('\n').filter((line) => line.startsWith('## ')).map((line) => line.slice(3));
const chapterId = (title: string) => `guide-chapter-${title.split('.')[0]}`;

export function Guide({ stats, quality, harvested, saved, onQuality, onVisit, onMap, onReseed }: Props) {
  const [tab, setTab] = useState<'play' | 'actions' | 'build'>('play');
  const [chapter, setChapter] = useState('1');
  const reader = useRef<HTMLDivElement>(null);
  function download() {
    const url = URL.createObjectURL(new Blob([guide], { type: 'text/markdown;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'Golden-Acres-3D-game-guide.ru.md';
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  return (
    <div className="guide">
      <div className="guide-nav-row">
        <nav className="guide-tabs" role="tablist" aria-label="Разделы руководства" onKeyDown={(event) => {
          if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
          event.preventDefault();
          const tabs = ['play', 'actions', 'build'] as const;
          const next = tabs[(tabs.indexOf(tab) + (event.key === 'ArrowRight' ? 1 : 2)) % tabs.length];
          setTab(next);
          event.currentTarget.querySelector<HTMLButtonElement>(`#guide-tab-${next}`)?.focus();
        }}>
          <button type="button" role="tab" id="guide-tab-play" tabIndex={tab === 'play' ? 0 : -1} aria-selected={tab === 'play'} aria-controls="guide-panel" onClick={() => setTab('play')}>Как играть</button>
          <button type="button" role="tab" id="guide-tab-actions" tabIndex={tab === 'actions' ? 0 : -1} aria-selected={tab === 'actions'} aria-controls="guide-panel" onClick={() => setTab('actions')}>Все действия</button>
          <button type="button" role="tab" id="guide-tab-build" tabIndex={tab === 'build' ? 0 : -1} aria-selected={tab === 'build'} aria-controls="guide-panel" onClick={() => setTab('build')}>Разработка</button>
        </nav>
        <button type="button" className="guide-download" onClick={download} title="Скачать полную инструкцию в Markdown"><ArrowDownToLine size={15}/><span>Скачать .md</span></button>
      </div>
      <div id="guide-panel" role="tabpanel" aria-labelledby={`guide-tab-${tab}`}>
        {tab === 'play' && <div className="guide-play">
          <section className="guide-intro"><p className="eyebrow">БОЛЬШЕ МЕСТА ДЛЯ ИССЛЕДОВАНИЙ</p><h3>Целое море пшеницы</h3><p>{formatNumber(WHEAT_TOTAL)} колоса, {FIELD_HECTARES.toFixed(1).replace('.', ',')} гектара и тихий вечер на ферме. Вблизи загружаются отдельные растения, вдали их заменяет легкий покров.</p></section>
          <ol className="guide-first-steps">
            <li><Map size={18}/><div><strong>Отправьтесь в поле</strong><p>Откройте карту, выберите «Всё поле» и нажмите на любое место. «Панорама поля» покажет всю плантацию.</p></div></li>
            <li><MousePointer2 size={18}/><div><strong>Осмотритесь</strong><p>Перетаскивайте сцену или двигайте камеру клавишами WASD. Удерживайте Shift, чтобы перемещаться быстрее.</p></div></li>
            <li><Wheat size={18}/><div><strong>Соберите первые колосья</strong><p>Один клик убирает участок 2 × 2 м: 64 колоса. Прогресс сохраняется; повторно собрать участок нельзя.</p></div></li>
          </ol>
          <button className="accent-button" type="button" onClick={onMap}><Map size={16}/> Открыть карту <ArrowUpRight size={14}/></button>
          <h4>Управление</h4>
          <div className="guide-controls">{controls.map(([action, key]) => <div key={action}><span>{action}</span><kbd>{key}</kbd></div>)}</div>
          <section className="guide-performance">
            <div className="guide-quality"><h4><Gauge size={16}/> Детализация поля</h4><select aria-label="Качество поля" value={quality} onChange={(e) => onQuality(e.target.value as FieldQuality)}><option value="auto">Авто</option><option value="low">Экономное</option><option value="high">Высокое</option></select></div>
            <p>Количество урожая всегда одинаковое. Настройка влияет только на дальность и плотность отрисовки.</p>
            <p className="guide-live-stats">{stats ? `Сейчас загружено ${formatNumber(stats.instances)} экземпляров в ${stats.chunks} чанках. Кэш: ${stats.cached} / ${stats.budget + 20}.` : 'Статистика появится после запуска 3D-сцены.'}</p>
          </section>
          <div className="guide-save-state"><Check size={15}/><p>{saved ? 'Урожай сохранен в этом браузере.' : 'Сохранить урожай не удалось. Проверьте настройки хранилища.'}<span>Собрано {formatNumber(harvested * STALKS_PER_TILE)} из {formatNumber(WHEAT_TOTAL)} колосьев; {formatNumber(harvested)} из {formatNumber(CROP_TOTAL)} участков.</span></p></div>
          <button type="button" className="reseed-link" onClick={onReseed}><RotateCcw size={14}/> Засеять поле заново</button>
          <p className="guide-note">Это интерактивный прототип. WASD перемещает камеру; персонаж, коллизии, инвентарь и ручное вождение пока не добавлены. Пошаговый план находится в «Разработке».</p>
        </div>}
        {tab === 'actions' && <div className="guide-action-list"><p className="guide-note">Выберите объект, чтобы перейти к нему. В карточке справа нажмите кнопку действия.</p>{LANDMARKS.map((id, i) => <section key={id}><span className="guide-action-number">{String(i + 1).padStart(2, '0')}</span><div><h3>{FARM[id].name}</h3><p>{FARM[id].description}</p><button type="button" className="guide-visit" onClick={() => onVisit(id)}>{id === 'wheat' ? 'Перейти к полю' : 'Посетить объект'}<ChevronRight size={13}/></button></div></section>)}</div>}
        {tab === 'build' && <div className="guide-build"><nav className="guide-toc" aria-label="Главы инструкции">{chapters.map((title) => <button key={title} type="button" aria-current={chapter === title.split('.')[0] ? 'location' : undefined} onClick={() => {
          setChapter(title.split('.')[0]);
          reader.current?.querySelector(`#${chapterId(title)}`)?.scrollIntoView({ behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth', block: 'start' });
        }}>{title}</button>)}</nav><div className="guide-reading" ref={reader} tabIndex={0} aria-label="Подробная инструкция по разработке"><Markdown components={{ h2: ({ children }) => <h2 id={chapterId(String(children))}>{children}</h2>, a: ({ href, children }) => <a href={href} target="_blank" rel="noreferrer">{children}</a> }}>{guide}</Markdown></div></div>}
      </div>
    </div>
  );
}