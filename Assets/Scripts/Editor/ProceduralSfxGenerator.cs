#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SlotGame.Editor
{
    /// <summary>
    /// Generates lightweight, WebGL-compatible retro PCM .wav sound effects in Assets/Sounds/
    /// so the slot machine has immediate tactile audio feedback without external dependencies.
    /// </summary>
    public static class ProceduralSfxGenerator
    {
        private const string SoundsFolder = "Assets/Sounds";
        private const int SampleRate = 22050;

        [MenuItem("Tools/Slot Machine/2. Generate Retro SFX")]
        public static void GenerateAllSfx()
        {
            if (!Directory.Exists(SoundsFolder))
            {
                Directory.CreateDirectory(SoundsFolder);
            }

            WriteWav(Path.Combine(SoundsFolder, "lever_pull.wav"), GenerateSweep(210f, 75f, 0.20f, 0.95f));
            WriteWav(Path.Combine(SoundsFolder, "reel_tick.wav"), GenerateClick(720f, 0.035f, 0.80f));
            WriteWav(Path.Combine(SoundsFolder, "reel_stop.wav"), GenerateSweep(180f, 55f, 0.14f, 0.95f));
            WriteWav(Path.Combine(SoundsFolder, "win_fanfare.wav"), GenerateJackpotFanfare(0.98f));
            WriteWav(Path.Combine(SoundsFolder, "respin_chime.wav"), GenerateArpeggio(new[] { 440f, 554.37f, 659.25f, 880f }, 0.12f, 0.92f));

            AssetDatabase.Refresh();
            Debug.Log($"[ProceduralSfxGenerator] Generated 5 retro WAV clips in {SoundsFolder}.");
        }

        private static float[] GenerateSweep(float startHz, float endHz, float durationSec, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = 1f - t;
                samples[i] = Mathf.Sin(phase) * env * volume;
            }

            return samples;
        }

        private static float[] GenerateJackpotFanfare(float volume)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f };
            float noteDur = 0.095f;
            float chordDur = 1.05f;

            int noteSamples = Mathf.CeilToInt(SampleRate * noteDur);
            int chordSamples = Mathf.CeilToInt(SampleRate * chordDur);
            float[] samples = new float[notes.Length * noteSamples + chordSamples];

            // Part 1: Fast ascending coin-rush arpeggio
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.3f)) * (1f - 0.2f * t);
                    float tone = 0.65f * Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate)
                               + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * i / SampleRate);
                    samples[offset + i] = tone * env * volume;
                }
            }

            // Part 2: Big sustained C-major triumph chord (C5 + E5 + G5 + C6)
            float[] chordFreqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            int chordOffset = notes.Length * noteSamples;
            for (int i = 0; i < chordSamples; i++)
            {
                float t = (float)i / chordSamples;
                float env = Mathf.Min(1f, t * 18f) * Mathf.Pow(1f - t, 1.35f);
                float sum = 0f;
                for (int c = 0; c < chordFreqs.Length; c++)
                {
                    sum += 0.25f * Mathf.Sin(2f * Mathf.PI * chordFreqs[c] * i / SampleRate);
                    sum += 0.08f * Mathf.Sin(4f * Mathf.PI * chordFreqs[c] * i / SampleRate);
                }

                samples[chordOffset + i] = Mathf.Clamp(sum * env * volume * 1.3f, -1f, 1f);
            }

            return samples;
        }

        private static float[] GenerateClick(float hz, float durationSec, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * durationSec);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 2f);
                float sq = Mathf.Sin(2f * Mathf.PI * hz * i / SampleRate) >= 0f ? 1f : -1f;
                samples[i] = sq * env * volume;
            }

            return samples;
        }

        private static float[] GenerateArpeggio(float[] notesHz, float noteDurationSec, float volume)
        {
            int noteSamples = Mathf.CeilToInt(SampleRate * noteDurationSec);
            float[] samples = new float[notesHz.Length * noteSamples];

            for (int n = 0; n < notesHz.Length; n++)
            {
                float freq = notesHz[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.2f)) * (1f - 0.35f * t);
                    float tone = 0.7f * Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate)
                               + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * i / SampleRate);
                    samples[offset + i] = tone * env * volume;
                }
            }

            return samples;
        }

        private static void WriteWav(string filePath, float[] samples)
        {
            using FileStream fs = new FileStream(filePath, FileMode.Create);
            using BinaryWriter writer = new BinaryWriter(fs);

            int byteRate = SampleRate * 2; // 16-bit mono
            int dataSize = samples.Length * 2;

            // RIFF header
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // fmt subchunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write((short)1); // Mono
            writer.Write(SampleRate);
            writer.Write(byteRate);
            writer.Write((short)2); // BlockAlign
            writer.Write((short)16); // BitsPerSample

            // data subchunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            foreach (float s in samples)
            {
                short pcm = (short)Mathf.Clamp(s * short.MaxValue, short.MinValue, short.MaxValue);
                writer.Write(pcm);
            }
        }
    }
}
#endif
