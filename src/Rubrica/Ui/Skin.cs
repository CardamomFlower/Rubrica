using System;
using System.Windows.Media;
using Rubrica.Model;

namespace Rubrica.Ui
{
    /// What a cover is made of.
    enum Grain { Leather, Cloth, Board }

    /// One look of the binder. The screens are written with the colours of the first one, the
    /// blue leather; the others dye those same colours - paper, metal, desk - so that a page has
    /// its lights and shadows in the same places whatever it is made of.
    sealed class Skin
    {
        public string Id;               // as book.xml writes it
        public string Name;             // as the page that offers them calls it, in English (see Lang)
        public string Cover;            // the colour it comes in; the operator may pick another
        public Grain Grain;
        public bool Stitched = true;
        public Color Pencil, Red, Rule;
        public Color Label;             // what is typed on the tabs along the top
        public Color Marker = Css.Rgba(250, 220, 80, 0.75);   // over what a search found
        public Color Field = Colors.White, FieldEdge = Css.Hex("#767676");   // the inside of a tick box or a radio, and its ring
        public Color[] Inks;            // one per pen, for names and titles
        public Color[] LinkInks;        // the same pens, a little lighter, for numbers and addresses
        Dye paper, metal, desk;         // null = as the screens are written

        // ---- which one, and how it is written on ---------------------------------------------

        public static readonly Skin[] All = { Leather(), Cloth(), Board(), Night() };

        public static Skin Current = All[0];
        static int pen;

        /// The size of what is written about people, in the lists and on the card: 1 = as designed.
        public static double Scale = 1;

        /// The solid red of a stamp, a tick, a radio's dot: white is written on it, so it is the
        /// same on every paper.
        public static readonly Color SolidRed = Css.Hex("#b3261e");

        public static Color Ink { get { return Current.Inks[pen]; } }
        public static Color LinkInk { get { return Current.LinkInks[pen]; } }

        /// The colours a cover can be dyed; each skin's own is one of them.
        public static readonly string[] Covers = { "#2450a0", "#2f5d46", "#7a2323", "#b08d5f", "#6a4a78", "#4a5a70", "#26282e" };

        /// Takes the look a book asks for. A name or a number this version does not know - a book
        /// edited by hand, or by a later Rubrica - gives the first of each.
        public static void Use(Book book)
        {
            Current = Array.Find(All, s => s.Id == book.Skin) ?? All[0];
            pen = book.Pen >= 0 && book.Pen < Current.Inks.Length ? book.Pen : 0;
            Scale = book.TextSize == TextSize.Small ? 0.88 : book.TextSize == TextSize.Large ? 1.2 : 1;
        }

        /// A measure of that writing at the chosen size, on a whole pixel.
        public static double Scaled(double pixels)
        {
            return Math.Round(pixels * Scale);
        }

        // ---- the materials -------------------------------------------------------------------

        public Color Paper(string hex) { return paper == null ? Css.Hex(hex) : paper.Of(hex); }
        public Color Metal(string hex) { return metal == null ? Css.Hex(hex) : metal.Of(hex); }
        public Color Desk(string hex) { return desk == null ? Css.Hex(hex) : desk.Of(hex); }

        /// Blue leather, cream paper, steel rings.
        static Skin Leather()
        {
            return new Skin
            {
                Id = "leather", Name = "LEATHER", Cover = "#2450a0", Grain = Grain.Leather,
                Pencil = Css.Hex("#6b6252"), Red = Css.Hex("#b3261e"), Rule = Css.Hex("#8a7f6a"), Label = Css.Hex("#3b3324"),
                Inks = Hexes("#1b2233", "#1c3f94", "#1d4a33", "#55301a"),
                LinkInks = Hexes("#2a3352", "#23469a", "#25503a", "#6a4025"),
            };
        }

        /// Green linen, brass rings, a paler paper, a walnut desk.
        static Skin Cloth()
        {
            return new Skin
            {
                Id = "cloth", Name = "LINEN", Cover = "#2f5d46", Grain = Grain.Cloth, Stitched = false,
                Pencil = Css.Hex("#655f50"), Red = Css.Hex("#b3261e"), Rule = Css.Hex("#87806c"), Label = Css.Hex("#3b3324"),
                Inks = Hexes("#1f2620", "#1c3f94", "#1d4a33", "#55301a"),
                LinkInks = Hexes("#33403a", "#23469a", "#25503a", "#6a4025"),
                paper = new Dye("#cfc3a4", "#fdfaf1", "#d3cbb4", "#fffdf6"),
                metal = new Dye("#000000", "#ffffff", "#2b1c08", "#a8803a", "#fff3cf"),
                desk = new Dye("#0a0907", "#2b2620", "#120a05", "#4a2f1c"),
            };
        }

        /// Brown cardboard, black rings, white paper, a slate desk.
        static Skin Board()
        {
            return new Skin
            {
                Id = "board", Name = "CARDBOARD", Cover = "#b08d5f", Grain = Grain.Board, Stitched = false,
                Pencil = Css.Hex("#5f5f5c"), Red = Css.Hex("#b3261e"), Rule = Css.Hex("#83837d"), Label = Css.Hex("#33342f"),
                Inks = Hexes("#202224", "#1c3f94", "#1d4a33", "#55301a"),
                LinkInks = Hexes("#36393d", "#23469a", "#25503a", "#6a4025"),
                paper = new Dye("#cfc3a4", "#fdfaf1", "#cfcec8", "#ffffff"),
                metal = new Dye("#000000", "#ffffff", "#060607", "#3a3b3e", "#b9bac0"),
                desk = new Dye("#0a0907", "#2b2620", "#15181b", "#454c53"),
            };
        }

        /// Black leather and dark paper, for a dim room.
        static Skin Night()
        {
            return new Skin
            {
                Id = "night", Name = "NIGHT", Cover = "#26282e", Grain = Grain.Leather,
                Pencil = Css.Hex("#a89f8d"), Red = Css.Hex("#ff8e80"), Rule = Css.Hex("#857d6e"), Label = Css.Hex("#d2c9b6"), Marker = Css.Rgba(200, 130, 20, 0.5),
                Field = Css.Hex("#45413a"), FieldEdge = Css.Hex("#a89f8d"),
                Inks = Hexes("#eee7d8", "#b4ccff", "#a5dcb6", "#eec08f"),
                LinkInks = Hexes("#d3d6de", "#bccfff", "#bae3c7", "#f0cea9"),
                paper = new Dye("#cfc3a4", "#fdfaf1", "#1c1a18", "#3a3630"),
                metal = new Dye("#000000", "#ffffff", "#08080a", "#4a4b50", "#b4b6be"),
                desk = new Dye("#0a0907", "#2b2620", "#040405", "#17181b"),
            };
        }


        static Color[] Hexes(params string[] hexes)
        {
            return Array.ConvertAll(hexes, Css.Hex);
        }

        /// Re-colours the colours the screens are written with: each keeps its place between the
        /// darkest and the lightest of its kind, and takes the colour a ramp has at that place.
        sealed class Dye
        {
            readonly double darkest, lightest;
            readonly Color[] ramp;

            public Dye(string darkest, string lightest, params string[] ramp)
            {
                this.darkest = Lightness(Css.Hex(darkest));
                this.lightest = Lightness(Css.Hex(lightest));
                this.ramp = Hexes(ramp);
            }

            public Color Of(string hex)
            {
                double at = (Lightness(Css.Hex(hex)) - darkest) / (lightest - darkest);
                at = Math.Min(Math.Max(at, 0), 1) * (ramp.Length - 1);
                int i = Math.Min((int)at, ramp.Length - 2);
                Color a = ramp[i], b = ramp[i + 1];
                double t = at - i;
                return Color.FromRgb(Between(a.R, b.R, t), Between(a.G, b.G, t), Between(a.B, b.B, t));
            }

            static byte Between(byte from, byte to, double t) { return (byte)Math.Round(from + t * (to - from)); }

            static double Lightness(Color c) { return 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B; }
        }
    }
}
