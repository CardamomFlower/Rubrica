using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Rubrica.Ui
{
    /// One line of text drawn glyph by glyph. WPF 4.6 has no letter-spacing, and the
    /// design uses it on almost every label, so the glyph advances are set by hand here.
    /// The element is sized like a CSS line box: text width (letter-spacing included)
    /// by line-height, with the baseline where a browser would put it.
    sealed class GlyphText : FrameworkElement
    {
        /// Consecutive glyphs that come from the same font file.
        sealed class Run
        {
            public GlyphTypeface Face;
            public readonly List<ushort> Glyphs = new List<ushort>();
            public readonly List<double> Advances = new List<double>();
            public double Width;
        }

        readonly FontSpec font;
        readonly string text;
        readonly double size, letterSpacing, baseline, lineHeight;
        readonly List<Run> runs = new List<Run>();
        List<Run> whole;            // all of a text that was cut short, to run under the mouse; null = it fits
        double width, wholeWidth;
        Brush brush;

        /// Optional CSS text-shadow: the same glyphs painted first, moved by ShadowOffset.
        public Brush ShadowBrush;
        public Vector ShadowOffset;

        int markStart, markLength;   // the part drawn on a yellow marker (<mark>): none by default

        /// lineHeight: CSS line-height in pixels; NaN means "normal".
        /// maxWidth: text that does not fit is cut and ends in "...".
        public GlyphText(string text, FontSpec font, double size, Color color, double letterSpacing = 0,
                         double lineHeight = double.NaN, double maxWidth = double.PositiveInfinity)
        {
            this.font = font;
            this.text = text;
            this.size = size;
            this.letterSpacing = letterSpacing;
            brush = Css.Fill(color);
            IsHitTestVisible = false;   // clicks go to whatever the text is written on

            double ascent = font.Ascent(size), descent = font.Descent(size);
            this.lineHeight = double.IsNaN(lineHeight) ? ascent + descent : lineHeight;
            // Half of the extra (or missing) line height goes above the text, rounded down.
            baseline = ascent + Math.Floor((this.lineHeight - (ascent + descent)) / 2);

            Layout(text);
            if (width > maxWidth)
            {
                whole = new List<Run>(runs);
                wholeWidth = width;
                Cut(maxWidth);
                IsHitTestVisible = true;    // the mouse has something to find here; a click still goes on to what is under it
                Follow(this);
            }
        }

        // ---- a text that does not fit -----------------------------------------------------------

        /// How far the text has run to the left, in pixels. WPF: a "dependency property" is one that
        /// an animation can drive; AffectsRender draws the text again whenever it changes.
        static readonly DependencyProperty ScrolledProperty =
            DependencyProperty.Register("Scrolled", typeof(double), typeof(GlyphText), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        const double ScrollSpeed = 70;      // pixels a second: slow enough to read
        const double ScrollDelay = 0.3;     // so that a mouse just passing by moves nothing

        FrameworkElement hoverArea;

        public bool IsCut { get { return whole != null; } }

        /// The text runs when the mouse is anywhere on that element - the row or the tab it is
        /// written on - and not only on the letters.
        public void ScrollsWith(FrameworkElement area)
        {
            if (whole != null) Follow(area);
        }

        void Follow(FrameworkElement area)
        {
            if (hoverArea != null)
            {
                hoverArea.MouseEnter -= RunToEnd;
                hoverArea.MouseLeave -= Rest;
            }
            hoverArea = area;
            area.MouseEnter += RunToEnd;
            area.MouseLeave += Rest;
        }

        /// Under the mouse the text runs until its end is in sight, and stays there to be read.
        void RunToEnd(object sender, System.Windows.Input.MouseEventArgs e)
        {
            double hidden = wholeWidth - width;
            Motion.Go(this, ScrolledProperty, hidden, hidden / ScrollSpeed, ScrollDelay);
        }

        void Rest(object sender, System.Windows.Input.MouseEventArgs e)
        {
            Motion.Stop(this, ScrolledProperty, 0);
        }

        /// How far it has run, and how far it can (for the tests).
        internal double Scrolled { get { return (double)GetValue(ScrolledProperty); } }
        internal double Hidden { get { return whole == null ? 0 : wholeWidth - width; } }

        /// Keeps as many characters as fit with "..." after them. The search starts from a guess
        /// (widths are roughly proportional) and walks to the exact edge from there, instead of
        /// laying the whole text out again for every character taken off its end.
        void Cut(double maxWidth)
        {
            int keep = Math.Max(1, Math.Min(text.Length - 1, (int)(text.Length * maxWidth / width)));
            Layout(Shortened(keep));
            while (width <= maxWidth && keep < text.Length - 1)      // too cautious: take characters back
            {
                Layout(Shortened(keep + 1));
                if (width > maxWidth) break;
                keep++;
            }
            while (width > maxWidth && keep > 1) Layout(Shortened(--keep));   // too long: take more off
            Layout(Shortened(keep));
        }

        const char VariationMark = (char)0xFE0F;   // follows some emoji, and is nothing to see

        string Shortened(int keep)
        {
            if (keep > 1 && char.IsHighSurrogate(text[keep - 1])) keep--;   // not half an emoji
            return text.Substring(0, keep).TrimEnd() + "...";
        }

        /// What it was asked to write - in full, even when it is drawn cut short.
        public string Text { get { return text; } }

        /// Draws the characters from start, length of them, over a yellow marker, as the
        /// search results mark what was found.
        public void Mark(int start, int length)
        {
            markStart = start;
            markLength = length;
            InvalidateVisual();
        }

        public double TextWidth { get { return width; } }
        public double LineHeight { get { return lineHeight; } }

        public Color Foreground
        {
            set
            {
                brush = Css.Fill(value);
                InvalidateVisual();   // WPF: ask for OnRender to be called again
            }
        }

        /// Several lines: a word that would cross maxWidth moves to the next line, as in a browser.
        public static StackPanel Wrap(string text, FontSpec font, double size, Color color,
                                      double letterSpacing, double lineHeight, double maxWidth)
        {
            var lines = new StackPanel();
            string line = "";
            foreach (string whole in text.Split(' '))
            foreach (string word in Pieces(whole, font, size, color, letterSpacing, maxWidth))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && new GlyphText(longer, font, size, color, letterSpacing).TextWidth > maxWidth)
                {
                    lines.Children.Add(new GlyphText(line, font, size, color, letterSpacing, lineHeight) { HorizontalAlignment = HorizontalAlignment.Left });
                    line = word;
                }
                else
                {
                    line = longer;
                }
            }
            lines.Children.Add(new GlyphText(line, font, size, color, letterSpacing, lineHeight) { HorizontalAlignment = HorizontalAlignment.Left });
            return lines;
        }

        /// A word wider than a whole line - a long file name - is cut where the line ends, as
        /// overflow-wrap: anywhere does. Any other word comes back as it is.
        static IEnumerable<string> Pieces(string word, FontSpec font, double size, Color color, double letterSpacing, double maxWidth)
        {
            while (word.Length > 1 && new GlyphText(word, font, size, color, letterSpacing).TextWidth > maxWidth)
            {
                int fits = 1;
                while (fits + 1 < word.Length && new GlyphText(word.Substring(0, fits + 1), font, size, color, letterSpacing).TextWidth <= maxWidth) fits++;
                if (char.IsHighSurrogate(word[fits - 1])) fits += fits > 1 ? -1 : 1;   // never half an emoji
                if (fits >= word.Length) break;
                yield return word.Substring(0, fits);
                word = word.Substring(fits);
            }
            yield return word;
        }

        /// Turns the characters into glyphs, one for each. A character the design font lacks is
        /// taken from one of Windows' own, and one that nobody has is written "?": a name must
        /// never look empty.
        void Layout(string text)
        {
            runs.Clear();   // (whole, when there is one, has its own list)
            width = 0;
            for (int i = 0; i < text.Length; i++)
            {
                // An emoji is two chars: the first draws it, the second - like the invisible mark
                // that may follow - takes no room.
                bool silent = text[i] == VariationMark || char.IsLowSurrogate(text[i]) && i > 0 && char.IsHighSurrogate(text[i - 1]);
                bool pair = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
                int character = silent ? ' ' : pair ? char.ConvertToUtf32(text[i], text[i + 1]) : text[i];

                GlyphTypeface face = font.Face;
                ushort glyph;
                if (!face.CharacterToGlyphMap.TryGetValue(character, out glyph))
                {
                    face = AppFonts.OtherWith(character) ?? font.Face;
                    if (!face.CharacterToGlyphMap.TryGetValue(character, out glyph)) glyph = face.CharacterToGlyphMap['?'];
                }

                if (runs.Count == 0 || runs[runs.Count - 1].Face != face)
                    runs.Add(new Run { Face = face });
                Run run = runs[runs.Count - 1];

                double advance = silent ? 0 : face.AdvanceWidths[glyph] * size + letterSpacing;
                run.Glyphs.Add(glyph);
                run.Advances.Add(advance);
                run.Width += advance;
                width += advance;
            }
        }

        // WPF layout: how much room the element asks for.
        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(width, lineHeight);
        }

        // WPF drawing: the equivalent of JUCE's paint().
        protected override void OnRender(DrawingContext dc)
        {
            if (whole == null)
            {
                Draw(dc, runs);
                return;
            }
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, lineHeight));   // for the mouse to find: letters alone have holes
            double scrolled = Scrolled;
            if (scrolled <= 0)
            {
                Draw(dc, runs);
                return;
            }
            dc.PushClip(new RectangleGeometry(new Rect(0, -size, width, lineHeight + 2 * size)));
            dc.PushTransform(new TranslateTransform(-scrolled, 0));
            Draw(dc, whole);
            dc.Pop();
            dc.Pop();
        }

        void Draw(DrawingContext dc, List<Run> runs)
        {
            if (markLength > 0) dc.DrawRectangle(Css.Fill(Skin.Current.Marker), null, MarkedArea(runs));

            double x = 0;
            foreach (Run run in runs)
            {
                if (ShadowBrush != null)
                    dc.DrawGlyphRun(ShadowBrush, Glyphs(run, new Point(x + ShadowOffset.X, baseline + ShadowOffset.Y)));
                dc.DrawGlyphRun(brush, Glyphs(run, new Point(x, baseline)));
                x += run.Width;
            }
        }

        /// The marker covers the marked glyphs, as tall as the font's own line (ascent plus
        /// descent), whatever the line height around it - which is how a browser paints <mark>.
        Rect MarkedArea(List<Run> runs)
        {
            double left = 0, right = 0;
            int i = 0;
            foreach (Run run in runs)
                foreach (double advance in run.Advances)
                {
                    if (i < markStart) left += advance;
                    if (i < markStart + markLength) right += advance;
                    i++;
                }
            double ascent = font.Ascent(size), descent = font.Descent(size);
            return new Rect(left, baseline - ascent, Math.Max(0, right - left), ascent + descent);
        }

        GlyphRun Glyphs(Run run, Point origin)
        {
            return new GlyphRun(run.Face, 0, false, size, run.Glyphs, origin, run.Advances,
                                null, null, null, null, null, null);
        }
    }
}
