using System.Collections.Generic;
using DanGian.Cosmetics;
using Xunit;

namespace DanGian.Tests
{
    public class SkinPickPhaseTests
    {
        private static SkinPickPhase Phase(double now = 0) =>
            new SkinPickPhase(new Dictionary<string, string> { ["me"] = "a", ["bot"] = "b" }, now);

        [Fact]
        public void StartsAsSoonAsEveryoneIsReady()
        {
            var p = Phase();
            Assert.True(p.Choose("me", "c", 5));
            Assert.True(p.SetReady("bot", 6));
            Assert.False(p.IsStarted(7));
            Assert.True(p.SetReady("me", 8));
            Assert.True(p.IsStarted(8));
            Assert.Equal(8, p.StartedAt);
            Assert.Equal("c", p.SkinOf("me"));
        }

        [Fact]
        public void StartsWhenTimeRunsOutAndLocksSkins()
        {
            var p = Phase(100);
            Assert.Equal(30, p.Remaining(130), 3);
            Assert.False(p.IsStarted(159.9));
            Assert.True(p.IsStarted(160));
            Assert.Equal(160, p.StartedAt);
            Assert.False(p.Choose("me", "z", 161));
            Assert.False(p.SetReady("me", 161));
            Assert.Equal("a", p.SkinOf("me"));
            Assert.Equal(0, p.Remaining(200));
        }

        [Fact]
        public void ReadyPlayerCannotChangeSkin()
        {
            var p = Phase();
            p.SetReady("me", 1);
            Assert.False(p.Choose("me", "c", 2));
            Assert.True(p.Choose("bot", "d", 2));
            Assert.False(p.Choose("stranger", "c", 2));
        }

        [Fact]
        public void RefusesSkinsThePlayerCannotUse()
        {
            var p = new SkinPickPhase(new Dictionary<string, string> { ["me"] = "a" }, 0, canUse: id => id != "locked");
            Assert.False(p.Choose("me", "locked", 1));
            Assert.True(p.Choose("me", "ok", 1));
        }
    }
}
