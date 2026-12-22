using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace Rubrica.Ui
{
    /// The two movements there are: a text too long for its place running to its end, and a slip
    /// rising from the pocket. Both start under the mouse, end by themselves and leave nothing
    /// running behind: the window stays open for months.
    static class Motion
    {
        /// The movement an object is in the middle of, so that one that was overtaken by another
        /// does not have the last word.
        static readonly DependencyProperty CurrentProperty =
            DependencyProperty.RegisterAttached("Current", typeof(object), typeof(Motion), new PropertyMetadata(null));

        /// Takes a value from where it is to "to". WPF: an animation is a clock that feeds a
        /// property; when it ends it goes on holding the value. Here the value is written down and
        /// the clock is thrown away instead.
        public static void Go(DependencyObject target, DependencyProperty property, double to, double seconds, double delay = 0, bool softEnd = false)
        {
            var move = new DoubleAnimation(to, new Duration(TimeSpan.FromSeconds(seconds))) { BeginTime = TimeSpan.FromSeconds(delay) };
            if (softEnd) move.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            Timeline.SetDesiredFrameRate(move, 30);   // enough for the eye, and half the work for a PC without a graphics card
            target.SetValue(CurrentProperty, move);
            move.Completed += delegate
            {
                if (target.GetValue(CurrentProperty) == move) Stop(target, property, to);
            };
            ((IAnimatable)target).BeginAnimation(property, move, HandoffBehavior.SnapshotAndReplace);
        }

        /// Ends whatever is under way and leaves the value there.
        public static void Stop(DependencyObject target, DependencyProperty property, double value)
        {
            target.ClearValue(CurrentProperty);
            ((IAnimatable)target).BeginAnimation(property, null);
            target.SetValue(property, value);
        }

        /// True while something is moving (the tests ask).
        internal static bool IsMoving(DependencyObject target)
        {
            return target.GetValue(CurrentProperty) != null;
        }
    }
}
