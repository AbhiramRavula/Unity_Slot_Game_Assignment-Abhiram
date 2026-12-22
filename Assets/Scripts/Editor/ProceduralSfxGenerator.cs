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

            WriteWav(Path.Combine(SoundsFolder, "lever_pull.wav"), GenerateSweep(180f, 90f, 0.14f, 0.45f));
            WriteWav(Path.Combine(SoundsFolder, "reel_tick.wav"), GenerateClick(620f, 0.03f, 0.25f));
            WriteWav(Path.Combine(SoundsFolder, "reel_stop.wav"), GenerateSweep(150f, 65f, 0.10f, 0.55f));
            WriteWav(Path.Combine(SoundsFolder, "win_fanfare.wav"), GenerateArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.5f));
            WriteWav(Path.Combine(SoundsFolder, "respin_chime.wav"), GenerateArpeggio(new[] { 440f, 554.37f, 659.25f }, 0.09f, 0.4f));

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
