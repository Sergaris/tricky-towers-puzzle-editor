using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Logic
{
    public enum EditorMode
    {
        Live,
        LiveRecord,
        Replay
    }

    /// <summary>
    /// Owner of the on-disk layout schema (SPEC Saved layouts).
    /// </summary>
    public sealed class LayoutDocument
    {
        public int Version = 1;
        public List<LayoutLevel> Levels = new List<LayoutLevel>();

        public LayoutLevel FindLevel(int level)
        {
            for (int i = 0; i < Levels.Count; i++)
            {
                if (Levels[i].Level == level) return Levels[i];
            }
            return null;
        }

        public void UpsertLevel(LayoutLevel entry)
        {
            for (int i = 0; i < Levels.Count; i++)
            {
                if (Levels[i].Level == entry.Level)
                {
                    Levels[i] = entry;
                    return;
                }
            }
            Levels.Add(entry);
        }
    }

    public sealed class LayoutLevel
    {
        public int Level;
        public List<LayoutBlock> Blocks = new List<LayoutBlock>();
    }

    public sealed class LayoutBlock
    {
        public float X;
        public int Dy;
        public int Variant;

        public LayoutBlock()
        {
            Variant = 1;
        }

        public LayoutBlock(float x, int dy, int variant)
        {
            X = x;
            Dy = dy;
            Variant = variant;
        }

        public PlacedBlock ToPlaced(int rowMin)
        {
            return new PlacedBlock(X, rowMin + Dy, Variant);
        }
    }

    public static class LayoutConverter
    {
        public static LayoutLevel FromPlaced(int level, int rowMin, IList<PlacedBlock> placed)
        {
            var entry = new LayoutLevel { Level = level };
            if (placed == null) return entry;
            for (int i = 0; i < placed.Count; i++)
            {
                entry.Blocks.Add(new LayoutBlock(
                    placed[i].X,
                    placed[i].DyFromRowMin(rowMin),
                    placed[i].Variant));
            }
            return entry;
        }

        public static List<PlacedBlock> ToPlaced(LayoutLevel entry, int rowMin)
        {
            var list = new List<PlacedBlock>();
            if (entry == null || entry.Blocks == null) return list;
            for (int i = 0; i < entry.Blocks.Count; i++)
                list.Add(entry.Blocks[i].ToPlaced(rowMin));
            return list;
        }
    }
}
