using System;
using System.IO;
using DanGian.Presentation;

namespace DanGian.Tools
{
    /// <summary>
    /// Cách dùng: dotnet run --project tools/WebAudioGen -- [thư_mục_ra]
    /// Mặc định ghi vào web/DanGian.Web/wwwroot/audio (tên file = tên enum, nhạc có tiền tố Music_).
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            string root = FindRoot();
            string dir = args.Length > 0 ? args[0] : Path.Combine(root, "web", "DanGian.Web", "wwwroot", "audio");
            Directory.CreateDirectory(dir);
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
                Write(Path.Combine(dir, cue + ".wav"), ProceduralAudio.Samples(cue));
            foreach (MusicTrack t in Enum.GetValues(typeof(MusicTrack)))
                if (t != MusicTrack.None) Write(Path.Combine(dir, "Music_" + t + ".wav"), ProceduralAudio.MusicSamples(t));
            return 0;
        }

        private static string FindRoot()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "DanGian.sln"))) d = d.Parent;
            return d?.FullName ?? Directory.GetCurrentDirectory();
        }

        private static void Write(string path, float[] s)
        {
            int rate = ProceduralAudio.Rate;
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF"u8.ToArray()); w.Write(36 + s.Length * 2); w.Write("WAVE"u8.ToArray());
            w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data"u8.ToArray()); w.Write(s.Length * 2);
            foreach (var v in s) w.Write((short)Math.Round(Math.Clamp(v, -1f, 1f) * 32767f));
            Console.WriteLine(Path.GetFileName(path) + " " + (s.Length / (double)rate).ToString("0.00") + " s");
        }
    }
}
