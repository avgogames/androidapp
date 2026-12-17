using System;
using System.IO;
using CodeSprout.Core.Sound;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class SynthTests
    {
        [Test]
        public void EverySoundIsShortQuietAndClickFree()
        {
            foreach (var sfx in Synth.All)
            {
                var s = Synth.Render(sfx);
                Assert.Greater(s.Length, Synth.SampleRate / 50, sfx.ToString());
                Assert.Less(s.Length, Synth.SampleRate * 1.5, sfx + " should be under 1.5 s");
                float peak = 0;
                foreach (var x in s)
                {
                    Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), sfx.ToString());
                    peak = Math.Max(peak, Math.Abs(x));
                }
                Assert.LessOrEqual(peak, 0.9001f, sfx.ToString());
                Assert.Greater(peak, 0.05f, sfx + " is silent");
                Assert.Less(Math.Abs(s[s.Length - 1]), 0.001f, sfx + " ends with a click");
                Assert.Less(Math.Abs(s[0]), 0.05f, sfx + " starts with a click");
            }
        }

        [Test]
        public void MusicLoopsSeamlesslyAndStaysBelowTheEffects()
        {
            var m = Music.Render();
            Assert.AreEqual(Music.LengthSeconds, m.Length / (float)Synth.SampleRate, 0.01f);
            Assert.Greater(Music.LengthSeconds, 15f);
            float peak = 0, jumps = 0;
            for (int i = 0; i < m.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(m[i]));
                peak = Math.Max(peak, Math.Abs(m[i]));
                if (i > 0) jumps = Math.Max(jumps, Math.Abs(m[i] - m[i - 1]));
            }
            Assert.LessOrEqual(peak, 0.7001f);
            // The wrap from the last sample to the first is no bigger than any jump inside the loop.
            Assert.LessOrEqual(Math.Abs(m[0] - m[m.Length - 1]), jumps + 1e-4f);
        }

        [Test]
        public void RenderingIsDeterministic()
        {
            CollectionAssert.AreEqual(Synth.Render(Sfx.Water), Synth.Render(Sfx.Water));
        }

        [Test]
        public void WavHeaderIsValid()
        {
            var wav = Synth.ToWav(Synth.Render(Sfx.Tap));
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual(wav.Length - 8, BitConverter.ToInt32(wav, 4));

            // Set CODESPROUT_SOUND_PREVIEW=<dir> to write every sound as a .wav for listening.
            var dir = Environment.GetEnvironmentVariable("CODESPROUT_SOUND_PREVIEW");
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            foreach (var sfx in Synth.All)
                File.WriteAllBytes(Path.Combine(dir, sfx.ToString().ToLowerInvariant() + ".wav"), Synth.ToWav(Synth.Render(sfx)));
            var loop = Music.Render();
            var twice = new float[loop.Length * 2];
            loop.CopyTo(twice, 0);
            loop.CopyTo(twice, loop.Length);
            File.WriteAllBytes(Path.Combine(dir, "music-two-loops.wav"), Synth.ToWav(twice));
        }
    }
}
