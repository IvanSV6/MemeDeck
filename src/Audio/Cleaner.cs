using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

sealed class Cleaner : IDisposable
{
    [DllImport("rnnoise.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr rnnoise_create(IntPtr model);
    [DllImport("rnnoise.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void rnnoise_destroy(IntPtr state);
    [DllImport("rnnoise.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int rnnoise_get_frame_size();
    [DllImport("rnnoise.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern float rnnoise_process_frame(IntPtr state, [Out] float[] dst, [In] float[] src);
    IntPtr state;
    readonly float[] src = new float[480], dst = new float[480];
    readonly byte[] pcm = new byte[960];
    int used;
    public volatile bool enabled = true;
    public void Init()
    {
        lock (this)
        {
            if (state != IntPtr.Zero)
                return;
            if (rnnoise_get_frame_size() != 480 || (state = rnnoise_create(IntPtr.Zero)) == IntPtr.Zero)
                throw new Exception("Не удалось запустить RNNoise.");
        }
    }
    public void Push(byte[] bytes, int size, BufferedWaveProvider target)
    {
        lock (this)
        {
            if (!enabled)
            {
                used = 0;
                target.AddSamples(bytes, 0, size);
                return;
            }
            Init();
            for (int i = 0; i + 1 < size; i += 2)
            {
                src[used++] = (short)(bytes[i] | bytes[i + 1] << 8);
                if (used != 480)
                    continue;
                used = 0;
                rnnoise_process_frame(state, dst, src);
                for (int j = 0; j < 480; j++)
                {
                    int v = (int)Math.Max(-32768f, Math.Min(32767f, dst[j]));
                    pcm[j * 2] = (byte)v;
                    pcm[j * 2 + 1] = (byte)(v >> 8);
                }
                target.AddSamples(pcm, 0, 960);
            }
        }
    }
    public void Dispose()
    {
        lock (this)
        {
            if (state != IntPtr.Zero)
                rnnoise_destroy(state);
            state = IntPtr.Zero;
            used = 0;
        }
    }
}
