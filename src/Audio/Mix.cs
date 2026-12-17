using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

class Mix : ISampleProvider
{
    public WaveFormat WaveFormat { get; private set; }
    public volatile float voice = 1, music = .35f;
    public volatile bool hear = true, paused;
    public volatile string error;
    public BufferedWaveProvider monitor,
        mic = new BufferedWaveProvider(new WaveFormat(48000, 16, 1)) { DiscardOnBufferOverflow = true };
    ISampleProvider input, song;
    AudioFileReader file;
    float[] tmp = new float[0];
    public Mix()
    {
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
        input = mic.ToSampleProvider();
    }
    public void Play(string path)
    {
        lock (this)
        {
            Stop();
            try
            {
                file = new AudioFileReader(path);
                song = file;
                if (song.WaveFormat.Channels == 1)
                    song = new MonoToStereoSampleProvider(song);
                if (song.WaveFormat.Channels != 2)
                    throw new Exception("Выберите моно или стерео.");
                if (song.WaveFormat.SampleRate != 48000)
                    song = new WdlResamplingSampleProvider(song, 48000);
            }
            catch
            {
                Stop();
                throw;
            }
        }
    }
    public void Stop()
    {
        lock (this)
        {
            song = null;
            paused = false;
            if (file != null)
                file.Dispose();
            file = null;
        }
    }
    public string Time()
    {
        lock (this)
        {
            return file == null
                       ? ""
                       : file.CurrentTime.ToString(@"mm\:ss") + " / " + file.TotalTime.ToString(@"mm\:ss");
        }
    }
    public int Read(float[] b, int off, int n)
    {
        Array.Clear(b, off, n);
        lock (this)
        {
            try
            {
                if (song != null && !paused && song.Read(b, off, n) == 0)
                    Stop();
            }
            catch (Exception e)
            {
                error = e.Message;
                Stop();
            }
        }
        float gain = music;
        for (int i = off; i < off + n; i++)
            b[i] *= gain;
        if (monitor != null)
        {
            if (hear && monitor.BufferedDuration.TotalMilliseconds < 160)
            {
                if (zeros.Length < n * 4)
                    zeros = new byte[n * 4];
                Buffer.BlockCopy(b, off * 4, zeros, 0, n * 4);
                monitor.AddSamples(zeros, 0, n * 4);
            }
        }
        if (tmp.Length < n / 2)
            tmp = new float[n / 2];
        input.Read(tmp, 0, n / 2);
        float v = voice;
        for (int j = 0; j < n; j++)
            b[off + j] = Math.Max(-1f, Math.Min(1f, b[off + j] + tmp[j / 2] * v));
        return n;
    }
    byte[] zeros = new byte[0];
}
