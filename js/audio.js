export class AudioEngine {
  constructor() {
    this.ctx = null;
    this.analyser = null;
    this.masterGain = null;
    this.freqData = null;

    this.audioEl = new Audio();
    this.audioEl.crossOrigin = 'anonymous';
    this.mediaSource = null;
    this.currentUrl = null;
    this.hasSong = false;

    this.volume = 0.75;
    this.demoRunning = false;
    this.demoStyle = 'electro';
    this.lastStepIndex = -1;
  }

  ensureContext() {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      this.ctx = new AudioCtx();
      this.analyser = this.ctx.createAnalyser();
      this.analyser.fftSize = 128;
      this.analyser.smoothingTimeConstant = 0.78;
      this.freqData = new Uint8Array(this.analyser.frequencyBinCount);

      this.masterGain = this.ctx.createGain();
      this.masterGain.gain.value = this.volume;

      this.analyser.connect(this.masterGain);
      this.masterGain.connect(this.ctx.destination);
    }
    if (this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
  }

  setVolume(v) {
    this.volume = Math.max(0, Math.min(1, v));
    if (this.masterGain) {
      this.masterGain.gain.setTargetAtTime(this.volume, this.ctx.currentTime, 0.02);
    }
  }

  loadFile(file) {
    this.ensureContext();
    if (this.currentUrl) {
      URL.revokeObjectURL(this.currentUrl);
    }
    this.currentUrl = URL.createObjectURL(file);
    this.audioEl.src = this.currentUrl;
    this.audioEl.load();

    if (!this.mediaSource) {
      this.mediaSource = this.ctx.createMediaElementSource(this.audioEl);
      this.mediaSource.connect(this.analyser);
    }

    this.hasSong = true;
    this.demoRunning = false;
    return this.audioEl.play();
  }

  toggleSongPlayback() {
    if (!this.hasSong) return false;
    this.ensureContext();
    if (this.audioEl.paused) {
      this.demoRunning = false;
      this.audioEl.play();
      return true;
    }
    this.audioEl.pause();
    return false;
  }

  toggleDemoBeat() {
    this.ensureContext();
    this.demoRunning = !this.demoRunning;
    if (this.demoRunning && this.hasSong && !this.audioEl.paused) {
      this.audioEl.pause();
    }
    this.lastStepIndex = -1;
    return this.demoRunning;
  }

  setDemoStyle(style) {
    this.demoStyle = style;
  }

  // Triggered from the main animation loop with totalBeatCount (float)
  updateDemoSynth(totalBeats) {
    if (!this.demoRunning || !this.ctx) return;
    // 4 steps per beat (16th notes)
    const step = Math.floor(totalBeats * 4);
    if (step === this.lastStepIndex) return;
    this.lastStepIndex = step;

    const s = ((step % 16) + 16) % 16;
    const now = this.ctx.currentTime;

    if (this.demoStyle === 'electro') {
      if (s % 4 === 0) this.playKick(now, 150, 0.24);
      if (s === 4 || s === 12) this.playClap(now, 0.14);
      if (s % 2 === 1) this.playHat(now, 0.05);
      const notes = [55, 0, 55, 65.4, 73.4, 0, 65.4, 0, 55, 0, 82.4, 0, 73.4, 0, 65.4, 0];
      if (notes[s]) this.playBass(now, notes[s], 0.16, 'sawtooth');
    } else if (this.demoStyle === 'hyperpop') {
      if (s === 0 || s === 3 || s === 8 || s === 10 || s === 14) this.playKick(now, 180, 0.2);
      if (s === 4 || s === 12) this.playClap(now, 0.18);
      if (s % 2 === 0) this.playHat(now, 0.06);
      const notes = [110, 146.8, 0, 164.8, 196, 0, 146.8, 164.8, 110, 0, 220, 196, 164.8, 0, 146.8, 130.8];
      if (notes[s]) this.playBass(now, notes[s], 0.12, 'square');
    } else if (this.demoStyle === 'lofi') {
      if (s === 0 || s === 10) this.playKick(now, 110, 0.22);
      if (s === 4 || s === 12) this.playClap(now, 0.09);
      if (s % 4 === 2) this.playHat(now, 0.03);
      const notes = [65.4, 0, 0, 0, 82.4, 0, 0, 0, 73.4, 0, 0, 0, 98, 0, 0, 0];
      if (notes[s]) this.playBass(now, notes[s], 0.35, 'triangle');
    } else {
      // funk
      if (s === 0 || s === 6 || s === 10) this.playKick(now, 135, 0.22);
      if (s === 4 || s === 12) this.playClap(now, 0.15);
      if (s % 2 === 0) this.playHat(now, 0.045);
      const notes = [73.4, 0, 82.4, 0, 98, 0, 73.4, 82.4, 110, 0, 98, 0, 82.4, 0, 73.4, 65.4];
      if (notes[s]) this.playBass(now, notes[s], 0.14, 'sawtooth');
    }
  }

  playKick(time, startFreq, dur) {
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.frequency.setValueAtTime(startFreq, time);
    osc.frequency.exponentialRampToValueAtTime(38, time + dur);
    gain.gain.setValueAtTime(0.65, time);
    gain.gain.exponentialRampToValueAtTime(0.001, time + dur);
    osc.connect(gain);
    gain.connect(this.analyser);
    osc.start(time);
    osc.stop(time + dur + 0.02);
  }

  playClap(time, dur) {
    const bufferSize = Math.floor(this.ctx.sampleRate * dur);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      data[i] = (Math.random() * 2 - 1) * Math.exp(-i / (bufferSize * 0.35));
    }
    const noise = this.ctx.createBufferSource();
    noise.buffer = buffer;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.value = 1400;

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.32, time);
    gain.gain.exponentialRampToValueAtTime(0.001, time + dur);

    noise.connect(filter);
    filter.connect(gain);
    gain.connect(this.analyser);
    noise.start(time);
  }

  playHat(time, dur) {
    const bufferSize = Math.floor(this.ctx.sampleRate * dur);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      data[i] = (Math.random() * 2 - 1) * Math.exp(-i / (bufferSize * 0.25));
    }
    const noise = this.ctx.createBufferSource();
    noise.buffer = buffer;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'highpass';
    filter.frequency.value = 6500;

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.16, time);
    gain.gain.exponentialRampToValueAtTime(0.001, time + dur);

    noise.connect(filter);
    filter.connect(gain);
    gain.connect(this.analyser);
    noise.start(time);
  }

  playBass(time, freq, dur, type = 'sawtooth') {
    const osc = this.ctx.createOscillator();
    const filter = this.ctx.createBiquadFilter();
    const gain = this.ctx.createGain();

    osc.type = type;
    osc.frequency.setValueAtTime(freq, time);
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(900, time);
    filter.frequency.exponentialRampToValueAtTime(260, time + dur);

    gain.gain.setValueAtTime(0.24, time);
    gain.gain.exponentialRampToValueAtTime(0.001, time + dur);

    osc.connect(filter);
    filter.connect(gain);
    gain.connect(this.analyser);
    osc.start(time);
    osc.stop(time + dur + 0.02);
  }

  getMetrics(beatPulse) {
    if (this.analyser && this.freqData && (this.demoRunning || (this.hasSong && !this.audioEl.paused))) {
      this.analyser.getByteFrequencyData(this.freqData);
      let bass = 0;
      let mid = 0;
      let treble = 0;
      const len = this.freqData.length;
      for (let i = 0; i < len; i++) {
        const v = this.freqData[i] / 255;
        if (i < 8) bass += v;
        else if (i < 28) mid += v;
        else treble += v;
      }
      bass /= 8;
      mid /= 20;
      treble /= Math.max(1, len - 28);
      return {
        bass,
        mid,
        treble,
        overall: bass * 0.5 + mid * 0.35 + treble * 0.15,
        bins: this.freqData
      };
    }

    // Fallback synthetic beat energy when no audio is playing
    const fakeBins = new Uint8Array(48);
    for (let i = 0; i < fakeBins.length; i++) {
      const wave = 0.5 + 0.5 * Math.sin(i * 0.45 + performance.now() * 0.006);
      fakeBins[i] = Math.floor((beatPulse * 0.75 + wave * 0.25) * 190);
    }
    return {
      bass: beatPulse * 0.8,
      mid: beatPulse * 0.55,
      treble: beatPulse * 0.4,
      overall: beatPulse * 0.65,
      bins: fakeBins
    };
  }
}
