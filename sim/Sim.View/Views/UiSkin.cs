using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Sim.View.Views
{
    /// <summary>
    /// The UI's skin (spec 033 §3.1, §4, ADR 0200): every colour the screens draw, by name, the text-on-face pairs the contrast rule
    /// checks, and the rendered frames (today the madder ribbon) with their 9-slice borders. Read from <c>Resources/Art/Ui/ui-skin.json</c>;
    /// pure, so the rules are tested by <c>dotnet test</c> and <c>UiKit</c> reads the same file in the game.
    /// </summary>
    public sealed class UiSkin
    {
        /// <summary>A colour as stored: sRGB bytes and alpha.</summary>
        public readonly struct Rgba
        {
            public readonly byte R, G, B, A;

            public Rgba(byte r, byte g, byte b, byte a) { R = r; G = g; B = b; A = a; }
        }

        /// <summary>A rendered frame: its size in pixels, its slice borders (left, top, right, bottom) and its measured face.</summary>
        public sealed class Frame
        {
            public string Name { get; internal set; }
            public int W { get; internal set; }
            public int H { get; internal set; }
            public int[] Slice { get; internal set; }
            public string Look { get; internal set; }
            public Rgba Face { get; internal set; }
        }

        private readonly Dictionary<string, Rgba> _colours = new Dictionary<string, Rgba>(StringComparer.Ordinal);

        /// <summary>Texture pixels a UI unit (the game sets <c>unitySliceScale</c> to its inverse).</summary>
        public int UnitPx { get; private set; } = 2;

        public List<Frame> Frames { get; } = new List<Frame>();

        /// <summary>Text colour name, then the face it sits on: a colour name or a frame's name (its measured face).</summary>
        public List<(string Text, string On)> Pairs { get; } = new List<(string, string)>();

        public IEnumerable<string> ColourNames { get { return _colours.Keys; } }

        public static UiSkin Parse(string json)
        {
            var skin = new UiSkin();
            JObject o = JObject.Parse(json);
            foreach (JProperty p in ((JObject)o["colours"]).Properties()) skin._colours.Add(p.Name, Hex((string)p.Value));
            foreach (JToken pair in (JArray)o["pairs"]) skin.Pairs.Add(((string)pair[0], (string)pair[1]));
            if (o["unitPx"] != null) skin.UnitPx = (int)o["unitPx"];
            if (o["frames"] is JArray frames)
                foreach (JToken f in frames)
                    skin.Frames.Add(new Frame
                    {
                        Name = (string)f["name"], W = (int)f["w"], H = (int)f["h"], Slice = new[] { (int)f["slice"][0], (int)f["slice"][1], (int)f["slice"][2], (int)f["slice"][3] }, // by index: no reflection (IL2CPP)
                        Look = (string)f["look"], Face = Hex((string)f["face"]),
                    });
            return skin;
        }

        /// <summary>A colour by name, or a frame's measured face; throws for a name the skin doesn't have (a typo is a bug, not a grey).</summary>
        public Rgba Colour(string name)
        {
            if (_colours.TryGetValue(name, out Rgba c)) return c;
            foreach (Frame f in Frames) if (f.Name == name) return f.Face;
            throw new KeyNotFoundException("The UI skin has no colour '" + name + "'");
        }

        public Frame FrameNamed(string name)
        {
            foreach (Frame f in Frames) if (f.Name == name) return f;
            throw new KeyNotFoundException("The UI skin has no frame '" + name + "'");
        }

        /// <summary>"#RRGGBB" or "#RRGGBBAA".</summary>
        public static Rgba Hex(string s)
        {
            if (s == null || s[0] != '#' || (s.Length != 7 && s.Length != 9)) throw new FormatException("Not a #RRGGBB(AA) colour: " + s);
            byte P(int i) => Convert.ToByte(s.Substring(i, 2), 16);
            return new Rgba(P(1), P(3), P(5), s.Length == 9 ? P(7) : (byte)255);
        }

        /// <summary>WCAG relative luminance of an sRGB colour (alpha ignored).</summary>
        public static double Luminance(Rgba c)
        {
            double Lin(byte v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
            return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        }

        /// <summary>WCAG contrast ratio, 1 to 21.</summary>
        public static double Contrast(Rgba a, Rgba b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        /// <summary>The frames' memory by <c>sprites.json</c>'s rule, w × h × 4/3 bytes (spec 033 AC-3).</summary>
        public long MemoryBytes()
        {
            long sum = 0;
            foreach (Frame f in Frames) sum += (long)f.W * f.H * 4 / 3;
            return sum;
        }
    }
}
