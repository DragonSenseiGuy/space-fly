using System;
using UnityEngine;

namespace Spacefly
{
    /// <summary>
    /// Synthesizes every sound at runtime so the project has no audio assets,
    /// licensing dependencies, or import settings to manage.
    /// </summary>
    public sealed class SpaceflyAudio : MonoBehaviour
    {
        private AudioSource ambientSource;
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioSource boostSource;

        private AudioClip[] chimes;
        private AudioClip perfectClip;
        private AudioClip dustClip;
        private AudioClip missClip;
        private AudioClip hitClip;
        private AudioClip clickClip;
        private AudioClip beepClip;
        private AudioClip goClip;
        private AudioClip finishClip;

        private float boostTarget;
        private float boostLevel;
        private bool built;

        private const int SfxRate = 44100;
        private const int MusicRate = 22050;

        public void Build()
        {
            if (built) return;
            built = true;

            ambientSource = MakeSource("Space Ambient", true, 0.34f);
            musicSource = MakeSource("Space Music", true, 0.20f);
            boostSource = MakeSource("Boost Hum", true, 0f);
            sfxSource = MakeSource("Space SFX", false, 1f);

            ambientSource.clip = BuildAmbientLoop();
            musicSource.clip = BuildMusicLoop();
            boostSource.clip = BuildBoostLoop();
            ambientSource.Play();
            musicSource.Play();
            boostSource.Play();

            chimes = new AudioClip[8];
            int[] notes = { 69, 72, 74, 76, 79, 81, 84, 86 };
            for (int i = 0; i < chimes.Length; i++)
            {
                chimes[i] = BuildBellClip("Ring Chime " + (i + 1), Midi(notes[i]), 0.65f, 0.75f);
            }
            perfectClip = BuildPerfectClip();
            dustClip = BuildDustClip();
            missClip = BuildMissClip();
            hitClip = BuildHitClip();
            clickClip = BuildClickClip();
            beepClip = BuildBeepClip("Countdown Beep", 660f, 0.16f);
            goClip = BuildBeepClip("Go Beep", 990f, 0.42f);
            finishClip = BuildFinishClip();
            AudioListener.volume = 1f;
        }

        public void SetMuted(bool muted)
        {
            AudioListener.volume = muted ? 0f : 1f;
        }

        public void SetBoostLevel(float level)
        {
            boostTarget = Mathf.Clamp01(level);
        }

        public void PlayChime(int combo)
        {
            if (chimes == null) return;
            int index = Mathf.Clamp(combo - 1, 0, chimes.Length - 1);
            sfxSource.PlayOneShot(chimes[index], 0.88f);
        }

        public void PlayPerfect()
        {
            if (perfectClip != null) sfxSource.PlayOneShot(perfectClip, 0.72f);
        }

        public void PlayDust()
        {
            if (dustClip != null) sfxSource.PlayOneShot(dustClip, 0.62f);
        }

        public void PlayMiss()
        {
            if (missClip != null) sfxSource.PlayOneShot(missClip, 0.68f);
        }

        public void PlayHit()
        {
            if (hitClip != null) sfxSource.PlayOneShot(hitClip, 0.88f);
        }

        public void PlayClick()
        {
            if (clickClip != null) sfxSource.PlayOneShot(clickClip, 0.62f);
        }

        public void PlayBeep()
        {
            if (beepClip != null) sfxSource.PlayOneShot(beepClip, 0.65f);
        }

        public void PlayGo()
        {
            if (goClip != null) sfxSource.PlayOneShot(goClip, 0.78f);
        }

        public void PlayFinish()
        {
            if (finishClip != null) sfxSource.PlayOneShot(finishClip, 0.85f);
        }

        private void Update()
        {
            if (!built) return;
            float target = boostTarget;
            boostLevel = Mathf.MoveTowards(boostLevel, target, Time.unscaledDeltaTime * 5f);
            if (boostSource != null)
            {
                boostSource.volume = boostLevel * 0.26f;
                boostSource.pitch = 0.82f + boostLevel * 0.38f;
            }
            if (ambientSource != null) ambientSource.volume = 0.34f - boostLevel * 0.08f;
        }

        private AudioSource MakeSource(string name, bool loop, float volume)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = volume;
            source.reverbZoneMix = 0f;
            return source;
        }

        private static float Midi(int note)
        {
            return 440f * Mathf.Pow(2f, (note - 69) / 12f);
        }

        private AudioClip BuildAmbientLoop()
        {
            float duration = 12f;
            int samples = (int)(duration * MusicRate);
            float[] data = new float[samples];
            float[] freqs = { 55f, 82.5f, 110f, 165f, 220f, 330f, 440f };
            float[] amps = { 0.30f, 0.22f, 0.20f, 0.12f, 0.10f, 0.06f, 0.035f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)MusicRate;
                float sample = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float lfo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (k + 1) * t / duration + k * 1.7f);
                    sample += Mathf.Sin(2f * Mathf.PI * freqs[k] * t + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.25f * t)) * amps[k] * lfo;
                }
                float air = Mathf.Sin(2f * Mathf.PI * 1320f * t) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3f * t / duration)) * 0.008f;
                data[i] = sample + air;
            }
            Normalize(data, 0.55f);
            return MakeClip("Space Ambient Loop", data, MusicRate);
        }

        private AudioClip BuildMusicLoop()
        {
            float bpm = 90f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            int bars = 8;
            float duration = bar * bars;
            int samples = (int)Math.Round(duration * MusicRate);
            float[] data = new float[samples];

            int[][] chords =
            {
                new[] { 45, 57, 60, 64 },
                new[] { 41, 53, 57, 60 },
                new[] { 48, 55, 60, 64 },
                new[] { 43, 55, 59, 62 }
            };
            int[] arpOrderA = { 1, 2, 3, 2, 1, 3, 2, 3 };
            int[] arpOrderB = { 1, 3, 2, 3, 1, 2, 3, 2 };

            for (int b = 0; b < bars; b++)
            {
                int chordIndex = b % 4;
                float barStart = b * bar;
                int[] chord = chords[chordIndex];
                bool secondPass = b >= 4;
                int[] arpOrder = secondPass ? arpOrderB : arpOrderA;
                AddBass(data, MusicRate, barStart, chord[0], 2.0f, 0.30f);
                for (int n = 1; n < 4; n++)
                {
                    AddPad(data, MusicRate, barStart, bar, Midi(chord[n]), 0.115f, chordIndex * 0.4f + n);
                    AddPad(data, MusicRate, barStart, bar, Midi(chord[n] + 12), 0.045f, chordIndex * 0.3f + n + 2f);
                }
                for (int step = 0; step < 8; step++)
                {
                    int note = chord[arpOrder[step]];
                    if (step == 3 || step == 7 || (secondPass && step == 5)) note += 12;
                    AddPluck(data, MusicRate, barStart + step * beat * 0.5f, Midi(note), 0.55f, secondPass ? 0.22f : 0.20f);
                }
                AddSoftPulse(data, MusicRate, barStart, beat, 0.09f);
                AddSoftPulse(data, MusicRate, barStart + beat * 2f, beat, 0.07f);
            }

            Normalize(data, 0.58f);
            FadeEdges(data, MusicRate, 0.02f, 0.03f);
            return MakeClip("Space Music Loop", data, MusicRate);
        }

        private AudioClip BuildBoostLoop()
        {
            float duration = 1.6f;
            int samples = (int)(duration * MusicRate);
            float[] data = new float[samples];
            System.Random random = new System.Random(991);
            float noise = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)MusicRate;
                float tremolo = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 5f * t);
                float hum = Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.16f
                    + Mathf.Sin(2f * Mathf.PI * 247.5f * t) * 0.08f;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                noise = noise * 0.82f + white * 0.18f;
                data[i] = (hum + noise * 0.20f) * tremolo;
            }
            Normalize(data, 0.55f);
            FadeEdges(data, MusicRate, 0.05f, 0.05f);
            return MakeClip("Boost Hum Loop", data, MusicRate);
        }

        private AudioClip BuildBellClip(string name, float frequency, float duration, float peak)
        {
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            AddBell(data, SfxRate, 0f, frequency, duration, peak);
            Normalize(data, peak);
            return MakeClip(name, data, SfxRate);
        }

        private AudioClip BuildPerfectClip()
        {
            float duration = 0.85f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            AddBell(data, SfxRate, 0f, Midi(81), 0.8f, 0.5f);
            AddBell(data, SfxRate, 0.06f, Midi(88), 0.7f, 0.36f);
            AddBell(data, SfxRate, 0.12f, Midi(93), 0.6f, 0.22f);
            Normalize(data, 0.72f);
            return MakeClip("Perfect Chime", data, SfxRate);
        }

        private AudioClip BuildDustClip()
        {
            float duration = 0.34f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            AddBell(data, SfxRate, 0f, Midi(84), 0.3f, 0.55f);
            AddBell(data, SfxRate, 0.035f, Midi(88), 0.28f, 0.42f);
            AddBell(data, SfxRate, 0.07f, Midi(93), 0.25f, 0.25f);
            Normalize(data, 0.62f);
            return MakeClip("Stardust Sparkle", data, SfxRate);
        }

        private AudioClip BuildMissClip()
        {
            float duration = 0.5f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            System.Random random = new System.Random(441);
            float noise = 0f;
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SfxRate;
                float u = t / duration;
                float freq = Mathf.Lerp(150f, 68f, u * u);
                phase += 2f * Mathf.PI * freq / SfxRate;
                float env = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t * 80f);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                noise = noise * 0.90f + white * 0.10f;
                data[i] = (Mathf.Sin(phase) * 0.65f + noise * 0.30f) * env;
            }
            Normalize(data, 0.65f);
            return MakeClip("Miss Thud", data, SfxRate);
        }

        private AudioClip BuildHitClip()
        {
            float duration = 0.65f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            System.Random random = new System.Random(773);
            float noise = 0f;
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SfxRate;
                float u = t / duration;
                float freq = Mathf.Lerp(105f, 42f, Mathf.Sqrt(u));
                phase += 2f * Mathf.PI * freq / SfxRate;
                float env = Mathf.Exp(-t * 5.2f) * Mathf.Clamp01(t * 120f);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                noise = noise * 0.76f + white * 0.24f;
                float crunch = Mathf.Sign(noise) * Mathf.Sqrt(Mathf.Abs(noise));
                data[i] = (Mathf.Sin(phase) * 0.62f + crunch * 0.36f * Mathf.Exp(-t * 8f)) * env;
            }
            Normalize(data, 0.78f);
            return MakeClip("Debris Hit", data, SfxRate);
        }

        private AudioClip BuildClickClip()
        {
            float duration = 0.14f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SfxRate;
                float env = Mathf.Exp(-t * 34f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.6f
                    + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.3f) * env;
            }
            Normalize(data, 0.62f);
            return MakeClip("UI Click", data, SfxRate);
        }

        private AudioClip BuildBeepClip(string name, float frequency, float duration)
        {
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SfxRate;
                float attack = Mathf.Clamp01(t * 180f);
                float release = Mathf.Clamp01((duration - t) * 26f);
                float env = attack * release;
                data[i] = (Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.7f
                    + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.18f) * env;
            }
            Normalize(data, 0.62f);
            return MakeClip(name, data, SfxRate);
        }

        private AudioClip BuildFinishClip()
        {
            float duration = 2.0f;
            int samples = (int)(duration * SfxRate);
            float[] data = new float[samples];
            int[] notes = { 69, 72, 76, 81, 84, 88, 93 };
            for (int i = 0; i < notes.Length; i++)
            {
                AddBell(data, SfxRate, i * 0.16f, Midi(notes[i]), 0.9f, 0.32f + i * 0.025f);
            }
            AddPad(data, SfxRate, 0f, 2.0f, Midi(57), 0.10f, 0f);
            AddPad(data, SfxRate, 0f, 2.0f, Midi(64), 0.08f, 1f);
            AddPad(data, SfxRate, 0f, 2.0f, Midi(69), 0.08f, 2f);
            Normalize(data, 0.78f);
            return MakeClip("Run Complete Fanfare", data, SfxRate);
        }

        private static void AddBell(float[] data, int rate, float start, float frequency, float duration, float amplitude)
        {
            int startIndex = Mathf.Max(0, (int)(start * rate));
            int length = Mathf.Min((int)(duration * rate), data.Length - startIndex);
            float[] partials = { 1f, 2.005f, 3.01f, 4.12f, 5.43f };
            float[] amps = { 1f, 0.42f, 0.22f, 0.12f, 0.06f };
            float[] decays = { 5.0f, 7.5f, 10f, 13f, 17f };
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float attack = Mathf.Clamp01(t * 260f);
                float sample = 0f;
                for (int p = 0; p < partials.Length; p++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * partials[p] * t) * amps[p] * Mathf.Exp(-t * decays[p]);
                }
                data[startIndex + i] += sample * attack * amplitude;
            }
        }

        private static void AddPluck(float[] data, int rate, float start, float frequency, float duration, float amplitude)
        {
            int startIndex = Mathf.Max(0, (int)(start * rate));
            int length = Mathf.Min((int)(duration * rate), data.Length - startIndex);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float attack = Mathf.Clamp01(t * 220f);
                float env = Mathf.Exp(-t * 5.8f);
                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.70f
                    + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.22f * Mathf.Exp(-t * 9f)
                    + Mathf.Sin(2f * Mathf.PI * frequency * 3f * t) * 0.08f * Mathf.Exp(-t * 14f);
                data[startIndex + i] += sample * attack * env * amplitude;
            }
        }

        private static void AddPad(float[] data, int rate, float start, float duration, float frequency, float amplitude, float phaseOffset)
        {
            int startIndex = Mathf.Max(0, (int)(start * rate));
            int length = Mathf.Min((int)(duration * rate), data.Length - startIndex);
            float attack = Mathf.Min(0.55f, duration * 0.35f);
            float release = Mathf.Min(0.75f, duration * 0.35f);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t / attack) * Mathf.Clamp01((duration - t) / release);
                float vibrato = 1f + 0.0025f * Mathf.Sin(2f * Mathf.PI * 0.31f * t + phaseOffset);
                float sample = Mathf.Sin(2f * Mathf.PI * frequency * vibrato * t + phaseOffset) * 0.72f
                    + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t + phaseOffset * 1.3f) * 0.20f
                    + Mathf.Sin(2f * Mathf.PI * frequency * 3f * t + phaseOffset * 0.7f) * 0.07f;
                data[startIndex + i] += sample * env * amplitude;
            }
        }

        private static void AddBass(float[] data, int rate, float start, int midiNote, float duration, float amplitude)
        {
            float frequency = Midi(midiNote);
            int startIndex = Mathf.Max(0, (int)(start * rate));
            int length = Mathf.Min((int)(duration * rate), data.Length - startIndex);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((duration - t) * 5f) * Mathf.Exp(-t * 0.9f);
                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.8f
                    + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.18f;
                data[startIndex + i] += sample * env * amplitude;
            }
        }

        private static void AddSoftPulse(float[] data, int rate, float start, float beat, float amplitude)
        {
            int startIndex = Mathf.Max(0, (int)(start * rate));
            int length = Mathf.Min((int)(beat * rate), data.Length - startIndex);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 200f);
                data[startIndex + i] += Mathf.Sin(2f * Mathf.PI * 55f * t) * env * amplitude;
            }
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > max) max = a;
            }
            if (max <= 0.00001f) return;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        private static void FadeEdges(float[] data, int rate, float fadeIn, float fadeOut)
        {
            int inSamples = Mathf.Min(data.Length, (int)(fadeIn * rate));
            int outSamples = Mathf.Min(data.Length, (int)(fadeOut * rate));
            for (int i = 0; i < inSamples; i++) data[i] *= i / (float)inSamples;
            for (int i = 0; i < outSamples; i++) data[data.Length - 1 - i] *= i / (float)outSamples;
        }

        private static AudioClip MakeClip(string name, float[] data, int rate)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (chimes != null)
            {
                for (int i = 0; i < chimes.Length; i++) Destroy(chimes[i]);
            }
            Destroy(perfectClip);
            Destroy(dustClip);
            Destroy(missClip);
            Destroy(hitClip);
            Destroy(clickClip);
            Destroy(beepClip);
            Destroy(goClip);
            Destroy(finishClip);
        }
    }
}
