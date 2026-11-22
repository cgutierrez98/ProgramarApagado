using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ProgramarApagado.Helpers
{
    public static class ProgressBarAnimator
    {
        public static readonly DependencyProperty EnableAnimationProperty = DependencyProperty.RegisterAttached(
            "EnableAnimation",
            typeof(bool),
            typeof(ProgressBarAnimator),
            new PropertyMetadata(false, OnEnableAnimationChanged));

        public static void SetEnableAnimation(DependencyObject element, bool value) => element.SetValue(EnableAnimationProperty, value);
        public static bool GetEnableAnimation(DependencyObject element) => (bool)element.GetValue(EnableAnimationProperty);

        private static void OnEnableAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is System.Windows.Controls.ProgressBar pb)
            {
                if ((bool)e.NewValue)
                {
                    pb.SizeChanged += Pb_SizeOrValueChanged;
                    pb.ValueChanged += Pb_SizeOrValueChanged;
                }
                else
                {
                    pb.SizeChanged -= Pb_SizeOrValueChanged;
                    pb.ValueChanged -= Pb_SizeOrValueChanged;
                }
            }
        }

        private static void Pb_SizeOrValueChanged(object? sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.ProgressBar pb)
            {
                pb.ApplyTemplate();
                var indicator = pb.Template.FindName("PART_Indicator", pb) as FrameworkElement;
                if (indicator == null) return;

                double target = 0;
                if (pb.Maximum > pb.Minimum)
                {
                    var percent = (pb.Value - pb.Minimum) / (pb.Maximum - pb.Minimum);
                    target = Math.Max(0, Math.Min(1, percent)) * (pb.ActualWidth);
                }

                // Animate Width
                var anim = new DoubleAnimation
                {
                    To = target,
                    Duration = TimeSpan.FromMilliseconds(300),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                indicator.BeginAnimation(FrameworkElement.WidthProperty, anim);
            }
        }
    }
}
