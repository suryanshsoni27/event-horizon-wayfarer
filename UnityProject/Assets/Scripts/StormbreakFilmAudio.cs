using System;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

/// <summary>Records the game's actual audio mix beside each opted-in film frame.</summary>
sealed class StormbreakFilmAudio : IDisposable
{
    readonly string path;
    readonly int frameRate;
    readonly int blockSize;
    readonly int sampleRate;
    readonly int channels;
    BinaryWriter writer;
    long frames;
    byte[] encoded = Array.Empty<byte>();
    bool hasSignal;
    bool recording;

    public StormbreakFilmAudio(string directory, int frameRate)
    {
        this.frameRate = frameRate;
        sampleRate = AudioSettings.outputSampleRate;
        AudioSettings.GetDSPBufferSize(out int size, out _);
        blockSize = Math.Max(1024, size);
        channels = ChannelCount(AudioSettings.speakerMode);
        path = Path.Combine(directory, "game.wav");
        if (File.Exists(path))
            File.Delete(path);
        if (sampleRate <= 0 || channels == 0)
            return;
        recording = AudioRenderer.Start();
        if (!recording)
            return;
        try
        {
            writer = new BinaryWriter(File.Create(path));
            WriteHeader(0);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    static int ChannelCount(AudioSpeakerMode mode)
    {
        switch (mode)
        {
            case AudioSpeakerMode.Mono:
                return 1;
            case AudioSpeakerMode.Stereo:
            case AudioSpeakerMode.Prologic:
                return 2;
            case AudioSpeakerMode.Quad:
                return 4;
            case AudioSpeakerMode.Surround:
                return 5;
            case AudioSpeakerMode.Mode5point1:
                return 6;
            case AudioSpeakerMode.Mode7point1:
                return 8;
            case AudioSpeakerMode.Mode7point1point4:
                return 12;
            default:
                return 0;
        }
    }

    public void Frame()
    {
        if (writer == null)
            return;
        // The mixer hands back whole DSP buffers. At 48 kHz and 24 fps, the usual 2048
        // samples and occasional 1024 together cover the 2000 samples per picture. Trimming
        // every buffer to one frame dropped syllables and inserted periodic silence.
        frames++;
        int available = AudioRenderer.GetSampleCountForCaptureFrame();
        if (available <= 0)
            return;
        using var samples = new NativeArray<float>(
            available * channels,
            Allocator.Temp,
            NativeArrayOptions.UninitializedMemory
        );
        if (!AudioRenderer.Render(samples))
            return;
        // A cut can skip many game frames between shots. Keep the newest complete mixer
        // blocks at that boundary, carrying the normal fractional difference across frames.
        long target = frames * sampleRate / frameRate;
        long written = (writer.BaseStream.Position - 44) / (2 * channels);
        long excess = written + available - target;
        int skip =
            excess >= blockSize ? (int)Math.Min(available, excess / blockSize * blockSize) : 0;
        int count = (available - skip) * channels;
        if (encoded.Length < count * 2)
            encoded = new byte[count * 2];
        int start = skip * channels;
        for (int i = 0; i < count; i++)
        {
            int pcm = Mathf.RoundToInt(Mathf.Clamp(samples[start + i], -1, 1) * 32767);
            hasSignal |= Mathf.Abs(pcm) > 2;
            encoded[i * 2] = (byte)(pcm & 255);
            encoded[i * 2 + 1] = (byte)((pcm >> 8) & 255);
        }
        writer.Write(encoded, 0, count * 2);
    }

    void WriteHeader(int bytes)
    {
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + bytes);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(bytes);
    }

    public void Dispose()
    {
        if (recording)
        {
            AudioRenderer.Stop();
            recording = false;
        }
        if (writer == null)
            return;
        // Resolve the sub-buffer difference once at the end of the final picture.
        int length = checked((int)(frames * sampleRate / frameRate * channels * 2));
        writer.BaseStream.SetLength(44L + length);
        writer.BaseStream.Position = 0;
        WriteHeader(length);
        writer.Dispose();
        writer = null;
        if (!hasSignal)
            File.Delete(path);
    }
}
