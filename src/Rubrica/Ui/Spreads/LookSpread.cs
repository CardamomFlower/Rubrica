using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Rubrica.Model;
using static Rubrica.Ui.Lang;

namespace Rubrica.Ui
{
    /// How the binder looks and is written in: on the left what it is made of and the colour of
    /// its cover, on the right the name on the plate, the ink and the size of the writing. It
    /// changes the book itself and says so through the two events; saving and drawing the binder
    /// again are MainWindow's business.
    sealed class LookSpread
    {
        /// Another look was picked: save, and build the binder again in it.
        public event Action Changed;

        /// The name on the cover changed: save. Nothing on these pages shows it.
        public event Action Named;

        const double PageWidth = 300, SampleWidth = 140, SampleHeight = 104;

        readonly Book book;
        PaperLine name;
        bool typing;   // the caret was in the name when a choice was clicked: it goes back there

        public LookSpread(Book book)
        {
            this.book = book;
        }

        // ---- left page: the binder -------------------------------------------------------------

        public FrameworkElement Left()
        {
            var page = new StackPanel { Width = PageWidth };
            page.Children.Add(Controls.PageHeader(T("LOOK"), T("THE BINDER")));

            page.Children.Add(Group(T("MADE OF")));
            for (int i = 0; i < Skin.All.Length; i += 2)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, i == 0 ? 8 : 12, 0, 0) };
                row.Children.Add(Sample(Skin.All[i]));
                FrameworkElement second = Sample(Skin.All[i + 1]);
                second.Margin = new Thickness(PageWidth - 2 * SampleWidth, 0, 0, 0);
                row.Children.Add(second);
                page.Children.Add(row);
            }

            page.Children.Add(Group(T("COLOR OF THE COVER")));
            var covers = Choices();
            for (int i = 0; i < Skin.Covers.Length; i++)
            {
                string colour = Skin.Covers[i];
                bool chosen = string.Equals(book.Cover, colour, StringComparison.OrdinalIgnoreCase);
                Add(covers, Controls.ColourChoice(Css.Hex(colour), chosen, "look-cover-" + i), () => book.Cover = colour);
            }
            page.Children.Add(covers);
            return page;
        }

        /// A small open binder in that skin, and its name beside a radio button. Picking it also
        /// takes the colour it comes in; the colours below dye it another.
        FrameworkElement Sample(Skin skin)
        {
            var sample = Controls.Id(new Canvas { Width = SampleWidth, Height = SampleHeight + 34, Background = Brushes.Transparent, Cursor = Cursors.Hand }, "look-skin-" + skin.Id);
            var radius = new CornerRadius(7);
            Canvas binder = Css.Box(SampleWidth, SampleHeight, radius, new[] { Css.Fill(Css.Hex(skin.Cover)), BinderView.Sheen(SampleWidth, SampleHeight) },
                                    Shadow.Outer(0, 3, 6, Css.Rgba(0, 0, 0, 0.4)));
            binder.Children.Add(BinderView.Texture(Textures.Cover(skin.Grain, (int)SampleWidth, (int)SampleHeight), SampleWidth, SampleHeight, radius));

            const double pageW = 56, pageH = 84;
            for (int side = 0; side < 2; side++)
            {
                var paper = Css.Linear(side == 0 ? 270 : 90, pageW, pageH, Css.At(skin.Paper("#dfd3b5"), 0), Css.At(skin.Paper("#efe7d1"), 12), Css.At(skin.Paper("#f5efdd"), 100));
                Canvas leaf = Css.Place(binder, Css.Box(pageW, pageH, new CornerRadius(2), paper), side == 0 ? 11 : SampleWidth - 11 - pageW, 10);
                Css.Place(leaf, new Rectangle { Width = 34, Height = 3, Fill = Css.Fill(skin.Inks[0]) }, 8, 12);
                for (int line = 0; line < 4; line++)
                {
                    Css.Place(leaf, new Rectangle { Width = 2, Height = 2, Fill = Css.Fill(skin.Red) }, 8, 25 + line * 13);
                    Css.Place(leaf, new Rectangle { Width = 24 + line * 7 % 13, Height = 2, Fill = Css.Fill(skin.LinkInks[0]) }, 14, 25 + line * 13);
                    Css.Place(leaf, new Rectangle { Width = 18, Height = 1, Fill = Css.Fill(skin.Pencil) }, 14, 30 + line * 13);
                }
            }
            var ring = Css.SvgLinear(true, Css.At(skin.Metal("#5c5c5a"), 0), Css.At(skin.Metal("#fbfbfa"), 35), Css.At(skin.Metal("#4b4b49"), 100));
            foreach (double y in new double[] { 22, 32, 68, 78 })
                Css.Place(binder, new Rectangle { Width = 22, Height = 4, RadiusX = 2, RadiusY = 2, Fill = ring }, SampleWidth / 2 - 11, y);
            Css.BrightenOnHover(binder, radius);
            sample.Children.Add(binder);

            Css.Place(sample, Controls.Radio(skin == Skin.Current), 0, SampleHeight + 10);
            var label = new GlyphText(T(skin.Name), AppFonts.Hand, 20, Controls.Ink);
            Css.Place(sample, label, 28, SampleHeight + 10 + Math.Floor((20 - label.LineHeight) / 2));

            sample.MouseLeftButtonUp += delegate
            {
                if (skin == Skin.Current && book.Cover == skin.Cover) return;
                Pick(delegate
                {
                    book.Skin = skin.Id;
                    book.Cover = skin.Cover;
                });
            };
            return sample;
        }

        // ---- right page: the writing -------------------------------------------------------------

        public FrameworkElement Right()
        {
            var page = new StackPanel { Width = PageWidth };
            page.Children.Add(Controls.PageHeader("", T("THE WRITING")));

            page.Children.Add(Group(T("NAME ON THE COVER")));
            CommitName();   // whatever made the page be drawn again, a name being typed is not lost
            name = new PaperLine(PageWidth, "look-name") { Text = book.Name };
            name.Box.LostKeyboardFocus += delegate { CommitName(); };
            name.Box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                CommitName();
                e.Handled = true;
            };
            page.Children.Add(name);
            if (typing) name.TakeCaret();
            typing = false;

            page.Children.Add(Group(T("INK")));
            var inks = Choices();
            for (int i = 0; i < Skin.Current.Inks.Length; i++)
            {
                int pen = i;
                Add(inks, Controls.ColourChoice(Skin.Current.Inks[i], Skin.Current.Inks[i] == Skin.Ink, "look-ink-" + i), () => book.Pen = pen);
            }
            page.Children.Add(inks);

            page.Children.Add(Group(T("SIZE OF NAMES AND NUMBERS")));
            var sizes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            sizes.Children.Add(SizeChoice(T("SMALL"), TextSize.Small, "look-size-small"));
            sizes.Children.Add(SizeChoice(T("NORMAL"), TextSize.Normal, "look-size-normal"));
            sizes.Children.Add(SizeChoice(T("LARGE"), TextSize.Large, "look-size-large"));
            page.Children.Add(sizes);

            // What the three choices above come to, written as the lists write it.
            page.Children.Add(Group(T("LIKE THIS")));
            var like = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            like.Children.Add(Line(T("Name Surname"), AppFonts.Hand, 22, Controls.Ink, 0.5, 24, 0));
            like.Children.Add(Line(T("ROLE / ORG"), AppFonts.Type, 10, Controls.Pencil, 1.5, 14, 12));
            like.Children.Add(Line("+39 000 000 0000", AppFonts.Hand, 17, Skin.LinkInk, 0, 20, 12));
            page.Children.Add(like);
            return page;
        }

        static GlyphText Line(string text, FontSpec font, double size, Color color, double spacing, double height, double indent)
        {
            return new GlyphText(text, font, size * Skin.Scale, color, spacing, Skin.Scaled(height)) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(indent, 1, 0, 0) };
        }

        /// The name as typed goes into the book, blank included: then the cover carries the program's own.
        public void CommitName()
        {
            if (name == null) return;
            string typed = Clean.Line(name.Text);
            if (typed == book.Name) return;
            book.Name = typed;
            if (Named != null) Named();
        }

        FrameworkElement SizeChoice(string label, TextSize size, string id)
        {
            var text = new GlyphText(label, AppFonts.Hand, 20, Controls.Ink);
            var choice = Controls.Id(new Canvas { Width = 25 + text.TextWidth, Height = 44, Margin = new Thickness(0, 0, 8, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand }, id);
            Css.Place(choice, Controls.Radio(book.TextSize == size), 0, 12);
            Css.Place(choice, text, 25, Math.Floor((44 - text.LineHeight) / 2 + 0.5));
            choice.MouseLeftButtonUp += delegate
            {
                if (book.TextSize != size) Pick(() => book.TextSize = size);
            };
            return choice;
        }

        // ---- pieces --------------------------------------------------------------------------

        static FrameworkElement Group(string caption)
        {
            GlyphText text = Controls.Caption(caption);
            text.Margin = new Thickness(0, 20, 0, 0);
            return text;
        }

        static StackPanel Choices()
        {
            return new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        }

        void Add(StackPanel row, Canvas swatch, Action choose)
        {
            swatch.Margin = new Thickness(row.Children.Count == 0 ? 0 : 14, 0, 0, 0);
            swatch.MouseLeftButtonUp += delegate { Pick(choose); };
            row.Children.Add(swatch);
        }

        void Pick(Action choose)
        {
            typing = name != null && name.HasCaret;
            CommitName();
            choose();
            if (Changed != null) Changed();
        }
    }
}
