using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DanGian.Presentation;
using DanGian.TamCuc.Run;
using Xunit;

namespace DanGian.Tests
{
    /// <summary>Ảnh lá bùa phải có đủ cho mọi lá trong BuaCatalog, và màu giấy (độ hiếm) vẽ trong ảnh khớp luật.</summary>
    public class BuaArtTests
    {
        private static string Root()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "unity", "Assets"))) d = d.Parent;
            Assert.NotNull(d);
            return d!.FullName;
        }

        [Fact]
        public void EveryBuaHasArt()
        {
            string res = Path.Combine(Root(), "unity", "Assets", "DanGian", "Resources");
            foreach (var b in BuaCatalog.All)
            {
                string f = Path.Combine(res, BuaArt.ResourcePath(b.Id) + ".bytes");
                Assert.True(File.Exists(f), "thiếu ảnh lá bùa " + b.Id + ": " + f);
            }
        }

        [Fact]
        public void ArtRarityMatchesCatalog()
        {
            string py = File.ReadAllText(Path.Combine(Root(), "tools", "build_dongho_art.py"));
            var drawn = Regex.Matches(py, @"\(""(\w+)"", ""[^""]+"", (\d), ""\w+""\)")
                .Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value));
            Assert.Equal(BuaCatalog.All.Count, drawn.Count);
            foreach (var b in BuaCatalog.All)
            {
                string key = b.Id.Substring(4);
                Assert.True(drawn.ContainsKey(key), "build_dongho_art.py chưa vẽ " + b.Id);
                Assert.Equal((int)b.Rarity, drawn[key]);
            }
        }
    }
}
