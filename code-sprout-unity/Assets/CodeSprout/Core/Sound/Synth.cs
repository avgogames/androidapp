using System;
using System.Collections.Generic;

namespace CodeSprout.Core.Sound
{
    /// <summary>Every sound in the game. All of them are synthesized, so there are no audio files.</summary>
    public enum Sfx
    {
        /// <summary>Soft button press.</summary>
        Tap,
        /// <summary>A block snaps into the program.</summary>
        Snap,
        /// <summary>A block is removed.</summary>
        Remove,
        /// <summary>Play pressed: a little rising "let's go".</summary>
        Go,
        /// <summary>Stop pressed.</summary>
        Halt,
        /// <summary>Sprout takes a step.</summary>
        Step,
        /// <summary>Sprout turns on the spot.</summary>
        Turn,
        /// <summary>A loop, condition or counter is checked.</summary>
        Check,
        /// <summary>A seed is picked up.</summary>
        Seed,
        /// <summary>A sprout is watered.</summary>
        Water,
        /// <summary>The On sprout handler starts.</summary>
        Event,
        /// <summary>Sprout walks into a hedge or pond.</summary>
        Bump,
        /// <summary>The run ended without solving the puzzle.</summary>
        Oops,
        /// <summary>Puzzle solved.</summary>
        Win,
        /// <summary>A star pops in on the result card.</summary>
        Star,
    }

    /// <summary>
    /// Tiny additive synthesizer for the sound effects. Pure C# (no UnityEngine), so the sounds are
    /// deterministic and unit tested; the game turns the samples into AudioClips at start-up.
    /// The palette is soft and toy-like: marimba and glockenspiel tones, short envelopes, no harsh
    /// buzzes, nothing loud. Everything sits in a C major pentatonic so overlapping sounds agree.
    /// </summary>
    public static class Synth
    {
        public const int SampleRate = 44100;

        // C major pentatonic notes (Hz).
        private const float C4 = 261.63f, D4 = 293.66f, E4 = 329.63f, G4 = 392.00f, A4 = 440.00f;
        private const float C5 = 523.25f, D5 = 587.33f, E5 = 659.25f, G5 = 783.99f, A5 = 880.00f;
        private const float C6 = 1046.50f, D6 = 1174.66f, E6 = 1318.51f, G6 = 1567.98f;

        public static IEnumerable<Sfx> All => (Sfx[])Enum.GetValues(typeof(Sfx));

        /// <summary>Renders one sound as mono samples in [-1, 1].</summary>
        public static float[] Render(Sfx sfx, int sampleRate = SampleRate)
        {
            var b = new Buffer(sampleRate);
            switch (sfx)
            {
                case Sfx.Tap:
                    b.Size(0.06f);
                    b.Tone(0, 0.05f, A5, A5 * 0.92f, 0.22f, Wave.Sine, 0.002f, 0.045f);
                    break;
                case Sfx.Snap:
                    b.Size(0.12f);
                    b.Marimba(0, G5, 0.5f, 0.09f);
                    b.Noise(0, 0.012f, 0.08f, 3000, 1);
                    break;
                case Sfx.Remove:
                    b.Size(0.18f);
                    b.Tone(0, 0.16f, E5, C5 * 0.8f, 0.3f, Wave.Triangle, 0.004f, 0.14f);
                    break;
                case Sfx.Go:
                    b.Size(0.28f);
                    b.Marimba(0, C5, 0.38f, 0.12f);
                    b.Marimba(0.07f, E5, 0.38f, 0.12f);
                    b.Marimba(0.14f, G5, 0.45f, 0.14f);
                    break;
                case Sfx.Halt:
                    b.Size(0.22f);
                    b.Marimba(0, G4, 0.4f, 0.1f);
                    b.Marimba(0.08f, C4, 0.4f, 0.13f);
                    break;
                case Sfx.Step:
                    // A soft padded footfall: low knock plus a breath of noise.
                    b.Size(0.11f);
                    b.Tone(0, 0.09f, 190, 120, 0.42f, Wave.Sine, 0.002f, 0.08f);
                    b.Noise(0, 0.05f, 0.09f, 900, 7);
                    break;
                case Sfx.Turn:
                    b.Size(0.13f);
                    b.Tone(0, 0.12f, D5, A5, 0.16f, Wave.Sine, 0.01f, 0.1f);
                    b.Tone(0, 0.12f, D5 * 2, A5 * 2, 0.04f, Wave.Sine, 0.01f, 0.1f);
                    break;
                case Sfx.Check:
                    b.Size(0.06f);
                    b.Glock(0, E6, 0.12f, 0.05f);
                    break;
                case Sfx.Seed:
                    b.Size(0.34f);
                    b.Glock(0, E6, 0.32f, 0.2f);
                    b.Glock(0.07f, G6, 0.3f, 0.25f);
                    break;
                case Sfx.Water:
                    // Splash, then a few bubbles rising.
                    b.Size(0.5f);
                    b.Noise(0, 0.22f, 0.22f, 2200, 11);
                    var rng = new Random(5);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.04f + i * 0.055f + (float)rng.NextDouble() * 0.02f;
                        float f = 500 + 120 * i + (float)rng.NextDouble() * 80;
                        b.Tone(at, 0.05f, f, f * 1.8f, 0.3f, Wave.Sine, 0.003f, 0.045f);
                    }
                    break;
                case Sfx.Event:
                    b.Size(0.3f);
                    b.Glock(0, C6, 0.22f, 0.15f);
                    b.Glock(0.06f, E6, 0.22f, 0.15f);
                    b.Glock(0.12f, G6, 0.22f, 0.18f);
                    break;
                case Sfx.Bump:
                    // A friendly "boing" with a cushioned thud, not a crash.
                    b.Size(0.36f);
                    b.Tone(0, 0.12f, 150, 70, 0.5f, Wave.Sine, 0.002f, 0.11f);
                    b.Tone(0.02f, 0.32f, 300, 210, 0.22f, Wave.Sine, 0.005f, 0.3f, vibrato: 18, vibratoDepth: 0.06f);
                    b.Noise(0, 0.06f, 0.1f, 600, 3);
                    break;
                case Sfx.Oops:
                    b.Size(0.55f);
                    b.Marimba(0, E5, 0.38f, 0.18f);
                    b.Marimba(0.17f, C5, 0.38f, 0.3f);
                    break;
                case Sfx.Win:
                    b.Size(1.15f);
                    float[] notes = { C5, E5, G5, C6 };
                    for (int i = 0; i < notes.Length; i++) b.Marimba(i * 0.1f, notes[i], 0.4f, 0.25f);
                    b.Marimba(0.42f, E6 / 2, 0.22f, 0.6f);
                    b.Glock(0.42f, C6 * 2, 0.12f, 0.6f);
                    b.Marimba(0.42f, C5, 0.25f, 0.6f);
                    b.Marimba(0.42f, G5, 0.25f, 0.6f);
                    break;
                case Sfx.Star:
                    b.Size(0.42f);
                    b.Glock(0, G6, 0.28f, 0.3f);
                    b.Glock(0.03f, D6 * 2, 0.08f, 0.25f);
                    break;
            }
            return b.Finish();
        }

        // ------------------------------------------------------------ building blocks

        private enum Wave { Sine, Triangle }

        private sealed class Buffer
        {
            private readonly int rate;
            private float[] data = new float[0];

            public Buffer(int rate) { this.rate = rate; }

            public void Size(float seconds) => data = new float[(int)(seconds * rate)];

            /// <summary>A gliding tone with an attack/decay envelope.</summary>
            public void Tone(float at, float length, float fromHz, float toHz, float gain, Wave wave,
                float attack, float decay, float vibrato = 0, float vibratoDepth = 0)
            {
                int start = (int)(at * rate), n = (int)(length * rate);
                double phase = 0;
                for (int i = 0; i < n && start + i < data.Length; i++)
                {
                    float t = (float)i / rate;
                    float k = n <= 1 ? 1 : (float)i / (n - 1);
                    float f = fromHz * (float)Math.Pow(toHz / fromHz, k);
                    if (vibrato > 0) f *= 1 + vibratoDepth * (float)Math.Sin(2 * Math.PI * vibrato * t);
                    phase += 2 * Math.PI * f / rate;
                    float s = wave == Wave.Sine ? (float)Math.Sin(phase) : Triangle(phase);
                    data[start + i] += s * gain * Envelope(t, length, attack, decay);
                }
            }

            /// <summary>Wooden bar: fundamental plus the 4th partial, which dies away fast.</summary>
            public void Marimba(float at, float hz, float gain, float decay)
            {
                Partial(at, hz, gain, decay);
                Partial(at, hz * 4f, gain * 0.18f, decay * 0.25f);
                Partial(at, hz * 10f, gain * 0.04f, decay * 0.08f);
            }

            /// <summary>Metal bar: bright, inharmonic overtones, long ring.</summary>
            public void Glock(float at, float hz, float gain, float decay)
            {
                Partial(at, hz, gain, decay);
                Partial(at, hz * 2.76f, gain * 0.25f, decay * 0.5f);
                Partial(at, hz * 5.4f, gain * 0.08f, decay * 0.25f);
            }

            private void Partial(float at, float hz, float gain, float decay)
            {
                int start = (int)(at * rate);
                int n = Math.Min(data.Length - start, (int)(decay * 6 * rate));
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / rate;
                    float attack = Math.Min(1f, t / 0.002f);
                    data[start + i] += (float)Math.Sin(2 * Math.PI * hz * t) * gain * attack * (float)Math.Exp(-t / decay);
                }
            }

            /// <summary>Low-passed noise burst for footsteps and splashes.</summary>
            public void Noise(float at, float length, float gain, float cutoffHz, int seed)
            {
                var rng = new Random(seed);
                int start = (int)(at * rate), n = (int)(length * rate);
                float alpha = (float)(1 - Math.Exp(-2 * Math.PI * cutoffHz / rate));
                float y = 0;
                for (int i = 0; i < n && start + i < data.Length; i++)
                {
                    float t = (float)i / rate;
                    y += alpha * ((float)rng.NextDouble() * 2 - 1 - y);
                    data[start + i] += y * gain * 2.5f * Envelope(t, length, 0.002f, length * 0.6f);
                }
            }

            private static float Envelope(float t, float length, float attack, float decay)
            {
                float a = attack <= 0 ? 1 : Math.Min(1f, t / attack);
                float d = (float)Math.Exp(-Math.Max(0, t - attack) / Math.Max(0.001f, decay / 3));
                float tail = Math.Min(1f, Math.Max(0, length - t) / 0.004f);
                return a * d * tail;
            }

            private static float Triangle(double phase)
            {
                double x = phase / (2 * Math.PI);
                x -= Math.Floor(x);
                return (float)(x < 0.5 ? 4 * x - 1 : 3 - 4 * x);
            }

            /// <summary>Soft-clips, keeps peaks below 0.9 and fades the last few ms to avoid clicks.</summary>
            public float[] Finish()
            {
                float peak = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = (float)Math.Tanh(data[i]);
                    peak = Math.Max(peak, Math.Abs(data[i]));
                }
                float scale = peak > 0.9f ? 0.9f / peak : 1f;
                int fade = Math.Min(data.Length, rate / 200);
                for (int i = 0; i < data.Length; i++)
                {
                    float f = i >= data.Length - fade ? (float)(data.Length - 1 - i) / fade : 1f;
                    data[i] *= scale * f;
                }
                return data;
            }
        }

        /// <summary>16-bit mono WAV bytes, for previewing sounds outside Unity.</summary>
        public static byte[] ToWav(float[] samples, int sampleRate = SampleRate)
        {
            using (var stream = new System.IO.MemoryStream())
            using (var w = new System.IO.BinaryWriter(stream))
            {
                int bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(sampleRate); w.Write(sampleRate * 2);
                w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var s in samples) w.Write((short)Math.Round(Math.Max(-1, Math.Min(1, s)) * 32767));
                w.Flush();
                return stream.ToArray();
            }
        }
    }
}
