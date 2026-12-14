using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class LocalScoreboardTests
    {
        static LocalScoreEntry E(float score, string when, int level = 1)
        {
            return new LocalScoreEntry
            {
                Score = score,
                WhenLocal = when,
                Level = level,
                ObstaclesPlaced = 4,
                MaxAbsX = 18.5f,
                LowerPlacement = true,
                FallSpeedFactor = 0.7f,
                ExtraEveryN = 3,
                MaxObstacles = 12,
                ModVersion = "0.1.6"
            };
        }

        [Fact]
        public void RoundTrip_SerializeDeserialize()
        {
            var doc = LocalScoreboard.Empty();
            LocalScoreboard.AddRun(doc, E(100f, "2026-01-01T10:00:00", 3));
            string json = LocalScoreboard.Serialize(doc);
            string err;
            var again = LocalScoreboard.TryDeserialize(json, out err);
            Assert.Null(err);
            Assert.NotNull(again);
            Assert.Single(again.Entries);
            Assert.Equal(100f, again.Entries[0].Score);
            Assert.Equal("2026-01-01T10:00:00", again.Entries[0].WhenLocal);
            Assert.Equal(18.5f, again.Entries[0].MaxAbsX);
        }

        [Fact]
        public void CorruptJson_ReturnsNull()
        {
            string err;
            Assert.Null(LocalScoreboard.TryDeserialize("{not json", out err));
            Assert.False(string.IsNullOrEmpty(err));
            Assert.Null(LocalScoreboard.TryDeserialize("", out err));
        }

        [Fact]
        public void Trim_KeepsTop50AndRecent20()
        {
            var doc = LocalScoreboard.Empty();
            // 80 old low scores + 10 high + 15 recent mid
            for (int i = 0; i < 80; i++)
                LocalScoreboard.AddRun(doc, E(10f + i * 0.01f, "2020-01-01T00:00:" + (i % 60).ToString("00")));
            // Force trim by rebuilding: AddRun already trims; seed many unique
            doc.Entries.Clear();
            for (int i = 0; i < 80; i++)
                doc.Entries.Add(E(i, "2020-01-01T12:00:" + (i % 60).ToString("00") + "." + i));
            for (int i = 0; i < 15; i++)
                doc.Entries.Add(E(5f, "2026-12-13T1" + (i % 10) + ":00:" + i.ToString("00")));
            LocalScoreboard.Trim(doc);
            Assert.True(doc.Entries.Count <= LocalScoreboard.TopKeep + LocalScoreboard.RecentKeep);
            // Highest score kept
            Assert.Contains(doc.Entries, e => e.Score >= 79f);
            // A recent mid score kept
            Assert.Contains(doc.Entries, e => e.WhenLocal != null && e.WhenLocal.StartsWith("2026-12-13"));
        }

        [Fact]
        public void BestScore_AndRank()
        {
            var doc = LocalScoreboard.Empty();
            var a = E(50f, "2026-01-01T00:00:00");
            var b = E(90f, "2026-01-02T00:00:00");
            LocalScoreboard.AddRun(doc, a);
            LocalScoreboard.AddRun(doc, b);
            Assert.Equal(90f, LocalScoreboard.BestScore(doc));
            Assert.Equal(1, LocalScoreboard.RankOf(doc, b));
            Assert.Equal(2, LocalScoreboard.RankOf(doc, a));
        }

        [Fact]
        public void SettingsSummary_Format()
        {
            string s = E(1f, "t").SettingsSummary();
            Assert.Contains("x±18.5", s);
            Assert.Contains("L=on", s);
            Assert.Contains("spd=0.7", s);
        }
    }
}
