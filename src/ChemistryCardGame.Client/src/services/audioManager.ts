import type { AudioSettings } from '../types/game';

export type SfxEvent = 'place' | 'synthesize' | 'attack' | 'correct' | 'wrong' | 'win' | 'lose' | 'click';

const STORAGE_KEY = 'chem_card_audio_settings_v22';

/**
 * Presentation AudioManager: synthesizes non-copyrighted lab BGM & tactical SFX via Web Audio API,
 * supports independent BGM/SFX toggles + volume sliders, and persists preferences to localStorage.
 */
class AudioManager {
  private ctx: AudioContext | null = null;
  private bgmGain: GainNode | null = null;
  private bgmTimer: number | null = null;
  private settings: AudioSettings;

  constructor() {
    this.settings = this.loadFromStorage();
  }

  private loadFromStorage(): AudioSettings {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw) as Partial<AudioSettings>;
        return {
          bgmEnabled: parsed.bgmEnabled ?? true,
          sfxEnabled: parsed.sfxEnabled ?? true,
          bgmVolume: Math.min(1, Math.max(0, parsed.bgmVolume ?? 0.4)),
          sfxVolume: Math.min(1, Math.max(0, parsed.sfxVolume ?? 0.75)),
        };
      }
    } catch {
      // ignore corrupted localStorage and use defaults
    }
    return { bgmEnabled: true, sfxEnabled: true, bgmVolume: 0.4, sfxVolume: 0.75 };
  }

  public getSettings(): AudioSettings {
    return { ...this.settings };
  }

  public updateSettings(next: AudioSettings): void {
    this.settings = {
      bgmEnabled: next.bgmEnabled,
      sfxEnabled: next.sfxEnabled,
      bgmVolume: Math.min(1, Math.max(0, next.bgmVolume)),
      sfxVolume: Math.min(1, Math.max(0, next.sfxVolume)),
    };
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(this.settings));
    } catch {
      // ignore storage quota errors
    }
    if (this.bgmGain && this.ctx) {
      this.bgmGain.gain.setValueAtTime(
        this.settings.bgmEnabled ? this.settings.bgmVolume * 0.12 : 0,
        this.ctx.currentTime,
      );
    }
    if (this.settings.bgmEnabled) {
      this.ensureBgmLoop();
    } else {
      this.stopBgmLoop();
    }
  }

  private ensureContext(): AudioContext | null {
    if (typeof window === 'undefined') return null;
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return null;
      this.ctx = new AudioCtx();
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
    return this.ctx;
  }

  public unlockAndStartBgm(): void {
    const ctx = this.ensureContext();
    if (!ctx) return;
    if (this.settings.bgmEnabled) {
      this.ensureBgmLoop();
    }
  }

  private ensureBgmLoop(): void {
    const ctx = this.ensureContext();
    if (!ctx || this.bgmTimer !== null) return;
    if (!this.bgmGain) {
      this.bgmGain = ctx.createGain();
      this.bgmGain.connect(ctx.destination);
    }
    this.bgmGain.gain.setValueAtTime(this.settings.bgmEnabled ? this.settings.bgmVolume * 0.12 : 0, ctx.currentTime);

    const notes = [261.63, 329.63, 392.0, 493.88, 392.0, 329.63, 293.66, 349.23];
    let step = 0;
    const playStep = () => {
      if (!this.ctx || !this.bgmGain || !this.settings.bgmEnabled) return;
      const now = this.ctx.currentTime;
      const osc = this.ctx.createOscillator();
      const env = this.ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(notes[step % notes.length], now);
      env.gain.setValueAtTime(0.001, now);
      env.gain.exponentialRampToValueAtTime(0.35, now + 0.08);
      env.gain.exponentialRampToValueAtTime(0.001, now + 0.65);
      osc.connect(env);
      env.connect(this.bgmGain);
      osc.start(now);
      osc.stop(now + 0.7);
      step++;
    };

    playStep();
    this.bgmTimer = window.setInterval(playStep, 700);
  }

  private stopBgmLoop(): void {
    if (this.bgmTimer !== null) {
      window.clearInterval(this.bgmTimer);
      this.bgmTimer = null;
    }
  }

  public playSfx(event: SfxEvent): void {
    if (!this.settings.sfxEnabled || this.settings.sfxVolume <= 0) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    const now = ctx.currentTime;
    const gain = ctx.createGain();
    gain.gain.setValueAtTime(this.settings.sfxVolume * 0.25, now);
    gain.connect(ctx.destination);

    const tone = (freqStart: number, freqEnd: number, duration: number, type: OscillatorType = 'triangle', offset = 0) => {
      const osc = ctx.createOscillator();
      const env = ctx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freqStart, now + offset);
      osc.frequency.exponentialRampToValueAtTime(Math.max(40, freqEnd), now + offset + duration);
      env.gain.setValueAtTime(0.8, now + offset);
      env.gain.exponentialRampToValueAtTime(0.001, now + offset + duration);
      osc.connect(env);
      env.connect(gain);
      osc.start(now + offset);
      osc.stop(now + offset + duration + 0.02);
    };

    switch (event) {
      case 'place':
        tone(340, 520, 0.12, 'triangle');
        break;
      case 'synthesize':
        tone(440, 660, 0.14, 'sine', 0);
        tone(660, 880, 0.18, 'sine', 0.11);
        tone(880, 1174, 0.25, 'triangle', 0.22);
        break;
      case 'attack':
        tone(240, 80, 0.18, 'sawtooth');
        break;
      case 'correct':
        tone(523.25, 659.25, 0.12, 'sine', 0);
        tone(659.25, 783.99, 0.22, 'sine', 0.1);
        break;
      case 'wrong':
        tone(240, 140, 0.22, 'sawtooth');
        break;
      case 'win':
        tone(523.25, 659.25, 0.14, 'triangle', 0);
        tone(659.25, 783.99, 0.14, 'triangle', 0.14);
        tone(783.99, 1046.5, 0.35, 'triangle', 0.28);
        break;
      case 'lose':
        tone(392, 293, 0.2, 'sawtooth', 0);
        tone(293, 196, 0.35, 'sawtooth', 0.2);
        break;
      default:
        tone(520, 580, 0.05, 'sine');
        break;
    }
  }
}

export const audioManager = new AudioManager();
