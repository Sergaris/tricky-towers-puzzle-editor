using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class LayoutJsonTests
    {
        [Fact]
        public void RoundTrip_PreservesBlocks()
        {
            var doc = new LayoutDocument { Version = 1 };
            var level = new LayoutLevel { Level = 2 };
            level.Blocks.Add(new LayoutBlock(-6.5f, 0, 3));
            level.Blocks.Add(new LayoutBlock(1.5f, 2, 11));
            doc.Levels.Add(level);

            string json = LayoutJson.Serialize(doc);
            Assert.Contains("\"version\":1", json);
            Assert.Contains("\"dy\":0", json);

            LayoutDocument back = LayoutJson.Deserialize(json);
            Assert.Equal(1, back.Version);
            Assert.Single(back.Levels);
            Assert.Equal(2, back.Levels[0].Level);
            Assert.Equal(2, back.Levels[0].Blocks.Count);
            Assert.Equal(-6.5f, back.Levels[0].Blocks[0].X);
            Assert.Equal(3, back.Levels[0].Blocks[0].Variant);
            Assert.Equal(2, back.Levels[0].Blocks[1].Dy);
        }

        [Fact]
        public void Converter_UsesRowRelativeDy()
        {
            var placed = new List<PlacedBlock>();
            placed.Add(new PlacedBlock(0.5f, 7, 1));
            LayoutLevel entry = LayoutConverter.FromPlaced(1, 5, placed);
            Assert.Equal(2, entry.Blocks[0].Dy);

            List<PlacedBlock> again = LayoutConverter.ToPlaced(entry, 5);
            Assert.Equal(7, again[0].Y);
        }

        [Fact]
        public void BadJson_ThrowsFormatException()
        {
            Assert.ThrowsAny<System.Exception>(() => LayoutJson.Deserialize("{not json"));
        }

        [Fact]
        public void UpsertLevel_ReplacesSameLevel()
        {
            var doc = new LayoutDocument();
            doc.UpsertLevel(new LayoutLevel { Level = 1 });
            var second = new LayoutLevel { Level = 1 };
            second.Blocks.Add(new LayoutBlock(0.5f, 0, 1));
            doc.UpsertLevel(second);
            Assert.Single(doc.Levels);
            Assert.Single(doc.Levels[0].Blocks);
        }
    }
}
