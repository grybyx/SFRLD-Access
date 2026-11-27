using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace SkyForceAccessSpeech
{
    /// <summary>
    /// Kleiner Ton-Mixer ueber waveOut (winmm). Mischt beliebig viele kurze Toene,
    /// mit Stereo-Position, gleitender Tonhoehe und Verzoegerung.
    /// </summary>
    internal sealed class Mixer : IDisposable
    {
        private const int SampleRate = 44100;
        private const int Frames = 512;
        private const int BufferCount = 4;
        private const int WhdrDone = 0x00000001;
        private const int MaxVoices = 48;

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        private struct WaveFormatEx
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr hwo, int deviceId, ref WaveFormatEx format, IntPtr callback, IntPtr instance, int flags);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr hdr, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr hdr, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr hwo, IntPtr hdr, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr hwo);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr hwo);

        private sealed class Voice
        {
            public float Freq;
            public float EndFreq;
            public int Length;
            public int Delay;
            public int Pos;
            public double Phase;
            public double Phase2;
            public float Left;
            public float Right;
            public float Volume;
            public int Wave;
            public float Noise;
        }

        private readonly List<Voice> _voices = new List<Voice>();
        private readonly object _lock = new object();
        private readonly Random _random = new Random();
        private readonly IntPtr[] _headers = new IntPtr[BufferCount];
        private readonly IntPtr[] _data = new IntPtr[BufferCount];
        private readonly bool[] _written = new bool[BufferCount];
        private readonly float[] _mixL = new float[Frames];
        private readonly float[] _mixR = new float[Frames];
        private readonly short[] _pcm = new short[Frames * 2];
        private readonly int _headerSize;
        private readonly int _flagsOffset;
        private IntPtr _hwo = IntPtr.Zero;
        private Thread _thread;
        private volatile bool _run;

        public readonly bool Ok;
        public float MasterVolume = 1f;

        public Mixer()
        {
            _headerSize = IntPtr.Size == 4 ? 32 : 48;
            _flagsOffset = IntPtr.Size == 4 ? 16 : 24;
            try
            {
                WaveFormatEx fmt = new WaveFormatEx();
                fmt.wFormatTag = 1; // PCM
                fmt.nChannels = 2;
                fmt.nSamplesPerSec = SampleRate;
                fmt.wBitsPerSample = 16;
                fmt.nBlockAlign = 4;
                fmt.nAvgBytesPerSec = SampleRate * 4;
                fmt.cbSize = 0;
                int res = waveOutOpen(out _hwo, -1, ref fmt, IntPtr.Zero, IntPtr.Zero, 0);
                if (res != 0)
                {
                    Program.Log("waveOutOpen Fehler " + res);
                    return;
                }
                int bytes = Frames * 4;
                for (int i = 0; i < BufferCount; i++)
                {
                    _data[i] = Marshal.AllocHGlobal(bytes);
                    _headers[i] = Marshal.AllocHGlobal(_headerSize);
                    for (int b = 0; b < _headerSize; b += 4) Marshal.WriteInt32(_headers[i], b, 0);
                    Marshal.WriteIntPtr(_headers[i], 0, _data[i]);
                    Marshal.WriteInt32(_headers[i], IntPtr.Size, bytes);
                    waveOutPrepareHeader(_hwo, _headers[i], _headerSize);
                }
                _run = true;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Priority = ThreadPriority.AboveNormal;
                _thread.Start();
                Ok = true;
            }
            catch (Exception ex)
            {
                Program.Log("Mixer: " + ex.Message);
            }
        }

        public void Play(float freq, float seconds, float pan, float volume, int wave, float endFreq, float delaySeconds)
        {
            if (!Ok) return;
            if (freq <= 0f || seconds <= 0f) return;
            Voice v = new Voice();
            v.Freq = freq;
            v.EndFreq = endFreq > 0f ? endFreq : freq;
            v.Length = Math.Max(1, (int)(seconds * SampleRate));
            v.Delay = Math.Max(0, (int)(delaySeconds * SampleRate));
            pan = Math.Max(-1f, Math.Min(1f, pan));
            double angle = (pan + 1.0) * Math.PI / 4.0;
            v.Left = (float)Math.Cos(angle) * 1.2f;
            v.Right = (float)Math.Sin(angle) * 1.2f;
            v.Volume = Math.Max(0f, Math.Min(2f, volume));
            v.Wave = wave;
            lock (_lock)
            {
                if (_voices.Count >= MaxVoices) _voices.RemoveAt(0);
                _voices.Add(v);
            }
        }

        public void StopAll()
        {
            lock (_lock) { _voices.Clear(); }
        }

        private void Loop()
        {
            while (_run)
            {
                for (int i = 0; i < BufferCount; i++)
                {
                    int flags = Marshal.ReadInt32(_headers[i], _flagsOffset);
                    if (!_written[i] || (flags & WhdrDone) != 0)
                    {
                        Fill(_data[i]);
                        waveOutWrite(_hwo, _headers[i], _headerSize);
                        _written[i] = true;
                    }
                }
                Thread.Sleep(3);
            }
        }

        private void Fill(IntPtr target)
        {
            Array.Clear(_mixL, 0, Frames);
            Array.Clear(_mixR, 0, Frames);
            lock (_lock)
            {
                for (int n = _voices.Count - 1; n >= 0; n--)
                {
                    Voice v = _voices[n];
                    if (Render(v))
                    {
                        _voices.RemoveAt(n);
                    }
                }
            }
            float master = MasterVolume * 0.45f;
            for (int i = 0; i < Frames; i++)
            {
                _pcm[i * 2] = ToShort(_mixL[i] * master);
                _pcm[i * 2 + 1] = ToShort(_mixR[i] * master);
            }
            Marshal.Copy(_pcm, 0, target, Frames * 2);
        }

        private static short ToShort(float s)
        {
            if (s > 1f) s = 1f;
            if (s < -1f) s = -1f;
            return (short)(s * 32000f);
        }

        /// <returns>true, wenn der Ton fertig ist.</returns>
        private bool Render(Voice v)
        {
            int attack = Math.Max(1, Math.Min((int)(0.004f * SampleRate), v.Length / 4));
            int release = Math.Max(1, Math.Min((int)(0.025f * SampleRate), v.Length / 3));
            double ratio = v.EndFreq / v.Freq;
            for (int i = 0; i < Frames; i++)
            {
                if (v.Delay > 0)
                {
                    v.Delay--;
                    continue;
                }
                if (v.Pos >= v.Length) return true;
                double t = (double)v.Pos / v.Length;
                double f = Math.Abs(ratio - 1.0) < 1e-6 ? v.Freq : v.Freq * Math.Pow(ratio, t);
                v.Phase += f / SampleRate;
                if (v.Phase >= 1.0) v.Phase -= Math.Floor(v.Phase);
                float s;
                switch (v.Wave)
                {
                    case 4:
                        {
                            // Glocke: Grundton + Teilton bei 2,76facher Frequenz, klingt exponentiell aus
                            v.Phase2 += f * 2.76 / SampleRate;
                            if (v.Phase2 >= 1.0) v.Phase2 -= Math.Floor(v.Phase2);
                            double decay = Math.Exp(-5.0 * t);
                            s = (float)((Math.Sin(2.0 * Math.PI * v.Phase) * 0.7 + Math.Sin(2.0 * Math.PI * v.Phase2) * 0.35 * Math.Exp(-4.0 * t)) * decay);
                        }
                        break;
                    case 1:
                        s = (float)(1.0 - 4.0 * Math.Abs(v.Phase - 0.5));
                        break;
                    case 2:
                        s = v.Phase < 0.5 ? 0.55f : -0.55f;
                        break;
                    case 3:
                        {
                            double a = 1.0 - Math.Exp(-2.0 * Math.PI * f / SampleRate);
                            float white = (float)(_random.NextDouble() * 2.0 - 1.0);
                            v.Noise += (float)a * (white - v.Noise);
                            s = v.Noise * 2.5f;
                        }
                        break;
                    default:
                        s = (float)Math.Sin(2.0 * Math.PI * v.Phase);
                        break;
                }
                float env = 1f;
                if (v.Pos < attack) env = (float)v.Pos / attack;
                else if (v.Pos > v.Length - release) env = (float)(v.Length - v.Pos) / release;
                s *= env * v.Volume;
                _mixL[i] += s * v.Left;
                _mixR[i] += s * v.Right;
                v.Pos++;
            }
            return v.Pos >= v.Length && v.Delay <= 0;
        }

        public void Dispose()
        {
            _run = false;
            if (_thread != null)
            {
                try { _thread.Join(200); } catch { }
            }
            if (_hwo != IntPtr.Zero)
            {
                try
                {
                    waveOutReset(_hwo);
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (_headers[i] != IntPtr.Zero) waveOutUnprepareHeader(_hwo, _headers[i], _headerSize);
                    }
                    waveOutClose(_hwo);
                }
                catch { }
                _hwo = IntPtr.Zero;
            }
            for (int i = 0; i < BufferCount; i++)
            {
                if (_headers[i] != IntPtr.Zero) { Marshal.FreeHGlobal(_headers[i]); _headers[i] = IntPtr.Zero; }
                if (_data[i] != IntPtr.Zero) { Marshal.FreeHGlobal(_data[i]); _data[i] = IntPtr.Zero; }
            }
        }
    }
}
