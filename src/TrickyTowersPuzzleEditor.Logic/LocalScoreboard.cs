using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Local mod-only scoreboard (JSON). Ranking/trim/parse live here; IO is the plugin's job.
    /// </summary>
    public sealed class LocalScoreEntry
    {
        public float Score;
        /// <summary>Local date/time ISO (no Z), e.g. 2026-12-13T15:04:05.</summary>
        public string WhenLocal;
        public int Level;
        public int ObstaclesPlaced;
        public float MaxAbsX;
        public bool LowerPlacement;
        public float FallSpeedFactor;
        public int ExtraEveryN;
        public int MaxObstacles;
        public string ModVersion;

        public string SettingsSummary()
        {
            return string.Format(CultureInfo.InvariantCulture,
                "x±{0:0.#} L={1} spd={2:0.##} +1/{3} cap={4}",
                MaxAbsX, LowerPlacement ? "on" : "off", FallSpeedFactor, ExtraEveryN, MaxObstacles);
        }
    }

    public sealed class LocalScoreboardDocument
    {
        public int Version = 1;
        public List<LocalScoreEntry> Entries = new List<LocalScoreEntry>();
    }

    public static class LocalScoreboard
    {
        public const int TopKeep = 50;
        public const int RecentKeep = 20;

        public static LocalScoreboardDocument Empty()
        {
            return new LocalScoreboardDocument();
        }

        /// <summary>Insert a run, keep top-by-score and recent-by-date union (deduped), trimmed.</summary>
        public static void AddRun(LocalScoreboardDocument doc, LocalScoreEntry entry)
        {
            if (doc == null || entry == null) return;
            if (doc.Entries == null) doc.Entries = new List<LocalScoreEntry>();
            doc.Entries.Add(entry);
            Trim(doc);
        }

        public static void Trim(LocalScoreboardDocument doc)
        {
            if (doc == null || doc.Entries == null || doc.Entries.Count == 0) return;
            // Reference equality — same instances from doc.Entries.
            var keep = new HashSet<LocalScoreEntry>();
            var byScore = new List<LocalScoreEntry>(doc.Entries);
            byScore.Sort(CompareScoreDesc);
            for (int i = 0; i < byScore.Count && i < TopKeep; i++)
                keep.Add(byScore[i]);
            var byDate = new List<LocalScoreEntry>(doc.Entries);
            byDate.Sort(CompareDateDesc);
            for (int i = 0; i < byDate.Count && i < RecentKeep; i++)
                keep.Add(byDate[i]);

            var next = new List<LocalScoreEntry>();
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                if (keep.Contains(doc.Entries[i]))
                    next.Add(doc.Entries[i]);
            }
            next.Sort(CompareScoreDesc);
            doc.Entries = next;
        }

        public static float BestScore(LocalScoreboardDocument doc)
        {
            if (doc == null || doc.Entries == null || doc.Entries.Count == 0) return 0f;
            float best = doc.Entries[0].Score;
            for (int i = 1; i < doc.Entries.Count; i++)
            {
                if (doc.Entries[i].Score > best) best = doc.Entries[i].Score;
            }
            return best;
        }

        public static int RankOf(LocalScoreboardDocument doc, LocalScoreEntry entry)
        {
            if (doc == null || entry == null || doc.Entries == null) return 0;
            var sorted = new List<LocalScoreEntry>(doc.Entries);
            sorted.Sort(CompareScoreDesc);
            for (int i = 0; i < sorted.Count; i++)
            {
                if (ReferenceEquals(sorted[i], entry))
                    return i + 1;
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (NearlyEqual(sorted[i].Score, entry.Score) && sorted[i].WhenLocal == entry.WhenLocal)
                    return i + 1;
            }
            return 0;
        }

        public static string Serialize(LocalScoreboardDocument doc)
        {
            if (doc == null) doc = Empty();
            var sb = new StringBuilder(512);
            sb.Append("{\"version\":");
            sb.Append(doc.Version <= 0 ? 1 : doc.Version);
            sb.Append(",\"entries\":[");
            if (doc.Entries != null)
            {
                for (int i = 0; i < doc.Entries.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    WriteEntry(sb, doc.Entries[i]);
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>Parse JSON; on failure returns null (caller backs up and starts fresh).</summary>
        public static LocalScoreboardDocument TryDeserialize(string json, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(json))
            {
                error = "empty";
                return null;
            }
            try
            {
                return Deserialize(json);
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
        }

        public static LocalScoreboardDocument Deserialize(string json)
        {
            var parser = new Tiny(json);
            parser.Expect('{');
            var doc = new LocalScoreboardDocument();
            bool first = true;
            while (!parser.TryConsume('}'))
            {
                if (!first) parser.Expect(',');
                first = false;
                string key = parser.ReadString();
                parser.Expect(':');
                if (key == "version") doc.Version = parser.ReadInt();
                else if (key == "entries") ReadEntries(parser, doc);
                else parser.SkipValue();
            }
            if (doc.Version <= 0) doc.Version = 1;
            return doc;
        }

        static void WriteEntry(StringBuilder sb, LocalScoreEntry e)
        {
            sb.Append("{\"score\":");
            sb.Append(e.Score.ToString("R", CultureInfo.InvariantCulture));
            sb.Append(",\"when\":\"");
            sb.Append(Escape(e.WhenLocal ?? ""));
            sb.Append("\",\"level\":");
            sb.Append(e.Level);
            sb.Append(",\"obstacles\":");
            sb.Append(e.ObstaclesPlaced);
            sb.Append(",\"maxAbsX\":");
            sb.Append(e.MaxAbsX.ToString("R", CultureInfo.InvariantCulture));
            sb.Append(",\"lower\":");
            sb.Append(e.LowerPlacement ? "true" : "false");
            sb.Append(",\"fall\":");
            sb.Append(e.FallSpeedFactor.ToString("R", CultureInfo.InvariantCulture));
            sb.Append(",\"everyN\":");
            sb.Append(e.ExtraEveryN);
            sb.Append(",\"cap\":");
            sb.Append(e.MaxObstacles);
            sb.Append(",\"mod\":\"");
            sb.Append(Escape(e.ModVersion ?? ""));
            sb.Append("\"}");
        }

        static void ReadEntries(Tiny parser, LocalScoreboardDocument doc)
        {
            parser.Expect('[');
            bool first = true;
            while (!parser.TryConsume(']'))
            {
                if (!first) parser.Expect(',');
                first = false;
                doc.Entries.Add(ReadEntry(parser));
            }
        }

        static LocalScoreEntry ReadEntry(Tiny parser)
        {
            parser.Expect('{');
            var e = new LocalScoreEntry();
            bool first = true;
            while (!parser.TryConsume('}'))
            {
                if (!first) parser.Expect(',');
                first = false;
                string key = parser.ReadString();
                parser.Expect(':');
                if (key == "score") e.Score = parser.ReadFloat();
                else if (key == "when" || key == "utc") e.WhenLocal = parser.ReadString();
                else if (key == "level") e.Level = parser.ReadInt();
                else if (key == "obstacles") e.ObstaclesPlaced = parser.ReadInt();
                else if (key == "maxAbsX") e.MaxAbsX = parser.ReadFloat();
                else if (key == "lower") e.LowerPlacement = parser.ReadBool();
                else if (key == "fall") e.FallSpeedFactor = parser.ReadFloat();
                else if (key == "everyN") e.ExtraEveryN = parser.ReadInt();
                else if (key == "cap") e.MaxObstacles = parser.ReadInt();
                else if (key == "mod") e.ModVersion = parser.ReadString();
                else parser.SkipValue();
            }
            return e;
        }

        static int CompareScoreDesc(LocalScoreEntry a, LocalScoreEntry b)
        {
            int c = b.Score.CompareTo(a.Score);
            if (c != 0) return c;
            return string.CompareOrdinal(b.WhenLocal, a.WhenLocal);
        }

        static int CompareDateDesc(LocalScoreEntry a, LocalScoreEntry b)
        {
            return string.CompareOrdinal(b.WhenLocal ?? "", a.WhenLocal ?? "");
        }

        static bool NearlyEqual(float a, float b)
        {
            float d = a - b;
            if (d < 0f) d = -d;
            return d < 0.01f;
        }

        static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        // Minimal JSON reader (same style as LayoutJson).
        sealed class Tiny
        {
            readonly string _s;
            int _i;
            public Tiny(string s) { _s = s; _i = 0; }
            public void Expect(char c)
            {
                SkipWs();
                if (_i >= _s.Length || _s[_i] != c) throw new FormatException("Expected '" + c + "' at " + _i);
                _i++;
            }
            public bool TryConsume(char c)
            {
                SkipWs();
                if (_i < _s.Length && _s[_i] == c) { _i++; return true; }
                return false;
            }
            public string ReadString()
            {
                SkipWs(); Expect('"');
                var sb = new StringBuilder();
                while (_i < _s.Length)
                {
                    char ch = _s[_i++];
                    if (ch == '"') return sb.ToString();
                    if (ch == '\\' && _i < _s.Length) sb.Append(_s[_i++]);
                    else sb.Append(ch);
                }
                throw new FormatException("Unterminated string");
            }
            public int ReadInt() { return (int)ReadFloat(); }
            public float ReadFloat()
            {
                SkipWs();
                int start = _i;
                if (_i < _s.Length && (_s[_i] == '-' || _s[_i] == '+')) _i++;
                while (_i < _s.Length && (char.IsDigit(_s[_i]) || _s[_i] == '.' || _s[_i] == 'e' || _s[_i] == 'E'))
                    _i++;
                float v;
                if (!float.TryParse(_s.Substring(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                    throw new FormatException("Bad number");
                return v;
            }
            public bool ReadBool()
            {
                SkipWs();
                if (_s.Substring(_i).StartsWith("true")) { _i += 4; return true; }
                if (_s.Substring(_i).StartsWith("false")) { _i += 5; return false; }
                throw new FormatException("Bad bool");
            }
            public void SkipValue()
            {
                SkipWs();
                if (_i >= _s.Length) throw new FormatException("end");
                char c = _s[_i];
                if (c == '"') { ReadString(); return; }
                if (c == '{') { SkipObject(); return; }
                if (c == '[') { SkipArray(); return; }
                if (c == 't' || c == 'f') { ReadBool(); return; }
                ReadFloat();
            }
            void SkipObject()
            {
                Expect('{'); bool first = true;
                while (!TryConsume('}'))
                {
                    if (!first) Expect(','); first = false;
                    ReadString(); Expect(':'); SkipValue();
                }
            }
            void SkipArray()
            {
                Expect('['); bool first = true;
                while (!TryConsume(']'))
                {
                    if (!first) Expect(','); first = false;
                    SkipValue();
                }
            }
            void SkipWs() { while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++; }
        }
    }
}
