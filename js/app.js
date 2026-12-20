import { SKINS, STAGE_THEMES } from './skins.js';
import { EMOTES, EMOTE_CATEGORIES } from './emotes.js';
import { AudioEngine } from './audio.js';
import { StageRenderer } from './renderer.js';

const TAU = Math.PI * 2;

const state = {
  skin: SKINS[0],
  emote: EMOTES[0],
  theme: STAGE_THEMES[0],
  selectedCategory: 'All',
  skinQuery: '',
  emoteQuery: '',
  animPlaying: true,
  autoChaos: false,
  queueRunning: false,
  queue: [],
  queueIndex: 0,
  queueBeatsPerEmote: 4,
  settings: {
    bpm: 124,
    speed: 1.0,
    chaos: 25,
    bounce: 65,
    smooth: 75,
    scale: 1.0,
    squad: 1,
    fxParticles: true,
    fxVisualizer: true,
    fxTrails: true,
    fxLights: true,
    fxCameraKick: true,
    fxMirror: false
  }
};

// DOM references
const el = {
  canvas: document.getElementById('stageCanvas'),
  beatDot: document.getElementById('beatDot'),
  bpmInput: document.getElementById('bpmInput'),
  bpmSlider: document.getElementById('bpmSlider'),
  bpmSliderVal: document.getElementById('bpmSliderVal'),
  tapTempoBtn: document.getElementById('tapTempoBtn'),
  syncBeatBtn: document.getElementById('syncBeatBtn'),
  autoChaosBtn: document.getElementById('autoChaosBtn'),
  randomComboBtn: document.getElementById('randomComboBtn'),
  recordBtn: document.getElementById('recordBtn'),
  recBadge: document.getElementById('recBadge'),
  exportPresetBtn: document.getElementById('exportPresetBtn'),
  importPresetInput: document.getElementById('importPresetInput'),

  skinSearch: document.getElementById('skinSearch'),
  skinGrid: document.getElementById('skinGrid'),
  emoteSearch: document.getElementById('emoteSearch'),
  emoteCategories: document.getElementById('emoteCategories'),
  emoteGrid: document.getElementById('emoteGrid'),
  emoteCount: document.getElementById('emoteCount'),
  themePills: document.getElementById('themePills'),

  activeSkinBadge: document.getElementById('activeSkinBadge'),
  activeEmoteBadge: document.getElementById('activeEmoteBadge'),
  playPauseAnimBtn: document.getElementById('playPauseAnimBtn'),
  burstFxBtn: document.getElementById('burstFxBtn'),
  prevEmoteBtn: document.getElementById('prevEmoteBtn'),
  nextEmoteBtn: document.getElementById('nextEmoteBtn'),

  songUpload: document.getElementById('songUpload'),
  demoBeatBtn: document.getElementById('demoBeatBtn'),
  demoStyleSelect: document.getElementById('demoStyleSelect'),
  audioPlayBtn: document.getElementById('audioPlayBtn'),
  trackTitle: document.getElementById('trackTitle'),
  trackSeek: document.getElementById('trackSeek'),
  trackTime: document.getElementById('trackTime'),
  volumeSlider: document.getElementById('volumeSlider'),

  queueBeatsSelect: document.getElementById('queueBeatsSelect'),
  queueToggleBtn: document.getElementById('queueToggleBtn'),
  queueClearBtn: document.getElementById('queueClearBtn'),
  choreoList: document.getElementById('choreoList'),

  speedSlider: document.getElementById('speedSlider'),
  speedVal: document.getElementById('speedVal'),
  chaosSlider: document.getElementById('chaosSlider'),
  chaosVal: document.getElementById('chaosVal'),
  bounceSlider: document.getElementById('bounceSlider'),
  bounceVal: document.getElementById('bounceVal'),
  smoothSlider: document.getElementById('smoothSlider'),
  smoothVal: document.getElementById('smoothVal'),
  scaleSlider: document.getElementById('scaleSlider'),
  scaleVal: document.getElementById('scaleVal'),
  squadSlider: document.getElementById('squadSlider'),
  squadVal: document.getElementById('squadVal'),

  fxParticles: document.getElementById('fxParticles'),
  fxVisualizer: document.getElementById('fxVisualizer'),
  fxTrails: document.getElementById('fxTrails'),
  fxLights: document.getElementById('fxLights'),
  fxCameraKick: document.getElementById('fxCameraKick'),
  fxMirror: document.getElementById('fxMirror'),

  toast: document.getElementById('toast')
};

const audio = new AudioEngine();
const renderer = new StageRenderer(el.canvas);

let toastTimer = null;
function showToast(msg) {
  el.toast.textContent = msg;
  el.toast.classList.add('show');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => el.toast.classList.remove('show'), 2200);
}

// Left Panel Tabs
document.querySelectorAll('[data-left-tab]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const target = btn.dataset.leftTab;
    document.querySelectorAll('[data-left-tab]').forEach((b) => b.classList.toggle('active', b === btn));
    document.getElementById('tab-skins').classList.toggle('active', target === 'skins');
    document.getElementById('tab-settings').classList.toggle('active', target === 'settings');
  });
});

// Render Skins
function renderSkins() {
  const q = state.skinQuery.trim().toLowerCase();
  const filtered = SKINS.filter(
    (s) => s.name.toLowerCase().includes(q) || s.tag.toLowerCase().includes(q)
  );
  el.skinGrid.innerHTML = '';
  for (const skin of filtered) {
    const card = document.createElement('button');
    card.type = 'button';
    card.className = `skin-card ${skin.id === state.skin.id ? 'active' : ''}`;
    card.innerHTML = `
      <div class="skin-swatch" style="background: linear-gradient(135deg, ${skin.primary}, ${skin.secondary})">
        <span>${skin.emoji}</span>
      </div>
      <div class="skin-name">${skin.name}</div>
      <div class="skin-tag">${skin.tag}</div>
    `;
    card.addEventListener('click', () => selectSkin(skin));
    el.skinGrid.appendChild(card);
  }
}

function selectSkin(skin) {
  state.skin = skin;
  el.activeSkinBadge.textContent = `${skin.emoji} ${skin.name}`;
  renderer.spawnBurst(renderer.width / 2, renderer.height * 0.55, skin.particles, 20);
  renderSkins();
}

// Render Categories & Emotes
function renderCategories() {
  el.emoteCategories.innerHTML = '';
  for (const cat of EMOTE_CATEGORIES) {
    const pill = document.createElement('button');
    pill.type = 'button';
    pill.className = `cat-pill ${cat === state.selectedCategory ? 'active' : ''}`;
    pill.textContent = cat;
    pill.addEventListener('click', () => {
      state.selectedCategory = cat;
      renderCategories();
      renderEmotes();
    });
    el.emoteCategories.appendChild(pill);
  }
}

function renderEmotes() {
  const q = state.emoteQuery.trim().toLowerCase();
  const filtered = EMOTES.filter((em) => {
    const catOk = state.selectedCategory === 'All' || em.category === state.selectedCategory;
    const textOk = em.name.toLowerCase().includes(q) || em.category.toLowerCase().includes(q);
    return catOk && textOk;
  });

  el.emoteCount.textContent = `${filtered.length}`;
  el.emoteGrid.innerHTML = '';

  for (const emote of filtered) {
    const card = document.createElement('div');
    card.className = `emote-card ${emote.id === state.emote.id ? 'active' : ''}`;
    card.innerHTML = `
      <div class="emote-top">
        <span class="emote-emoji">${emote.emoji}</span>
        <button type="button" class="queue-add-btn" title="Add to Choreography Queue">+ Queue</button>
      </div>
      <div class="emote-name">${emote.name}</div>
      <div class="emote-meta">
        <span class="emote-cat">${emote.category}</span>
      </div>
    `;
    card.addEventListener('click', (evt) => {
      if (evt.target.classList.contains('queue-add-btn')) return;
      selectEmote(emote);
    });
    card.querySelector('.queue-add-btn').addEventListener('click', (evt) => {
      evt.stopPropagation();
      addToQueue(emote);
    });
    el.emoteGrid.appendChild(card);
  }
}

function selectEmote(emote, quiet = false) {
  state.emote = emote;
  el.activeEmoteBadge.textContent = `${emote.emoji} ${emote.name}`;
  if (!quiet && state.settings.fxParticles) {
    renderer.spawnBurst(renderer.width / 2, renderer.height * 0.55, state.skin.particles, 14);
  }
  renderEmotes();
}

// Stage Themes
function renderThemes() {
  el.themePills.innerHTML = '';
  for (const theme of STAGE_THEMES) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = `theme-pill ${theme.id === state.theme.id ? 'active' : ''}`;
    btn.textContent = theme.name;
    btn.addEventListener('click', () => {
      state.theme = theme;
      renderThemes();
    });
    el.themePills.appendChild(btn);
  }
}

// Choreography Queue
function addToQueue(emote) {
  state.queue.push(emote);
  renderQueue();
  showToast(`Added "${emote.name}" to choreography`);
}

function renderQueue() {
  el.choreoList.innerHTML = '';
  if (state.queue.length === 0) {
    el.choreoList.innerHTML = '<span class="muted empty-hint">Queue is empty — click "+ Queue" on any emote to chain moves!</span>';
    return;
  }
  state.queue.forEach((em, idx) => {
    const chip = document.createElement('span');
    chip.className = `queue-chip ${state.queueRunning && idx === state.queueIndex ? 'current' : ''}`;
    chip.innerHTML = `${em.emoji} ${em.name} <button type="button" aria-label="Remove">×</button>`;
    chip.querySelector('button').addEventListener('click', () => {
      state.queue.splice(idx, 1);
      if (state.queueIndex >= state.queue.length) state.queueIndex = 0;
      renderQueue();
    });
    el.choreoList.appendChild(chip);
  });
}

// BPM & Tap Tempo
function setBpm(val) {
  const clamped = Math.max(40, Math.min(240, Math.round(Number(val) || 120)));
  state.settings.bpm = clamped;
  el.bpmInput.value = clamped;
  el.bpmSlider.value = clamped;
  el.bpmSliderVal.textContent = clamped;
}

const tapTimes = [];
function handleTapTempo() {
  const now = performance.now();
  if (tapTimes.length > 0 && now - tapTimes[tapTimes.length - 1] > 2200) {
    tapTimes.length = 0;
  }
  tapTimes.push(now);
  if (tapTimes.length > 6) tapTimes.shift();

  if (tapTimes.length >= 2) {
    let sum = 0;
    for (let i = 1; i < tapTimes.length; i++) {
      sum += tapTimes[i] - tapTimes[i - 1];
    }
    const avgMs = sum / (tapTimes.length - 1);
    const detected = Math.round(60000 / avgMs);
    setBpm(detected);
    showToast(`Tap Tempo: ${state.settings.bpm} BPM`);
  }
}

// Sync Sliders & Toggles
function syncUiFromState() {
  setBpm(state.settings.bpm);
  el.speedSlider.value = state.settings.speed;
  el.speedVal.textContent = `${state.settings.speed.toFixed(2)}x`;
  el.chaosSlider.value = state.settings.chaos;
  el.chaosVal.textContent = `${state.settings.chaos}%`;
  el.bounceSlider.value = state.settings.bounce;
  el.bounceVal.textContent = `${state.settings.bounce}%`;
  el.smoothSlider.value = state.settings.smooth;
  el.smoothVal.textContent = `${state.settings.smooth}%`;
  el.scaleSlider.value = state.settings.scale;
  el.scaleVal.textContent = `${state.settings.scale.toFixed(2)}x`;
  el.squadSlider.value = state.settings.squad;
  el.squadVal.textContent = `${state.settings.squad}`;

  el.fxParticles.checked = state.settings.fxParticles;
  el.fxVisualizer.checked = state.settings.fxVisualizer;
  el.fxTrails.checked = state.settings.fxTrails;
  el.fxLights.checked = state.settings.fxLights;
  el.fxCameraKick.checked = state.settings.fxCameraKick;
  el.fxMirror.checked = state.settings.fxMirror;

  el.activeSkinBadge.textContent = `${state.skin.emoji} ${state.skin.name}`;
  el.activeEmoteBadge.textContent = `${state.emote.emoji} ${state.emote.name}`;
}

el.bpmInput.addEventListener('change', (e) => setBpm(e.target.value));
el.bpmSlider.addEventListener('input', (e) => setBpm(e.target.value));
el.tapTempoBtn.addEventListener('click', handleTapTempo);

el.speedSlider.addEventListener('input', (e) => {
  state.settings.speed = parseFloat(e.target.value);
  el.speedVal.textContent = `${state.settings.speed.toFixed(2)}x`;
});
el.chaosSlider.addEventListener('input', (e) => {
  state.settings.chaos = parseInt(e.target.value, 10);
  el.chaosVal.textContent = `${state.settings.chaos}%`;
});
el.bounceSlider.addEventListener('input', (e) => {
  state.settings.bounce = parseInt(e.target.value, 10);
  el.bounceVal.textContent = `${state.settings.bounce}%`;
});
el.smoothSlider.addEventListener('input', (e) => {
  state.settings.smooth = parseInt(e.target.value, 10);
  el.smoothVal.textContent = `${state.settings.smooth}%`;
});
el.scaleSlider.addEventListener('input', (e) => {
  state.settings.scale = parseFloat(e.target.value);
  el.scaleVal.textContent = `${state.settings.scale.toFixed(2)}x`;
});
el.squadSlider.addEventListener('input', (e) => {
  state.settings.squad = parseInt(e.target.value, 10);
  el.squadVal.textContent = `${state.settings.squad}`;
});

['fxParticles', 'fxVisualizer', 'fxTrails', 'fxLights', 'fxCameraKick', 'fxMirror'].forEach((key) => {
  el[key].addEventListener('change', (e) => {
    state.settings[key] = e.target.checked;
  });
});

el.skinSearch.addEventListener('input', (e) => {
  state.skinQuery = e.target.value;
  renderSkins();
});

el.emoteSearch.addEventListener('input', (e) => {
  state.emoteQuery = e.target.value;
  renderEmotes();
});

// Auto-Chaos & Surprise Me
el.autoChaosBtn.addEventListener('click', () => {
  state.autoChaos = !state.autoChaos;
  el.autoChaosBtn.classList.toggle('active', state.autoChaos);
  el.autoChaosBtn.textContent = state.autoChaos ? '⚡ Auto-Chaos: On' : '⚡ Auto-Chaos: Off';
  if (state.autoChaos && state.queueRunning) {
    state.queueRunning = false;
    el.queueToggleBtn.textContent = '▶ Run Queue';
  }
  showToast(state.autoChaos ? 'Auto-Chaos enabled!' : 'Auto-Chaos disabled');
});

function randomizeCombo() {
  selectSkin(SKINS[Math.floor(Math.random() * SKINS.length)]);
  selectEmote(EMOTES[Math.floor(Math.random() * EMOTES.length)]);
  state.theme = STAGE_THEMES[Math.floor(Math.random() * STAGE_THEMES.length)];
  renderThemes();
  showToast(`Combo: ${state.skin.name} × ${state.emote.name}`);
}
el.randomComboBtn.addEventListener('click', randomizeCombo);

// Queue controls
el.queueBeatsSelect.addEventListener('change', (e) => {
  state.queueBeatsPerEmote = parseInt(e.target.value, 10);
});

el.queueToggleBtn.addEventListener('click', () => {
  if (state.queue.length === 0) {
    showToast('Add at least 1 emote to the queue first');
    return;
  }
  state.queueRunning = !state.queueRunning;
  if (state.queueRunning) {
    state.autoChaos = false;
    el.autoChaosBtn.classList.remove('active');
    el.autoChaosBtn.textContent = '⚡ Auto-Chaos: Off';
    selectEmote(state.queue[state.queueIndex % state.queue.length]);
  }
  el.queueToggleBtn.textContent = state.queueRunning ? '⏸ Pause Queue' : '▶ Run Queue';
  renderQueue();
});

el.queueClearBtn.addEventListener('click', () => {
  state.queue = [];
  state.queueIndex = 0;
  state.queueRunning = false;
  el.queueToggleBtn.textContent = '▶ Run Queue';
  renderQueue();
});

// Stage HUD Controls
el.playPauseAnimBtn.addEventListener('click', () => {
  state.animPlaying = !state.animPlaying;
  el.playPauseAnimBtn.textContent = state.animPlaying ? '⏸' : '▶';
});

el.burstFxBtn.addEventListener('click', () => {
  renderer.spawnBurst(renderer.width / 2, renderer.height * 0.45, state.skin.particles, 36);
});

function stepEmote(dir) {
  const idx = EMOTES.findIndex((em) => em.id === state.emote.id);
  const next = (idx + dir + EMOTES.length) % EMOTES.length;
  selectEmote(EMOTES[next]);
}
el.prevEmoteBtn.addEventListener('click', () => stepEmote(-1));
el.nextEmoteBtn.addEventListener('click', () => stepEmote(1));

// Audio Controls
el.songUpload.addEventListener('change', async (e) => {
  const file = e.target.files?.[0];
  if (!file) return;
  try {
    await audio.loadFile(file);
    el.trackTitle.textContent = file.name;
    el.audioPlayBtn.disabled = false;
    el.trackSeek.disabled = false;
    el.audioPlayBtn.textContent = '⏸';
    el.demoBeatBtn.textContent = '🎹 Demo Beat: Off';
    showToast(`Playing: ${file.name}`);
  } catch {
    showToast('Could not play that audio file');
  }
});

el.audioPlayBtn.addEventListener('click', () => {
  const playing = audio.toggleSongPlayback();
  el.audioPlayBtn.textContent = playing ? '⏸' : '▶';
  if (playing) el.demoBeatBtn.textContent = '🎹 Demo Beat: Off';
});

el.demoBeatBtn.addEventListener('click', () => {
  const running = audio.toggleDemoBeat();
  el.demoBeatBtn.textContent = running ? '🎹 Demo Beat: On' : '🎹 Demo Beat: Off';
  if (running) {
    el.audioPlayBtn.textContent = '▶';
    showToast(`Demo Beat (${audio.demoStyle}) synced to ${state.settings.bpm} BPM`);
  }
});

el.demoStyleSelect.addEventListener('change', (e) => {
  audio.setDemoStyle(e.target.value);
});

el.volumeSlider.addEventListener('input', (e) => {
  audio.setVolume(parseFloat(e.target.value));
});

el.trackSeek.addEventListener('input', (e) => {
  if (!audio.hasSong || !audio.audioEl.duration) return;
  audio.audioEl.currentTime = (parseFloat(e.target.value) / 100) * audio.audioEl.duration;
});

function formatTime(sec) {
  if (!isFinite(sec)) return '0:00';
  const m = Math.floor(sec / 60);
  const s = Math.floor(sec % 60).toString().padStart(2, '0');
  return `${m}:${s}`;
}

audio.audioEl.addEventListener('timeupdate', () => {
  if (!audio.audioEl.duration) return;
  el.trackSeek.value = (audio.audioEl.currentTime / audio.audioEl.duration) * 100;
  el.trackTime.textContent = formatTime(audio.audioEl.currentTime);
});

// Save & Load Preset JSON
el.exportPresetBtn.addEventListener('click', () => {
  const payload = {
    skinId: state.skin.id,
    emoteId: state.emote.id,
    themeId: state.theme.id,
    settings: state.settings,
    queueIds: state.queue.map((e) => e.id),
    queueBeatsPerEmote: state.queueBeatsPerEmote
  };
  const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `animation-hub-preset-${state.skin.id}.json`;
  a.click();
  URL.revokeObjectURL(url);
  showToast('Preset exported as JSON');
});

el.importPresetInput.addEventListener('change', async (e) => {
  const file = e.target.files?.[0];
  if (!file) return;
  try {
    const data = JSON.parse(await file.text());
    const foundSkin = SKINS.find((s) => s.id === data.skinId);
    const foundEmote = EMOTES.find((em) => em.id === data.emoteId);
    const foundTheme = STAGE_THEMES.find((t) => t.id === data.themeId);
    if (foundSkin) state.skin = foundSkin;
    if (foundEmote) state.emote = foundEmote;
    if (foundTheme) state.theme = foundTheme;
    if (data.settings) Object.assign(state.settings, data.settings);
    if (Array.isArray(data.queueIds)) {
      state.queue = data.queueIds.map((id) => EMOTES.find((em) => em.id === id)).filter(Boolean);
    }
    if (data.queueBeatsPerEmote) {
      state.queueBeatsPerEmote = data.queueBeatsPerEmote;
      el.queueBeatsSelect.value = String(state.queueBeatsPerEmote);
    }
    syncUiFromState();
    renderSkins();
    renderEmotes();
    renderThemes();
    renderQueue();
    showToast('Preset loaded!');
  } catch {
    showToast('Invalid preset JSON file');
  }
  e.target.value = '';
});

// WebM Canvas Recorder
let mediaRecorder = null;
let recordedChunks = [];

el.recordBtn.addEventListener('click', () => {
  if (mediaRecorder && mediaRecorder.state === 'recording') {
    mediaRecorder.stop();
    return;
  }
  if (!el.canvas.captureStream || typeof MediaRecorder === 'undefined') {
    showToast('Video recording is not supported in this browser');
    return;
  }
  const stream = el.canvas.captureStream(60);
  recordedChunks = [];
  mediaRecorder = new MediaRecorder(stream, { mimeType: 'video/webm' });
  mediaRecorder.ondataavailable = (ev) => {
    if (ev.data.size > 0) recordedChunks.push(ev.data);
  };
  mediaRecorder.onstop = () => {
    el.recordBtn.classList.remove('btn-recording');
    el.recordBtn.textContent = '⏺ Record';
    el.recBadge.classList.add('hidden');
    const blob = new Blob(recordedChunks, { type: 'video/webm' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `animation-hub-${Date.now()}.webm`;
    a.click();
    URL.revokeObjectURL(url);
    showToast('Saved WebM animation recording!');
  };
  mediaRecorder.start();
  el.recordBtn.classList.add('btn-recording');
  el.recordBtn.textContent = '⏹ Stop Rec';
  el.recBadge.classList.remove('hidden');
  showToast('Recording stage at 60 FPS...');
});

// Keyboard shortcuts
window.addEventListener('keydown', (e) => {
  if (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT') return;
  if (e.code === 'Space') {
    e.preventDefault();
    el.playPauseAnimBtn.click();
  } else if (e.key === 't' || e.key === 'T') {
    handleTapTempo();
  } else if (e.key === 'b' || e.key === 'B') {
    syncDownbeat();
  } else if (e.key === 'r' || e.key === 'R') {
    randomizeCombo();
  } else if (e.key === 'f' || e.key === 'F') {
    el.burstFxBtn.click();
  } else if (e.key === 'ArrowRight') {
    stepEmote(1);
  } else if (e.key === 'ArrowLeft') {
    stepEmote(-1);
  }
});

// Main Beat-Synced Animation Loop
let lastTime = performance.now();
let totalBeats = 0;
let lastWholeBeat = -1;

function syncDownbeat() {
  totalBeats = Math.round(totalBeats);
  lastWholeBeat = Math.floor(totalBeats) - 1;
  showToast('Beat synced to downbeat');
}
el.syncBeatBtn.addEventListener('click', syncDownbeat);

function onBeat(beatNumber) {
  el.beatDot.classList.add('pulse');
  setTimeout(() => el.beatDot.classList.remove('pulse'), 110);

  if (state.queueRunning && state.queue.length > 0) {
    if (beatNumber % state.queueBeatsPerEmote === 0) {
      state.queueIndex = (state.queueIndex + 1) % state.queue.length;
      selectEmote(state.queue[state.queueIndex], true);
      renderQueue();
    }
  } else if (state.autoChaos && beatNumber % 4 === 0) {
    const next = EMOTES[Math.floor(Math.random() * EMOTES.length)];
    selectEmote(next, true);
  }
}

function tick(now) {
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;

  if (state.animPlaying) {
    const beatsPerSecond = (state.settings.bpm / 60) * state.settings.speed;
    totalBeats += dt * beatsPerSecond;
  }

  audio.updateDemoSynth(totalBeats);

  const wholeBeat = Math.floor(totalBeats);
  if (wholeBeat !== lastWholeBeat && state.animPlaying) {
    lastWholeBeat = wholeBeat;
    onBeat(wholeBeat);
  }

  const beatFrac = totalBeats - Math.floor(totalBeats);
  const beatPulse = Math.pow(1 - beatFrac, 3);
  const beatPhase = totalBeats * TAU;
  const metrics = audio.getMetrics(beatPulse);

  renderer.render(state, metrics, beatPhase, beatPulse, dt);
  requestAnimationFrame(tick);
}

// Initialize
syncUiFromState();
renderSkins();
renderCategories();
renderEmotes();
renderThemes();
renderQueue();
requestAnimationFrame(tick);
