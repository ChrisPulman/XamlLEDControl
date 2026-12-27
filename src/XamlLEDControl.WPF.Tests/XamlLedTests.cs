// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using CP.XamlLEDControl.WPF;

namespace XamlLEDControl.WPF.Tests;

/// <summary>Verifies the WPF LED dependency properties and rendered state.</summary>
public class XamlLedTests
{
    /// <summary>The default led size used by the test scenarios.</summary>
    private const double DefaultLedSize = 40;

    /// <summary>The caption font size used by the test scenarios.</summary>
    private const double CaptionFontSize = 22;

    /// <summary>The square size used by the test scenarios.</summary>
    private const double SquareSize = 20;

    /// <summary>The round size used by the test scenarios.</summary>
    private const double RoundSize = 16;

    /// <summary>The small size used by the test scenarios.</summary>
    private const int SmallSize = 3;

    /// <summary>The second position used by the test scenarios.</summary>
    private const int SecondPosition = 2;

    /// <summary>The default spacing used by the test scenarios.</summary>
    private const double DefaultSpacing = 2;

    /// <summary>The updated spacing used by the test scenarios.</summary>
    private const double UpdatedSpacing = 5;

    /// <summary>The high off opacity used by the test scenarios.</summary>
    private const double HighOffOpacity = 0.8;

    /// <summary>The animation duration used by the test scenarios.</summary>
    private const double AnimationDuration = 0.1;

    /// <summary>The low off opacity used by the test scenarios.</summary>
    private const double LowOffOpacity = 0.2;

    /// <summary>The intermediate off opacity used by the test scenarios.</summary>
    private const double IntermediateOffOpacity = 0.3;

    /// <summary>The default off opacity used by the test scenarios.</summary>
    private const double DefaultOffOpacity = 0.4;

    /// <summary>The invalid opacity used by the test scenarios.</summary>
    private const double InvalidOpacity = 1.1;

    /// <summary>The unknown text position used by the test scenarios.</summary>
    private const TextPosition UnknownTextPosition = (TextPosition)99;

    /// <summary>Checks that replacing a bound palette updates the rendered cluster.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PaletteBindingTracksListAndReadOnlyReplacements() => Sta(static async () =>
    {
        var source = new XamlLED();
        var target = new XamlLED { ActiveLed = 1, AnimationDurationSeconds = 0 };
        _ = target.SetBinding(XamlLED.LedOnColorsProperty, new Binding(nameof(XamlLED.LedOnColors)) { Source = source, Mode = BindingMode.OneWay });
        var colors = new List<Color> { Colors.Blue, Colors.Yellow };
        source.LedOnColors = colors;
        await Assert.That(Shapes(target).Count).IsEqualTo(colors.Count);
        await Assert.That(ColorOf(Shapes(target)[1])).IsEqualTo(Colors.Yellow);
        source.LedOnColors = Array.AsReadOnly(new[] { Colors.Orange });
        await Assert.That(Shapes(target).Count).IsEqualTo(1);
        await Assert.That(ColorOf(Shapes(target)[0])).IsEqualTo(Colors.Orange);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DefaultsAreIndependentAndRendered() => Sta(static async () =>
    {
        var first = new XamlLED();
        var second = new XamlLED();
        await Assert.That(ReferenceEquals(first.LedOnColors, second.LedOnColors)).IsFalse();
        await Assert.That(ReferenceEquals(first.LedOffColors, second.LedOffColors)).IsFalse();
        first.LedOnColors = [Colors.Green, Colors.Blue];
        await Assert.That(first.LedOnColors[1]).IsEqualTo(Colors.Blue);
        first.LedOffColors = [Colors.Red, Colors.Yellow];
        await Assert.That(first.LedOffColors[1]).IsEqualTo(Colors.Yellow);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        await Assert.That(second.LedOffColors.Count).IsEqualTo(1);
        await Assert.That(second.DefaultOnColor).IsEqualTo(Colors.Green);
        await Assert.That(second.DefaultOffColor).IsEqualTo(Colors.Red);
        await Assert.That(second.IsTrue).IsFalse();
        await Assert.That(second.ActiveLed).IsEqualTo(-1);
        await Assert.That(second.LEDSize).IsEqualTo(DefaultLedSize);
        await Assert.That(second.LedSpacing).IsEqualTo(DefaultSpacing);
        await Assert.That(second.OffOpacity).IsEqualTo(DefaultOffOpacity);
        await Assert.That(second.AnimationDurationSeconds).IsEqualTo(AnimationDuration);
        await Assert.That(Shapes(second).Count).IsEqualTo(1);
        await Assert.That(ColorOf(Shapes(second)[0])).IsEqualTo(Colors.Red);
        second.RaiseEvent(new(FrameworkElement.LoadedEvent));
        await Assert.That(Shapes(second).Count).IsEqualTo(1);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task BooleanAndDefaultColorsWorkThroughDependencyProperties() => Sta(static async () =>
    {
        var led = new XamlLED { DefaultOnColor = Colors.Blue, DefaultOffColor = Colors.Yellow };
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task LayoutAndTypographyUpdateImmediately() => Sta(static async () =>
    {
        var led = new XamlLED { Text = "Ready", Foreground = Brushes.Blue, FontSize = CaptionFontSize, FontFamily = new("Arial"), FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic };
        var grid = (Grid)led.Content;
        var text = (TextBlock)grid.Children[1];
        foreach (var position in Enum.GetValues<TextPosition>())
        {
            led.TextPosition = position;
            await Assert.That(led.TextPosition).IsEqualTo(position);
            await Assert.That(Grid.GetRow(text)).IsEqualTo(position switch { TextPosition.Top => 0, TextPosition.Bottom => SecondPosition, _ => 1 });
            await Assert.That(Grid.GetColumn(text)).IsEqualTo(position switch { TextPosition.Left => 0, TextPosition.Right => SecondPosition, _ => 1 });
        }

        // An unknown position from a binding must not move the caption off its grid.
        led.TextPosition = UnknownTextPosition;
        await Assert.That(Grid.GetRow(text)).IsEqualTo(1);
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(1);
        led.LedOrientation = Orientation.Vertical;
        await Assert.That(((StackPanel)grid.Children[0]).Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(text.Text).IsEqualTo("Ready");
        await Assert.That(text.Foreground).IsEqualTo(Brushes.Blue);
        await Assert.That(text.FontSize).IsEqualTo(CaptionFontSize);
        await Assert.That(text.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(text.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(text.FontFamily.Source).IsEqualTo("Arial");
        led.SetValue(XamlLED.TextProperty, null);
        await Assert.That(text.Text).IsEqualTo(string.Empty);
        led.LedSpacing = UpdatedSpacing;
        await Assert.That(Shapes(led)[0].Margin).IsEqualTo(new(UpdatedSpacing));
        led.IsSquare = true;
        led.LEDSize = SquareSize;
        var square = (Rectangle)Shapes(led)[0];
        await Assert.That(square.Width).IsEqualTo(SquareSize);
        await Assert.That(square.RadiusX).IsEqualTo(DefaultSpacing);
        await Assert.That(square.StrokeThickness).IsEqualTo(1D);
        led.IsSquare = false;
        await Assert.That(Shapes(led)[0].Width).IsEqualTo(RoundSize);
        led.LEDSize = SmallSize;
        await Assert.That(Shapes(led)[0].Width).IsEqualTo(SmallSize);
    });

    /// <summary>Verifies control behavior on an STA thread.</summary>
    /// <returns>The test completion task.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ClusterTransitionsAndEmptyListsAreSafe() => Sta(static async () =>
    {
        var led = new XamlLED { AnimationDurationSeconds = 0, LedOnColors = [Colors.Blue, Colors.Lime], LedOffColors = [] };
        led.ActiveLed = 1;
        led.RaiseEvent(new(FrameworkElement.LoadedEvent));
        var firstShape = Shapes(led)[0];
        await Assert.That(firstShape.Fill.Opacity).IsEqualTo(1D);
        led.OffOpacity = HighOffOpacity;
        await Assert.That(Shapes(led)[1].Fill.Opacity).IsEqualTo(HighOffOpacity);
        led.AnimationDurationSeconds = AnimationDuration;
        led.ActiveLed = SecondPosition;
        await Assert.That(Shapes(led)[0]).IsSameReferenceAs(firstShape);
        await Assert.That(firstShape.Fill.HasAnimatedProperties).IsTrue();
        led.AnimationDurationSeconds = 0;
        await Assert.That(firstShape.Fill.Opacity).IsEqualTo(HighOffOpacity);
        await Assert.That(Shapes(led)[1].Fill.Opacity).IsEqualTo(1D);
        foreach (var index in new[] { 0, 1, SecondPosition, SmallSize, -1 })
        {
            led.ActiveLed = index;
            led.OffOpacity = LowOffOpacity;
            await Assert.That(Shapes(led).Count).IsEqualTo(SecondPosition);
        }

        led.IsTrue = true;
        await Assert.That(led.ActiveLed).IsEqualTo(-1);
        led.LedOffColors = [Colors.Red, Colors.Orange];
        led.IsTrue = false;
        await Assert.That(ColorOf(Shapes(led)[1])).IsEqualTo(Colors.Orange);
        led.OffOpacity = IntermediateOffOpacity;
        led.IsTrue = true;
        led.OffOpacity = DefaultOffOpacity;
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task InvalidValuesAreRejectedBeforeChangingVisuals() => Sta(static async () =>
    {
        var led = new XamlLED();
        foreach (var property in new[] { XamlLED.LEDSizeProperty, XamlLED.LedSpacingProperty, XamlLED.AnimationDurationSecondsProperty })
        {
            foreach (var value in new[] { -1D, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                await Assert.That(() => led.SetValue(property, value)).Throws<ArgumentException>();
            }

            led.SetValue(property, 0D);
        }

        foreach (var value in new[] { -1D, InvalidOpacity, double.NaN, double.PositiveInfinity })
        {
            await Assert.That(() => led.OffOpacity = value).Throws<ArgumentException>();
        }

        await Assert.That(() => led.AnimationDurationSeconds = double.MaxValue).Throws<ArgumentException>();
        await Assert.That(() => led.SetValue(XamlLED.LedOnColorsProperty, null)).Throws<ArgumentException>();
        await Assert.That(() => led.SetValue(XamlLED.LedOffColorsProperty, null)).Throws<ArgumentException>();
    });

    /// <summary>Gets the rendered LED shapes.</summary>
    /// <param name="led">The LED control.</param>
    /// <returns>The rendered shapes.</returns>
    private static List<Shape> Shapes(XamlLED led)
    {
        var result = new List<Shape>();
        foreach (Shape shape in ((StackPanel)((Grid)led.Content).Children[0]).Children)
        {
            result.Add(shape);
        }

        return result;
    }

    /// <summary>Gets a rendered shape's central color.</summary>
    /// <param name="shape">The rendered LED shape.</param>
    /// <returns>The central gradient color.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Color ColorOf(Shape shape) => ((RadialGradientBrush)shape.Fill).GradientStops[SecondPosition].Color;

    /// <summary>Runs asynchronous assertions on a dedicated STA dispatcher.</summary>
    /// <param name="action">The assertions to run.</param>
    /// <returns>The assertion completion task.</returns>
    private static Task Sta(Func<Task> action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            _ = dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    await action();
                    completion.SetResult();
                }
                catch (Exception error)
                {
                    completion.SetException(error);
                }
                finally
                {
                    dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
                }
            });
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
