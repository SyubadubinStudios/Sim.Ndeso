using Blitz.Net.Audio;
using Blitz.Net.Audio.OpenAL;
using SimNdeso.Core.Models;

namespace SimNdeso.Engine.Audio;

/// <summary>
/// Procedural Nusantara soundscape powered by Blitz.Net.Audio &amp; OpenAL:
/// synthesizes a warm pentatonic Pelog Javanese Gamelan loop and custom SFX
/// (bamboo Kentongan, Gong Ageng, construction mallet, ghost howl, UFO warble)
/// with zero external audio file dependencies and graceful silent fallback.
/// </summary>
public sealed class VillageAudioEngine : IDisposable
{
    public const int SampleRate = 44100;

    public AudioMixer Mixer { get; }
    private IAudioOutput? _output;
    private readonly Dictionary<SimSoundCue, AudioClip> _sfx = [];
    private AudioClip? _gamelanMusic;
    private bool _muted;
    private bool _musicEnabled = true;

    public bool IsMuted
    {
        get => _muted;
        set
        {
            _muted = value;
            Mixer.Master.Volume = _muted ? 0f : 0.85f;
        }
    }

    public bool MusicEnabled
    {
        get => _musicEnabled;
        set
        {
            _musicEnabled = value;
            Mixer.Music.Volume = _musicEnabled ? 0.34f : 0f;
        }
    }

    public VillageAudioEngine(bool enableHardwareOutput = true)
    {
        Mixer = new AudioMixer(SampleRate, maxVoices: 32, masterLimiter: true);
        Mixer.Master.Volume = 0.85f;
        Mixer.Music.Volume = 0.34f;
        Mixer.Sfx.Volume = 0.78f;

        BakeSoundBank();

        if (enableHardwareOutput)
        {
            try
            {
                _output = OpenALAudioOutput.CreateOrFallback(Mixer);
            }
            catch
            {
                _output = null;
            }
        }

        if (_gamelanMusic is not null)
        {
            Mixer.PlayMusic(_gamelanMusic, crossfadeSeconds: 1.5f, volume: 0.65f, loop: true);
        }
    }

    public void PlayCue(SimSoundCue cue)
    {
        if (_muted || cue == SimSoundCue.None) return;
        if (_sfx.TryGetValue(cue, out var clip))
        {
            float pitch = cue is SimSoundCue.Build or SimSoundCue.Coin or SimSoundCue.Click
                ? 0.94f + Random.Shared.NextSingle() * 0.12f
                : 1f;
            Mixer.Play(clip, volume: 0.8f, pan: 0f, pitch: pitch, loop: false, bus: Mixer.Sfx);
        }
    }

    private void BakeSoundBank()
    {
        _sfx[SimSoundCue.Build] = SynthesizeBuildThud();
        _sfx[SimSoundCue.Bulldoze] = SfxSynth.Generate(SfxPreset.Explosion, seed: 42, sampleRate: SampleRate);
        _sfx[SimSoundCue.Coin] = SynthesizeBrassCoin();
        _sfx[SimSoundCue.Kentongan] = SynthesizeKentongan();
        _sfx[SimSoundCue.GamelanGong] = SynthesizeGong(110f, 2.4f);
        _sfx[SimSoundCue.GhostHowl] = SynthesizeGhostHowl();
        _sfx[SimSoundCue.GhostBanish] = SynthesizeBanishChord();
        _sfx[SimSoundCue.UfoHum] = SynthesizeUfoWarble();
        _sfx[SimSoundCue.DisasterAlarm] = SynthesizeKentongan(urgent: true);
        _sfx[SimSoundCue.Click] = SfxSynth.Generate(SfxPreset.Blip, seed: 7, sampleRate: SampleRate);
        _sfx[SimSoundCue.ElectionFanfare] = SynthesizeFanfare();
        _gamelanMusic = SynthesizePelogGamelanLoop();
    }

    private static AudioClip SynthesizeKentongan(bool urgent = false)
    {
        float dur = urgent ? 1.05f : 0.72f;
        int frames = (int)(SampleRate * dur);
        var buf = new float[frames];
        float[] strikes = urgent ? [0.0f, 0.14f, 0.28f, 0.48f, 0.62f, 0.76f] : [0.0f, 0.17f, 0.34f];

        foreach (float start in strikes)
        {
            int s0 = (int)(start * SampleRate);
            int len = (int)(0.16f * SampleRate);
            for (int i = 0; i < len && s0 + i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float env = MathF.Exp(-t * 28f);
                // Hollow bamboo cavity resonance (dominant 540Hz + woody 1180Hz overtone)
                float sample = (MathF.Sin(2f * MathF.PI * 540f * t) * 0.75f
                              + MathF.Sin(2f * MathF.PI * 1185f * t) * 0.35f * MathF.Exp(-t * 45f)) * env;
                buf[s0 + i] += sample * 0.65f;
            }
        }
        return new AudioClip(buf, 1, SampleRate, "Kentongan").Normalize(0.85f);
    }

    private static AudioClip SynthesizeGong(float baseHz, float duration)
    {
        int frames = (int)(SampleRate * duration);
        var buf = new float[frames];
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 45f) * MathF.Exp(-t * 1.45f);
            float ombak = 1f + 0.22f * MathF.Sin(2f * MathF.PI * 3.2f * t); // Characteristic Javanese gong shimmer ("ombak")
            float sig = MathF.Sin(2f * MathF.PI * baseHz * t) * 0.7f
                      + MathF.Sin(2f * MathF.PI * baseHz * 1.52f * t) * 0.28f
                      + MathF.Sin(2f * MathF.PI * baseHz * 2.13f * t) * 0.16f * MathF.Exp(-t * 3.5f);
            buf[i] = sig * env * ombak * 0.65f;
        }
        return new AudioClip(buf, 1, SampleRate, "GongAgeng").Normalize(0.82f);
    }

    private static AudioClip SynthesizeBuildThud()
    {
        int frames = (int)(SampleRate * 0.22f);
        var buf = new float[frames];
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)SampleRate;
            float freq = 180f + 220f * MathF.Exp(-t * 32f);
            float thud = MathF.Sin(2f * MathF.PI * freq * t) * MathF.Exp(-t * 22f);
            float chime = MathF.Sin(2f * MathF.PI * 587f * t) * MathF.Exp(-t * 16f) * 0.35f;
            buf[i] = (thud * 0.65f + chime) * 0.7f;
        }
        return new AudioClip(buf, 1, SampleRate, "Build").Normalize(0.75f);
    }

    private static AudioClip SynthesizeBrassCoin()
    {
        int frames = (int)(SampleRate * 0.32f);
        var buf = new float[frames];
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)SampleRate;
            float f = t < 0.08f ? 880f : 1174.6f;
            float env = MathF.Exp(-t * 11f);
            buf[i] = (MathF.Sin(2f * MathF.PI * f * t) + 0.3f * MathF.Sin(2f * MathF.PI * f * 2f * t)) * env * 0.45f;
        }
        return new AudioClip(buf, 1, SampleRate, "Coin").Normalize(0.7f);
    }

    private static AudioClip SynthesizeGhostHowl()
    {
        int frames = (int)(SampleRate * 1.15f);
        var buf = new float[frames];
        float phase = 0f;
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Sin(MathF.PI * (t / 1.15f)) * MathF.Exp(-t * 0.7f);
            float freq = 520f - 170f * t + 28f * MathF.Sin(2f * MathF.PI * 6.5f * t);
            phase += 2f * MathF.PI * freq / SampleRate;
            buf[i] = (MathF.Sin(phase) * 0.7f + MathF.Sin(phase * 2.02f) * 0.2f) * env * 0.55f;
        }
        return new AudioClip(buf, 1, SampleRate, "GhostHowl").Normalize(0.72f);
    }

    private static AudioClip SynthesizeBanishChord()
    {
        // Pelog ascending sparkle
        float[] notes = [329.6f, 392.0f, 493.9f, 659.3f];
        int frames = (int)(SampleRate * 0.85f);
        var buf = new float[frames];
        for (int n = 0; n < notes.Length; n++)
        {
            int s0 = (int)(n * 0.09f * SampleRate);
            for (int i = s0; i < frames; i++)
            {
                float t = (i - s0) / (float)SampleRate;
                float env = MathF.Exp(-t * 5.5f);
                buf[i] += MathF.Sin(2f * MathF.PI * notes[n] * t) * env * 0.32f;
            }
        }
        return new AudioClip(buf, 1, SampleRate, "Banish").Normalize(0.75f);
    }

    private static AudioClip SynthesizeUfoWarble()
    {
        int frames = (int)(SampleRate * 1.3f);
        var buf = new float[frames];
        float phase = 0f;
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Sin(MathF.PI * t / 1.3f);
            float freq = 340f + 165f * MathF.Sin(2f * MathF.PI * 4.5f * t);
            phase += 2f * MathF.PI * freq / SampleRate;
            buf[i] = MathF.Sin(phase) * env * 0.5f;
        }
        return new AudioClip(buf, 1, SampleRate, "Ufo").Normalize(0.7f);
    }

    private static AudioClip SynthesizeFanfare()
    {
        float[] notes = [293.7f, 329.6f, 440f, 587.3f, 659.3f];
        int frames = (int)(SampleRate * 1.3f);
        var buf = new float[frames];
        for (int n = 0; n < notes.Length; n++)
        {
            int s0 = (int)(n * 0.16f * SampleRate);
            for (int i = s0; i < frames; i++)
            {
                float t = (i - s0) / (float)SampleRate;
                float env = MathF.Exp(-t * 3.8f);
                buf[i] += (MathF.Sin(2f * MathF.PI * notes[n] * t) + 0.3f * MathF.Sin(2f * MathF.PI * notes[n] * 2f * t)) * env * 0.32f;
            }
        }
        return new AudioClip(buf, 1, SampleRate, "Fanfare").Normalize(0.8f);
    }

    /// <summary>
    /// Synthesizes a serene 12-second seamless stereo Javanese Pelog Gamelan ambient loop
    /// (Saron metallophone melody + warm Bonang harmony + deep Kempul/Gong accents).
    /// </summary>
    private static AudioClip SynthesizePelogGamelanLoop()
    {
        const float seconds = 12.0f;
        int frames = (int)(SampleRate * seconds);
        var stereo = new float[frames * 2];

        // Javanese Pelog Bem approximate pentatonic pitches (Hz): 1=D4, 2=Eb4, 3=F4, 5=A4, 6=Bb4, 1'=D5
        float[] pelog = [293.66f, 311.13f, 349.23f, 440.00f, 466.16f, 587.33f, 622.25f];
        int[] melody = [0, 2, 3, 2, 4, 3, 2, 0,  3, 4, 5, 4, 3, 2, 1, 0,
                        2, 3, 5, 3, 4, 2, 3, 0,  5, 4, 3, 2, 3, 1, 2, 0];

        float stepDur = seconds / melody.Length;
        for (int s = 0; s < melody.Length; s++)
        {
            float hz = pelog[melody[s]];
            int startFrame = (int)(s * stepDur * SampleRate);
            int noteLen = (int)(0.95f * SampleRate);
            float pan = (s % 2 == 0) ? 0.38f : 0.62f;

            for (int i = 0; i < noteLen; i++)
            {
                int f = (startFrame + i) % frames;
                float t = i / (float)SampleRate;
                float env = MathF.Min(1f, t * 140f) * MathF.Exp(-t * 3.8f);
                // Metallic bronze bar overtone ratio (1.0 + 2.76 inharmonic shimmer)
                float v = (MathF.Sin(2f * MathF.PI * hz * t) * 0.72f
                         + MathF.Sin(2f * MathF.PI * hz * 2.0f * t) * 0.18f
                         + MathF.Sin(2f * MathF.PI * hz * 2.76f * t) * 0.08f * MathF.Exp(-t * 12f)) * env * 0.24f;
                stereo[f * 2] += v * (1f - pan);
                stereo[f * 2 + 1] += v * pan;
            }

            // Kempul / Gong low resonance every 8 steps
            if (s % 8 == 0)
            {
                float gongHz = (s == 0) ? 146.83f : 220.0f;
                int gongLen = (int)(2.8f * SampleRate);
                for (int i = 0; i < gongLen; i++)
                {
                    int f = (startFrame + i) % frames;
                    float t = i / (float)SampleRate;
                    float env = MathF.Min(1f, t * 30f) * MathF.Exp(-t * 1.15f);
                    float shimmer = 1f + 0.15f * MathF.Sin(2f * MathF.PI * 2.6f * t);
                    float g = MathF.Sin(2f * MathF.PI * gongHz * t) * env * shimmer * 0.22f;
                    stereo[f * 2] += g;
                    stereo[f * 2 + 1] += g;
                }
            }
        }

        return new AudioClip(stereo, 2, SampleRate, "GamelanPelogLoop").Normalize(0.62f);
    }

    public void Dispose()
    {
        _output?.Dispose();
    }
}
