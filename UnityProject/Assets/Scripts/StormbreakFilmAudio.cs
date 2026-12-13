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
        int required = (int)(
            ((frames + 1) * sampleRate / frameRate) - (frames * sampleRate / frameRate)
        );
        frames++;
        int bytes = required * channels * 2;
        if (encoded.Length < bytes)
            encoded = new byte[bytes];
        else
            Array.Clear(encoded, 0, bytes);
        int available = AudioRenderer.GetSampleCountForCaptureFrame();
        if (available > 0)
        {
            using (
                var samples = new NativeArray<float>(
                    available * channels,
                    Allocator.Temp,
                    NativeArrayOptions.UninitializedMemory
                )
            )
            {
                if (AudioRenderer.Render(samples))
                {
                    // Keep the interval ending at this picture when capture setup included a spare frame.
                    int count = Mathf.Min(available, required) * channels;
                    int start = available * channels - count;
                    int destination = (required * channels - count) * 2;
                    for (int i = 0; i < count; i++)
                    {
                        int pcm = Mathf.RoundToInt(Mathf.Clamp(samples[start + i], -1, 1) * 32767);
                        hasSignal |= Mathf.Abs(pcm) > 2;
                        encoded[destination++] = (byte)(pcm & 255);
                        encoded[destination++] = (byte)((pcm >> 8) & 255);
                    }
                }
            }
        }
        writer.Write(encoded, 0, bytes);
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
        int length = checked((int)(writer.BaseStream.Length - 44));
        writer.BaseStream.Position = 0;
        WriteHeader(length);
        writer.Dispose();
        writer = null;
        if (!hasSignal)
            File.Delete(path);
    }
}
