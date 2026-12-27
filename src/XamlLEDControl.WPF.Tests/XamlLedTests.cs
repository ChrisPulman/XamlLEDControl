// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CP.XamlLEDControl.WPF;

namespace XamlLEDControl.WPF.Tests;

/// <summary>Verifies the WPF LED dependency properties and rendered state.</summary>
public class XamlLedTests
{
    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    public Task DefaultsAreIndependentAndRendered() => Sta(async () =>
    {
        var first = new XamlLED();
        var second = new XamlLED();
        first.LedOnColors.Add(Colors.Blue);
        first.LedOffColors.Add(Colors.Yellow);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        await Assert.That(second.LedOffColors.Count).IsEqualTo(1);
        await Assert.That(second.DefaultOnColor).IsEqualTo(Colors.Green);
        await Assert.That(second.DefaultOffColor).IsEqualTo(Colors.Red);
        await Assert.That(second.IsTrue).IsFalse();
        await Assert.That(second.ActiveLed).IsEqualTo(-1);
        await Assert.That(second.LEDSize).IsEqualTo(40d);
        await Assert.That(second.LedSpacing).IsEqualTo(2d);
        await Assert.That(second.OffOpacity).IsEqualTo(0.4);
        await Assert.That(second.AnimationDurationSeconds).IsEqualTo(0.1);
        await Assert.That(Shapes(second).Count).IsEqualTo(1);
        await Assert.That(ColorOf(Shapes(second)[0])).IsEqualTo(Colors.Red);
        second.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        await Assert.That(Shapes(second).Count).IsEqualTo(1);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    public Task BooleanAndDefaultColorsWorkThroughDependencyProperties() => Sta(async () =>
    {
        var led = new XamlLED();
        led.DefaultOnColor = Colors.Blue;
        led.DefaultOffColor = Colors.Yellow;
        await Assert.That(led.LedOnColors[0]).IsEqualTo(Colors.Blue);
        await Assert.That(led.LedOffColors[0]).IsEqualTo(Colors.Yellow);
        led.IsTrue = true;
        await Assert.That(ColorOf(Shapes(led)[0])).IsEqualTo(Colors.Blue);
        led.IsTrue = false;
        await Assert.That(ColorOf(Shapes(led)[0])).IsEqualTo(Colors.Yellow);
        led.SetValue(XamlLED.DefaultOnColorProperty, Colors.Lime);
        led.SetValue(XamlLED.DefaultOffColorProperty, Colors.Orange);
        await Assert.That(led.LedOnColors[0]).IsEqualTo(Colors.Lime);
        await Assert.That(ColorOf(Shapes(led)[0])).IsEqualTo(Colors.Orange);
        led.ActiveLed = 1;
        led.ActiveLed = -1;
        await Assert.That(ColorOf(Shapes(led)[0])).IsEqualTo(Colors.Orange);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    public Task LayoutAndTypographyUpdateImmediately() => Sta(async () =>
    {
        var led = new XamlLED { Text = "Ready", Foreground = Brushes.Blue, FontSize = 22, FontFamily = new FontFamily("Arial"), FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic };
        var grid = (Grid)led.Content;
        var text = (TextBlock)grid.Children[1];
        foreach (var position in Enum.GetValues<TextPosition>())
        {
            led.TextPosition = position;
            await Assert.That(led.TextPosition).IsEqualTo(position);
            await Assert.That(Grid.GetRow(text)).IsEqualTo(position == TextPosition.Top ? 0 : position == TextPosition.Bottom ? 2 : 1);
            await Assert.That(Grid.GetColumn(text)).IsEqualTo(position == TextPosition.Left ? 0 : position == TextPosition.Right ? 2 : 1);
        }

        // An unknown position from a binding must not move the caption off its grid.
        led.TextPosition = (TextPosition)99;
        await Assert.That(Grid.GetRow(text)).IsEqualTo(1);
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(1);
        led.LedOrientation = Orientation.Vertical;
        await Assert.That(((StackPanel)grid.Children[0]).Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(text.Text).IsEqualTo("Ready");
        await Assert.That(text.Foreground).IsEqualTo(Brushes.Blue);
        await Assert.That(text.FontSize).IsEqualTo(22d);
        await Assert.That(text.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(text.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(text.FontFamily.Source).IsEqualTo("Arial");
        led.Text = null!;
        await Assert.That(text.Text).IsEqualTo(string.Empty);
        led.LedSpacing = 5;
        await Assert.That(Shapes(led)[0].Margin).IsEqualTo(new Thickness(5));
        led.IsSquare = true;
        led.LEDSize = 20;
        var square = (Rectangle)Shapes(led)[0];
        await Assert.That(square.Width).IsEqualTo(20d);
        await Assert.That(square.RadiusX).IsEqualTo(2d);
        await Assert.That(square.StrokeThickness).IsEqualTo(1d);
        led.IsSquare = false;
        await Assert.That(Shapes(led)[0].Width).IsEqualTo(16d);
        led.LEDSize = 3;
        await Assert.That(Shapes(led)[0].Width).IsEqualTo(3d);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    public Task ClusterTransitionsAndEmptyListsAreSafe() => Sta(async () =>
    {
        var led = new XamlLED { AnimationDurationSeconds = 0, LedOnColors = [Colors.Blue, Colors.Lime], LedOffColors = [] };
        led.ActiveLed = 1;
        led.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        var firstShape = Shapes(led)[0];
        await Assert.That(firstShape.Fill.Opacity).IsEqualTo(1d);
        led.OffOpacity = 0.8;
        await Assert.That(Shapes(led)[1].Fill.Opacity).IsEqualTo(0.8);
        led.AnimationDurationSeconds = 0.1;
        led.ActiveLed = 2;
        await Assert.That(Shapes(led)[0]).IsSameReferenceAs(firstShape);
        await Assert.That(firstShape.Fill.HasAnimatedProperties).IsTrue();
        led.AnimationDurationSeconds = 0;
        await Assert.That(firstShape.Fill.Opacity).IsEqualTo(0.8);
        await Assert.That(Shapes(led)[1].Fill.Opacity).IsEqualTo(1d);
        foreach (var index in new[] { 0, 1, 2, 3, -1 })
        {
            led.ActiveLed = index;
            led.OffOpacity = 0.2;
            await Assert.That(Shapes(led).Count).IsEqualTo(2);
        }

        led.IsTrue = true;
        await Assert.That(led.ActiveLed).IsEqualTo(-1);
        led.LedOffColors = [Colors.Red, Colors.Orange];
        led.IsTrue = false;
        await Assert.That(ColorOf(Shapes(led)[1])).IsEqualTo(Colors.Orange);
        led.OffOpacity = 0.3;
        led.IsTrue = true;
        led.OffOpacity = 0.4;
        await Assert.That(ColorOf(Shapes(led)[1])).IsEqualTo(Colors.Lime);
        led.IsTrue = false;
        led.ActiveLed = 1;
        await Assert.That(ColorOf(Shapes(led)[0])).IsEqualTo(Colors.Blue);
        led.IsTrue = true;
        await Assert.That(led.ActiveLed).IsEqualTo(-1);
        led.LedOnColors = [];
        led.LedSpacing = 1;
        await Assert.That(Shapes(led).Count).IsEqualTo(0);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    public Task InvalidValuesAreRejectedBeforeChangingVisuals() => Sta(async () =>
    {
        var led = new XamlLED();
        foreach (var property in new[] { XamlLED.LEDSizeProperty, XamlLED.LedSpacingProperty, XamlLED.AnimationDurationSecondsProperty })
        {
            foreach (var value in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                await Assert.That(() => led.SetValue(property, value)).Throws<ArgumentException>();
            }

            led.SetValue(property, 0d);
        }

        foreach (var value in new[] { -1d, 1.1, double.NaN, double.PositiveInfinity })
        {
            await Assert.That(() => led.OffOpacity = value).Throws<ArgumentException>();
        }

        await Assert.That(() => led.AnimationDurationSeconds = double.MaxValue).Throws<ArgumentException>();
        await Assert.That(() => led.LedOnColors = null!).Throws<ArgumentException>();
        await Assert.That(() => led.LedOffColors = null!).Throws<ArgumentException>();
    });

    private static List<Shape> Shapes(XamlLED led) => ((StackPanel)((Grid)led.Content).Children[0]).Children.Cast<Shape>().ToList();

    private static Color ColorOf(Shape shape) => ((RadialGradientBrush)shape.Fill).GradientStops[2].Color;

    private static Task Sta(Func<Task> action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action().GetAwaiter().GetResult();
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
