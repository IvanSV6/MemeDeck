using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

partial class Board : Form
{
    readonly Cleaner cleaner = new Cleaner();
    Mix mix = new Mix();
    WaveOutEvent output, local;
    WaveInEvent capture;
    ComboBox phones = new ComboBox(), source = new ComboBox();
    List<int> outs = new List<int>(), ins = new List<int>();
    void Stop()
    {
        mix.Stop();
        title.Text = "Выберите звук";
    }
    void Play(string p)
    {
        retries.Stop();
        try
        {
            if (output == null)
                Start(false);
            mix.Play(p);
            title.Text = Caption(p);
        }
        catch (Exception e)
        {
            MessageBox.Show("Не удалось воспроизвести файл. " + e.Message);
        }
    }
    void Toggle()
    {
        retries.Stop();
        if (capture != null)
        {
            CloseAudio();
            return;
        }
        // Device numbers may have changed since the window opened.
        RememberDevices();
        try
        {
            RefreshAudio();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
            return;
        }
        if (cable < 0)
        {
            Help();
            return;
        }
        CloseAudio();
        try
        {
            Start(true);
        }
        catch (Exception e)
        {
            CloseAudio();
            MessageBox.Show(e.Message);
        }
    }
    WaveOutEvent Open(int id, IWaveProvider stream)
    {
        var device = new WaveOutEvent() { DeviceNumber = id, DesiredLatency = 70, NumberOfBuffers = 3 };
        try
        {
            device.Init(stream);
            device.PlaybackStopped += (s, e) =>
            {
                if (e.Exception != null)
                    mix.error = e.Exception.Message;
            };
            device.Play();
            return device;
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }
    void Start(bool live)
    {
        if (phones.SelectedIndex < 0)
            throw new Exception("Подключите наушники и перезапустите программу.");
        int id = outs[phones.SelectedIndex];
        if (live)
        {
            if (source.SelectedIndex < 0)
                throw new Exception("Выберите микрофон.");
            if (cleaner.enabled)
                cleaner.Init();
            mix.monitor = new BufferedWaveProvider(mix.WaveFormat) { DiscardOnBufferOverflow = true };
            local = Open(id, new SampleToWaveProvider16(mix.monitor.ToSampleProvider()));
            capture =
                new WaveInEvent() { DeviceNumber = ins[source.SelectedIndex], WaveFormat = mix.mic.WaveFormat,
                                    BufferMilliseconds = 10, NumberOfBuffers = 4 };
            capture.DataAvailable += (s, e) =>
            {
                if (s != capture)
                    return;
                if (mix.mic.BufferedDuration.TotalMilliseconds > 120)
                    mix.mic.ClearBuffer();
                try
                {
                    cleaner.Push(e.Buffer, e.BytesRecorded, mix.mic);
                }
                catch (Exception ex)
                {
                    mix.error = ex.Message;
                }
            };
            capture.RecordingStopped += (s, e) =>
            {
                if (s == capture)
                    mix.error = "Микрофон отключён. Проверьте подключение.";
            };
            capture.StartRecording();
            status.Text = "●  Голос и файлы → VB-CABLE";
            status.ForeColor = mint;
            connect.fill = Color.FromArgb(183, 48, 73);
            connect.Text = "Отключить передачу";
            source.Enabled = phones.Enabled = false;
        }
        output = Open(live ? cable : id, new SampleToWaveProvider16(mix));
        SetCaption();
    }
    void CloseAudio()
    {
        var old = capture;
        capture = null;
        if (old != null)
            old.Dispose();
        cleaner.Dispose();
        if (output != null)
            output.Dispose();
        output = null;
        if (local != null)
            local.Dispose();
        local = null;
        mix.Stop();
        mix.mic.ClearBuffer();
        mix.monitor = null;
        source.Enabled = phones.Enabled = true;
        connect.Text = "Включить передачу";
        status.Text = "Только в наушниках";
        status.ForeColor = muted;
        connect.fill = blue;
        SetCaption();
    }
}
