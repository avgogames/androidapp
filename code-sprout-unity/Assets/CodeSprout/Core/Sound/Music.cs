using System;

namespace CodeSprout.Core.Sound
{
    /// <summary>
    /// The background tune: an original, calm garden loop in C major, synthesized in code.
    /// Eight bars at 92 BPM (about 21 seconds), built from a soft bass, a warm pad, a marimba
    /// melody and a faint shaker. Notes that ring past the end wrap around to the start, so the
    /// loop has no seam. Kept quiet and steady so it never competes with the sound effects.
    /// </summary>
    public static class Music
    {
        public const int Bpm = 92;
        public const int Bars = 8;
        public const int BeatsPerBar = 4;

        public static float BeatSeconds => 60f / Bpm;
        public static float LengthSeconds => Bars * BeatsPerBar * BeatSeconds;

        // MIDI note numbers. Chords: C, Am, F, G, C, Am, Dm, G.
        private static readonly int[][] Chords =
        {
            new[] { 48, 60, 64, 67 }, new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 43, 55, 59, 62 },
            new[] { 48, 60, 64, 67 }, new[] { 45, 57, 60, 64 }, new[] { 38, 57, 62, 65 }, new[] { 43, 55, 59, 62 },
        };

        // Melody as (beat, midi, beats). Mostly pentatonic, with plenty of rests.
        private static readonly float[,] Melody =
        {
            { 0, 76, 1 }, { 1, 79, 0.5f }, { 1.5f, 76, 0.5f }, { 2, 74, 1 }, { 3, 72, 1 },
            { 4, 72, 1.5f }, { 5.5f, 74, 0.5f }, { 6, 76, 2 },
            { 8, 77, 1 }, { 9, 76, 0.5f }, { 9.5f, 74, 0.5f }, { 10, 72, 1 }, { 11, 69, 1 },
            { 12, 71, 1 }, { 13, 74, 1 }, { 14, 79, 2 },
            { 16, 76, 1 }, { 17, 79, 0.5f }, { 17.5f, 81, 0.5f }, { 18, 79, 1 }, { 19, 76, 1 },
            { 20, 72, 1.5f }, { 21.5f, 74, 0.5f }, { 22, 76, 2 },
            { 24, 74, 1 }, { 25, 77, 1 }, { 26, 76, 0.5f }, { 26.5f, 74, 0.5f }, { 27, 72, 1 },
            { 28, 71, 1 }, { 29, 74, 1 }, { 30, 72, 2 },
        };

        private static float Hz(float midi) => 440f * (float)Math.Pow(2, (midi - 69) / 12.0);

        /// <summary>Renders one seamless loop as mono samples.</summary>
        public static float[] Render(int sampleRate = Synth.SampleRate)
        {
            int length = (int)Math.Round(LengthSeconds * sampleRate);
            var data = new float[length];
            float beat = BeatSeconds;

            for (int bar = 0; bar < Bars; bar++)
            {
                var chord = Chords[bar];
                float barStart = bar * BeatsPerBar * beat;

                // Bass: root on beat 1, fifth-ish answer on beat 3.
                AddNote(data, sampleRate, barStart, Hz(chord[0]), 0.2f, beat * 1.8f, Voice.Bass);
                AddNote(data, sampleRate, barStart + 2 * beat, Hz(chord[0] + 7), 0.14f, beat * 1.6f, Voice.Bass);

                // Pad: the three upper notes, slow swell over the whole bar.
                for (int i = 1; i < chord.Length; i++)
                    AddNote(data, sampleRate, barStart, Hz(chord[i]), 0.035f, BeatsPerBar * beat, Voice.Pad);

                // Gentle arpeggio on the off-beats.
                for (int i = 0; i < 4; i++)
                    AddNote(data, sampleRate, barStart + (i + 0.5f) * beat, Hz(chord[1 + i % 3] + 12), 0.045f, beat * 0.9f, Voice.Bell);

                // Shaker on every eighth note, softer on the beat.
                for (int i = 0; i < 8; i++)
                    AddShaker(data, sampleRate, barStart + i * 0.5f * beat, i % 2 == 1 ? 0.03f : 0.015f, bar * 8 + i);
            }

            for (int i = 0; i < Melody.GetLength(0); i++)
                AddNote(data, sampleRate, Melody[i, 0] * beat, Hz(Melody[i, 1]), 0.16f, Melody[i, 2] * beat, Voice.Marimba);

            float peak = 0;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (float)Math.Tanh(data[i] * 1.2);
                peak = Math.Max(peak, Math.Abs(data[i]));
            }
            float scale = peak > 0 ? 0.7f / peak : 1f;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;
            return data;
        }

        private enum Voice { Bass, Pad, Marimba, Bell }

        private static void AddNote(float[] data, int rate, float at, float hz, float gain, float seconds, Voice voice)
        {
            int start = (int)(at * rate);
            float ring = voice == Voice.Pad ? seconds + 0.6f : voice == Voice.Bass ? seconds + 0.2f : seconds + 1.2f;
            int n = (int)(ring * rate);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                double w = 2 * Math.PI * hz * t;
                float s, env;
                switch (voice)
                {
                    case Voice.Bass:
                        s = (float)(Math.Sin(w) + 0.25 * Math.Sin(2 * w));
                        env = Math.Min(1f, t / 0.01f) * (float)Math.Exp(-t / (seconds * 0.6f));
                        break;
                    case Voice.Pad:
                        // Two slightly detuned sines for warmth; slow in, slow out.
                        s = (float)(Math.Sin(w) + Math.Sin(w * 1.003) + 0.3 * Math.Sin(2 * w));
                        float attack = Math.Min(1f, t / 0.8f);
                        float release = t > seconds ? (float)Math.Exp(-(t - seconds) / 0.2f) : 1f;
                        env = attack * release;
                        break;
                    case Voice.Bell:
                        s = (float)(Math.Sin(w) + 0.2 * Math.Sin(2.76 * w) * Math.Exp(-t / 0.1));
                        env = Math.Min(1f, t / 0.003f) * (float)Math.Exp(-t / 0.35f);
                        break;
                    default: // Marimba
                        s = (float)(Math.Sin(w) + 0.15 * Math.Sin(4 * w) * Math.Exp(-t / 0.06));
                        env = Math.Min(1f, t / 0.003f) * (float)Math.Exp(-t / Math.Min(0.6f, seconds * 0.7f + 0.15f));
                        break;
                }
                // Wrap around so the loop is seamless.
                data[(start + i) % data.Length] += s * gain * env;
            }
        }

        private static void AddShaker(float[] data, int rate, float at, float gain, int seed)
        {
            var rng = new Random(1000 + seed);
            int start = (int)(at * rate), n = (int)(0.06f * rate);
            float hp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float x = (float)rng.NextDouble() * 2 - 1;
                hp = 0.85f * (hp + x - prev); // high-pass for a light "tss"
                prev = x;
                float env = Math.Min(1f, t / 0.004f) * (float)Math.Exp(-t / 0.018f);
                data[(start + i) % data.Length] += hp * gain * env;
            }
        }
    }
}
