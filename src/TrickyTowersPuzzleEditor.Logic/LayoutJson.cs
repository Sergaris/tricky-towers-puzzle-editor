using System;
using System.Globalization;
using System.Text;

namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Hand-rolled JSON for the layout schema so Logic is testable without UnityEngine.JsonUtility.
    /// On-disk format matches SPEC (version, levels[].level/blocks[].x/dy/variant).
    /// </summary>
    public static class LayoutJson
    {
        public static string Serialize(LayoutDocument doc)
        {
            if (doc == null) throw new ArgumentNullException("doc");
            var sb = new StringBuilder(256);
            sb.Append("{\"version\":");
            sb.Append(doc.Version);
            sb.Append(",\"levels\":[");
            for (int i = 0; i < doc.Levels.Count; i++)
            {
                if (i > 0) sb.Append(',');
                WriteLevel(sb, doc.Levels[i]);
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public static LayoutDocument Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new FormatException("Layout JSON is empty.");
            var parser = new TinyJson(json);
            parser.Expect('{');
            var doc = new LayoutDocument();
            bool first = true;
            while (!parser.TryConsume('}'))
            {
                if (!first) parser.Expect(',');
                first = false;
                string key = parser.ReadString();
                parser.Expect(':');
                if (key == "version")
                    doc.Version = parser.ReadInt();
                else if (key == "levels")
                    ReadLevels(parser, doc);
                else
                    parser.SkipValue();
            }
            if (doc.Version <= 0) doc.Version = 1;
            return doc;
        }

        private static void WriteLevel(StringBuilder sb, LayoutLevel level)
        {
            sb.Append("{\"level\":");
            sb.Append(level.Level);
            sb.Append(",\"blocks\":[");
            for (int i = 0; i < level.Blocks.Count; i++)
            {
                if (i > 0) sb.Append(',');
                LayoutBlock b = level.Blocks[i];
                sb.Append("{\"x\":");
                sb.Append(b.X.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append(",\"dy\":");
                sb.Append(b.Dy);
                sb.Append(",\"variant\":");
                sb.Append(b.Variant);
                sb.Append('}');
            }
            sb.Append("]}");
        }

        private static void ReadLevels(TinyJson parser, LayoutDocument doc)
        {
            parser.Expect('[');
            bool first = true;
            while (!parser.TryConsume(']'))
            {
                if (!first) parser.Expect(',');
                first = false;
                doc.Levels.Add(ReadLevel(parser));
            }
        }

        private static LayoutLevel ReadLevel(TinyJson parser)
        {
            parser.Expect('{');
            var level = new LayoutLevel();
            bool first = true;
            while (!parser.TryConsume('}'))
            {
                if (!first) parser.Expect(',');
                first = false;
                string key = parser.ReadString();
                parser.Expect(':');
                if (key == "level")
                    level.Level = parser.ReadInt();
                else if (key == "blocks")
                    ReadBlocks(parser, level);
                else
                    parser.SkipValue();
            }
            return level;
        }

        private static void ReadBlocks(TinyJson parser, LayoutLevel level)
        {
            parser.Expect('[');
            bool first = true;
            while (!parser.TryConsume(']'))
            {
                if (!first) parser.Expect(',');
                first = false;
                level.Blocks.Add(ReadBlock(parser));
            }
        }

        private static LayoutBlock ReadBlock(TinyJson parser)
        {
            parser.Expect('{');
            var block = new LayoutBlock();
            bool first = true;
            while (!parser.TryConsume('}'))
            {
                if (!first) parser.Expect(',');
                first = false;
                string key = parser.ReadString();
                parser.Expect(':');
                if (key == "x")
                    block.X = parser.ReadFloat();
                else if (key == "dy")
                    block.Dy = parser.ReadInt();
                else if (key == "variant")
                    block.Variant = parser.ReadInt();
                else
                    parser.SkipValue();
            }
            if (block.Variant < 1) block.Variant = 1;
            return block;
        }

        private sealed class TinyJson
        {
            private readonly string _s;
            private int _i;

            public TinyJson(string s)
            {
                _s = s;
                _i = 0;
            }

            public void Expect(char c)
            {
                SkipWs();
                if (_i >= _s.Length || _s[_i] != c)
                    throw new FormatException("Expected '" + c + "' at " + _i);
                _i++;
            }

            public bool TryConsume(char c)
            {
                SkipWs();
                if (_i < _s.Length && _s[_i] == c)
                {
                    _i++;
                    return true;
                }
                return false;
            }

            public string ReadString()
            {
                SkipWs();
                Expect('"');
                var sb = new StringBuilder();
                while (_i < _s.Length)
                {
                    char ch = _s[_i++];
                    if (ch == '"') return sb.ToString();
                    if (ch == '\\' && _i < _s.Length)
                    {
                        char esc = _s[_i++];
                        sb.Append(esc);
                    }
                    else sb.Append(ch);
                }
                throw new FormatException("Unterminated string");
            }

            public int ReadInt()
            {
                return (int)ReadFloat();
            }

            public float ReadFloat()
            {
                SkipWs();
                int start = _i;
                if (_i < _s.Length && (_s[_i] == '-' || _s[_i] == '+')) _i++;
                while (_i < _s.Length && (char.IsDigit(_s[_i]) || _s[_i] == '.' || _s[_i] == 'e' || _s[_i] == 'E'))
                    _i++;
                string num = _s.Substring(start, _i - start);
                float v;
                if (!float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                    throw new FormatException("Bad number: " + num);
                return v;
            }

            public void SkipValue()
            {
                SkipWs();
                if (_i >= _s.Length) throw new FormatException("Unexpected end");
                char c = _s[_i];
                if (c == '"') { ReadString(); return; }
                if (c == '{') { SkipObject(); return; }
                if (c == '[') { SkipArray(); return; }
                ReadFloat();
            }

            private void SkipObject()
            {
                Expect('{');
                bool first = true;
                while (!TryConsume('}'))
                {
                    if (!first) Expect(',');
                    first = false;
                    ReadString();
                    Expect(':');
                    SkipValue();
                }
            }

            private void SkipArray()
            {
                Expect('[');
                bool first = true;
                while (!TryConsume(']'))
                {
                    if (!first) Expect(',');
                    first = false;
                    SkipValue();
                }
            }

            private void SkipWs()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }
        }
    }
}
