using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace AnimationHub
{
    public class NativeAudioEngine : IDisposable
    {
        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        private static extern int mciSendString(string command, StringBuilder returnValue, int returnLength, IntPtr winHandle);

        private const string Alias = "AnimHubSong";
        private bool songLoaded;
        private bool songPlaying;
        private bool demoPlaying;
        private int demoBpm = 124;
        private SoundPlayer demoPlayer;
        private MemoryStream demoStream;

        public string CurrentTrackName { get; private set; }
        public bool IsSongPlaying { get { return songPlaying; } }
        public bool IsDemoPlaying { get { return demoPlaying; } }
        public bool HasSong { get { return songLoaded; } }

        public NativeAudioEngine()
        {
            CurrentTrackName = "No song loaded";
        }

        public bool LoadSong(string filePath)
        {
            StopDemo();
            CloseSong();

            string cmd = "open \"" + filePath + "\" type mpegvideo alias " + Alias;
            int err = mciSendString(cmd, null, 0, IntPtr.Zero);
            if (err != 0)
            {
                cmd = "open \"" + filePath + "\" alias " + Alias;
                err = mciSendString(cmd, null, 0, IntPtr.Zero);
            }
            if (err != 0) return false;

            songLoaded = true;
            CurrentTrackName = Path.GetFileName(filePath);
            mciSendString("play " + Alias + " repeat", null, 0, IntPtr.Zero);
            songPlaying = true;
            return true;
        }

        public bool ToggleSong()
        {
            if (!songLoaded) return false;
            StopDemo();
            if (songPlaying)
            {
                mciSendString("pause " + Alias, null, 0, IntPtr.Zero);
                songPlaying = false;
            }
            else
            {
                mciSendString("resume " + Alias, null, 0, IntPtr.Zero);
                songPlaying = true;
            }
            return songPlaying;
        }

        public void SetVolume(int percent)
        {
            int vol = Math.Max(0, Math.Min(1000, percent * 10));
            if (songLoaded)
            {
                mciSendString("setaudio " + Alias + " volume to " + vol, null, 0, IntPtr.Zero);
            }
        }

        public bool ToggleDemo(int bpm)
        {
            if (demoPlaying)
            {
                StopDemo();
                return false;
            }
            if (songPlaying)
            {
                mciSendString("pause " + Alias, null, 0, IntPtr.Zero);
                songPlaying = false;
            }
            StartDemo(bpm);
            return true;
        }

        public void UpdateDemoBpm(int bpm)
        {
            if (demoPlaying && Math.Abs(bpm - demoBpm) >= 2)
            {
                StartDemo(bpm);
            }
        }

        private void StartDemo(int bpm)
        {
            StopDemo();
            demoBpm = Math.Max(50, Math.Min(220, bpm));
            demoStream = BuildBeatWav(demoBpm);
            demoPlayer = new SoundPlayer(demoStream);
            demoPlayer.PlayLooping();
            demoPlaying = true;
        }

        public void StopDemo()
        {
            demoPlaying = false;
            if (demoPlayer != null)
            {
                try { demoPlayer.Stop(); demoPlayer.Dispose(); } catch { }
                demoPlayer = null;
            }
            if (demoStream != null)
            {
                try { demoStream.Dispose(); } catch { }
                demoStream = null;
            }
        }

        private void CloseSong()
        {
            if (songLoaded)
            {
                mciSendString("close " + Alias, null, 0, IntPtr.Zero);
                songLoaded = false;
                songPlaying = false;
            }
        }

        // Synthesizes a punchy 4-beat electro groove WAV loop in memory
        private static MemoryStream BuildBeatWav(int bpm)
        {
            int sampleRate = 22050;
            double beatSec = 60.0 / bpm;
            double totalSec = beatSec * 4.0;
            int totalSamples = (int)(sampleRate * totalSec);
            short[] pcm = new short[totalSamples];
            var rng = new Random(42);
            double[] bassFreqs = { 55.0, 55.0, 65.4, 73.4, 55.0, 82.4, 73.4, 65.4 };

            for (int i = 0; i < totalSamples; i++)
            {
                double t = (double)i / sampleRate;
                double beatPos = t / beatSec; // 0..4
                double inBeat = beatPos - Math.Floor(beatPos);
                int beatIdx = (int)Math.Floor(beatPos) % 4;
                double eighthPos = beatPos * 2.0;
                int eighthIdx = (int)Math.Floor(eighthPos) % 8;
                double inEighth = eighthPos - Math.Floor(eighthPos);

                double mix = 0.0;

                // Kick on every beat
                if (inBeat < 0.35)
                {
                    double env = Math.Exp(-inBeat * 14.0);
                    double freq = 42.0 + 125.0 * Math.Exp(-inBeat * 28.0);
                    mix += Math.Sin(2.0 * Math.PI * freq * inBeat * beatSec) * env * 0.55;
                }

                // Snare / Clap on beats 1 and 3
                if ((beatIdx == 1 || beatIdx == 3) && inBeat < 0.25)
                {
                    double env = Math.Exp(-inBeat * 18.0);
                    mix += (rng.NextDouble() * 2.0 - 1.0) * env * 0.28;
                }

                // Crisp hi-hat on off-beats
                if (eighthIdx % 2 == 1 && inEighth < 0.14)
                {
                    double env = Math.Exp(-inEighth * 26.0);
                    mix += (rng.NextDouble() * 2.0 - 1.0) * env * 0.12;
                }

                // Groovy bassline
                double bf = bassFreqs[eighthIdx];
                double bassEnv = Math.Exp(-inEighth * 5.0);
                double saw = 2.0 * ((t * bf) - Math.Floor(0.5 + t * bf));
                mix += saw * bassEnv * 0.22;

                mix = Math.Max(-0.95, Math.Min(0.95, mix));
                pcm[i] = (short)(mix * 32000);
            }

            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            int byteLen = pcm.Length * 2;
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + byteLen);
            bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(byteLen);
            for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
            bw.Flush();
            ms.Position = 0;
            return ms;
        }

        public void Dispose()
        {
            StopDemo();
            CloseSong();
        }
    }
}
