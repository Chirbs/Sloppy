export type FarmSound = { chime: (harvest?: boolean) => void; stop: () => void };

export async function startFarmSound(): Promise<FarmSound> {
  const audio = new AudioContext();
  try { await audio.resume(); } catch (error) { void audio.close(); throw error; }
  const volume = audio.createGain();
  volume.gain.setValueAtTime(0, audio.currentTime);
  volume.gain.linearRampToValueAtTime(0.25, audio.currentTime + 0.35);
  volume.connect(audio.destination);
  const noise = audio.createBuffer(1, audio.sampleRate * 4, audio.sampleRate);
  const data = noise.getChannelData(0);
  let value = 0;
  for (let i = 0; i < data.length; i++) {
    value = 0.973 * value + (Math.random() * 2 - 1) * 0.065;
    data[i] = value * Math.min(1, i / 930, (data.length - i) / 930);
  }
  const drift = audio.createBufferSource();
  drift.buffer = noise;
  drift.loop = true;
  const filter = audio.createBiquadFilter();
  filter.type = 'lowpass';
  filter.frequency.value = 470;
  const wind = audio.createGain();
  wind.gain.value = 0.37;
  drift.connect(filter).connect(wind).connect(volume);
  drift.start();

  function note(start: number, frequency: number, end: number, gain: number, length: number, type: OscillatorType = 'sine') {
    const tone = audio.createOscillator();
    const envelope = audio.createGain();
    tone.type = type;
    tone.frequency.setValueAtTime(frequency, start);
    tone.frequency.exponentialRampToValueAtTime(end, start + length * 0.86);
    envelope.gain.setValueAtTime(0.0001, start);
    envelope.gain.exponentialRampToValueAtTime(gain, start + Math.min(0.025, length * 0.22));
    envelope.gain.exponentialRampToValueAtTime(0.0001, start + length);
    tone.connect(envelope).connect(volume);
    tone.start(start);
    tone.stop(start + length + 0.015);
    tone.onended = () => { tone.disconnect(); envelope.disconnect(); };
  }
  let timer = 0;
  const birds = () => {
    const at = audio.currentTime;
    const pitch = 1330 + Math.random() * 1000;
    for (let i = 0; i < 3; i++) note(at + i * 0.23, pitch * (1 + i * 0.09), pitch * 1.29, 0.063 - i * 0.013, 0.148);
    timer = window.setTimeout(birds, 3800 + Math.random() * 7200);
  };
  timer = window.setTimeout(birds, 1200);
  return {
    chime(harvest) {
      const at = audio.currentTime;
      note(at, harvest ? 525 : 392, harvest ? 524 : 362, 0.14, 0.17, 'triangle');
      if (harvest) note(at + 0.085, 784, 779, 0.12, 0.22, 'triangle');
    },
    stop() {
      window.clearTimeout(timer);
      volume.gain.cancelScheduledValues(audio.currentTime);
      volume.gain.setTargetAtTime(0, audio.currentTime, 0.035);
      window.setTimeout(() => { if (audio.state !== 'closed') void audio.close(); }, 160);
    },
  };
}