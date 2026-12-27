// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using CP.XamlLEDControl.Avalonia;
using TUnit.Assertions;
using TUnit.Core;

namespace XamlLEDControl.Avalonia.Tests;

/// <summary>Verifies LED rendering and state behavior.</summary>
[NotInParallel]
public class LedTests
{
    /// <summary>The default LED diameter.</summary>
    private const int DefaultSize = 40;

    /// <summary>The default rendered ellipse diameter.</summary>
    private const int DefaultShapeWidth = 36;

    /// <summary>The default LED spacing.</summary>
    private const int DefaultSpacing = 2;

    /// <summary>The default inactive opacity.</summary>
    private const double DefaultOffOpacity = 0.4;

    /// <summary>The default animation duration.</summary>
    private const double DefaultAnimationDuration = 0.1;

    /// <summary>The number of LEDs in the test cluster.</summary>
    private const int ClusterCount = 2;

    /// <summary>The number of layout tracks.</summary>
    private const int LayoutTrackCount = 3;

    /// <summary>The configured square diameter.</summary>
    private const int CustomSize = 20;

    /// <summary>The configured spacing.</summary>
    private const int CustomSpacing = 7;

    /// <summary>The configured inactive opacity.</summary>
    private const double CustomOffOpacity = 0.2;

    /// <summary>The square corner radius.</summary>
    private const int CornerRadius = 2;

    /// <summary>An index beyond the cluster.</summary>
    private const int OutOfRangeLed = 100;

    /// <summary>The configured animation duration.</summary>
    private const double CustomAnimationDuration = 0.5;

    /// <summary>A small ellipse diameter.</summary>
    private const int SmallSize = 4;

    /// <summary>The configured font size.</summary>
    private const int CustomFontSize = 24;

    /// <summary>An invalid opacity.</summary>
    private const int InvalidOpacity = 2;

    /// <summary>The template layout extent.</summary>
    private const int TemplateExtent = 200;

    /// <summary>The updated label.</summary>
    private const string RunningText = "Running";

    /// <summary>Verifies the observable control contract.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task DefaultsAreIndependentAndRenderOff()
    {
        var first = new TestLed();
        var second = new TestLed();
        await Assert.That(ReferenceEquals(first.LedOnColors, second.LedOnColors)).IsFalse();
        await Assert.That(ReferenceEquals(first.LedOffColors, second.LedOffColors)).IsFalse();
        first.LedOnColors = [Colors.Green, Colors.Blue];
        await Assert.That(first.LedOnColors[1]).IsEqualTo(Colors.Blue);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        await Assert.That(second.LedOffColors.Count).IsEqualTo(1);
        await Assert.That(second.IsTrue).IsFalse();
        await Assert.That(second.ActiveLed).IsEqualTo(-1);
        await Assert.That(second.LEDSize).IsEqualTo(DefaultSize);
        await Assert.That(second.LedSpacing).IsEqualTo(DefaultSpacing);
        await Assert.That(second.OffOpacity).IsEqualTo(DefaultOffOpacity);
        await Assert.That(second.AnimationDurationSeconds).IsEqualTo(DefaultAnimationDuration);
        var grid = second.Attach();
        var shape = (Shape)((StackPanel)grid.Children[0]).Children[0];
        await Assert.That(shape).IsTypeOf<Ellipse>();
        await Assert.That(shape.Width).IsEqualTo(DefaultShapeWidth);
        await Assert.That(ColorOf(shape)).IsEqualTo(Colors.Red);
        second.IsTrue = true;
        await Assert.That(ColorOf(shape)).IsEqualTo(Colors.Green);
        second.IsTrue = false;
        await Assert.That(ColorOf(shape)).IsEqualTo(Colors.Red);
    }

    /// <summary>Verifies the observable control contract.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task PresenterRegistrationIsIdempotent()
    {
        var led = new TestLed();
        var grid = led.Attach();
        await Assert.That(led.Attach()).IsSameReferenceAs(grid);
        await Assert.That(grid.Children.Count).IsEqualTo(ClusterCount);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(LayoutTrackCount);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(LayoutTrackCount);
        await Assert.That(led.Register(null)).IsFalse();
        var unrelated = new ContentPresenter { Name = "Other" };
        _ = led.Register(unrelated);
        await Assert.That(unrelated.Content).IsNull();
        var occupied = new ContentPresenter { Name = "PART_ContentPresenter", Content = "Existing" };
        _ = led.Register(occupied);
        await Assert.That(occupied.Content).IsEqualTo("Existing");
    }

    /// <summary>Verifies the observable control contract.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task AppearanceAndClusterStateSurviveRebuilding()
    {
        var led = new TestLed { AnimationDurationSeconds = 0, LedOnColors = [Colors.Blue, Colors.Yellow], LedOffColors = [Colors.Black], ActiveLed = ClusterCount };
        var panel = (StackPanel)led.Attach().Children[0];
        await Assert.That(panel.Children.Count).IsEqualTo(ClusterCount);
        await Assert.That(panel.Children[0].Opacity).IsEqualTo(DefaultOffOpacity);
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(1);
        led.IsSquare = true;
        led.LEDSize = CustomSize;
        led.LedSpacing = CustomSpacing;
        led.OffOpacity = CustomOffOpacity;
        var square = (Rectangle)panel.Children[0];
        await Assert.That(square.Width).IsEqualTo(CustomSize);
        await Assert.That(square.RadiusX).IsEqualTo(CornerRadius);
        await Assert.That(square.Margin).IsEqualTo(new(CustomSpacing));
        await Assert.That(square.Opacity).IsEqualTo(CustomOffOpacity);
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(1);
        led.ActiveLed = 0;
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(CustomOffOpacity);
        led.ActiveLed = OutOfRangeLed;
        await Assert.That(panel.Children[0].Opacity).IsEqualTo(CustomOffOpacity);
        led.AnimationDurationSeconds = CustomAnimationDuration;
        await Assert.That(((Shape)panel.Children[0]).Transitions?.Count).IsEqualTo(1);
        led.IsSquare = false;
        led.LEDSize = SmallSize;
        await Assert.That(((Shape)panel.Children[0]).Width).IsEqualTo(SmallSize);
        led.DefaultOnColor = Colors.Purple;
        led.DefaultOffColor = Colors.Orange;
        led.IsTrue = true;
        await Assert.That(led.ActiveLed).IsEqualTo(-1);
        await Assert.That(led.DefaultOnColor).IsEqualTo(Colors.Purple);
        await Assert.That(led.DefaultOffColor).IsEqualTo(Colors.Orange);
        await Assert.That(ColorOf((Shape)panel.Children[0])).IsEqualTo(Colors.Purple);
        led.IsTrue = false;
        await Assert.That(ColorOf((Shape)panel.Children[0])).IsEqualTo(Colors.Orange);
        led.LedOnColors = [];
        await Assert.That(panel.Children.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the observable control contract.</summary>
    /// <param name="position">Text placement.</param>
    /// <param name="row">Expected row.</param>
    /// <param name="column">Expected column.</param>
    /// <returns>The verification task.</returns>
    [Test]
    [Arguments(TextPosition.Top, 0, 1)]
    [Arguments(TextPosition.Bottom, 2, 1)]
    [Arguments(TextPosition.Left, 1, 0)]
    [Arguments(TextPosition.Right, 1, 2)]
    [Arguments(TextPosition.Center, 1, 1)]
    public async Task TextPropertiesApplyBeforeAndAfterTemplate(TextPosition position, int row, int column)
    {
        var led = new TestLed { TextPosition = position, Text = "Ready", LedOrientation = Orientation.Vertical };
        var grid = led.Attach();
        var text = (TextBlock)grid.Children[1];
        await Assert.That(Grid.GetRow(text)).IsEqualTo(row);
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(column);
        await Assert.That(text.Text).IsEqualTo("Ready");
        await Assert.That(((StackPanel)grid.Children[0]).Orientation).IsEqualTo(Orientation.Vertical);
        led.Text = RunningText;
        led.FontSize = CustomFontSize;
        led.FontFamily = FontFamily.Default;
        led.FontWeight = FontWeight.Bold;
        led.Foreground = Brushes.Blue;
        await Assert.That(text.Text).IsEqualTo(RunningText);
        await Assert.That(text.FontSize).IsEqualTo(CustomFontSize);
        await Assert.That(text.FontWeight).IsEqualTo(FontWeight.Bold);
        await Assert.That(text.Foreground).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(led.Text).IsEqualTo(RunningText);
        await Assert.That(led.TextPosition).IsEqualTo(position);
        await Assert.That(led.LedOrientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>Verifies validation and the packaged default control theme.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task ValidationAndPackagedTheme()
    {
        var led = new TestLed();
        await Assert.That(() => { led.LEDSize = -1; }).Throws<ArgumentException>();
        await Assert.That(() => { led.LEDSize = double.NaN; }).Throws<ArgumentException>();
        await Assert.That(() => { led.LEDSize = double.PositiveInfinity; }).Throws<ArgumentException>();
        await Assert.That(() => { led.LedSpacing = -1; }).Throws<ArgumentException>();
        await Assert.That(() => { led.OffOpacity = double.NaN; }).Throws<ArgumentException>();
        await Assert.That(() => { led.AnimationDurationSeconds = -1; }).Throws<ArgumentException>();
        await Assert.That(() => { led.OffOpacity = InvalidOpacity; }).Throws<ArgumentException>();
        await Assert.That(() => { led.AnimationDurationSeconds = double.MaxValue; }).Throws<ArgumentException>();
        await Assert.That(() => { _ = led.SetValue((AvaloniaProperty)XamlLED.LedOnColorsProperty, null); }).Throws<ArgumentException>();
        await Assert.That(() => { _ = led.SetValue((AvaloniaProperty)XamlLED.LedOffColorsProperty, null); }).Throws<ArgumentException>();
        var palette = Array.AsReadOnly(new[] { Colors.Blue, Colors.Yellow });
        led.LedOnColors = palette;
        await Assert.That(led.LedOnColors).IsSameReferenceAs(palette);
        led.FontFamily = new("Arial");
        led.Background = Brushes.Black;
        var resources = new ResourceInclude(new Uri("avares://XamlLEDControl.Avalonia/")) { Source = new("avares://XamlLEDControl.Avalonia/XamlLED.axaml") };
        led.Theme = resources.Loaded[typeof(XamlLED)] as ControlTheme;
        led.ApplyTemplate();
        led.Measure(new(TemplateExtent, TemplateExtent));
        led.Arrange(new(0, 0, TemplateExtent, TemplateExtent));
        await Assert.That(led.Template).IsNotNull();
        await Assert.That(led.FontFamily.Name).IsEqualTo("Arial");
    }

    /// <summary>Reads the opaque center color of an LED fill.</summary>
    /// <param name="shape">The rendered LED.</param>
    /// <returns>The center color.</returns>
    /// <exception cref="InvalidOperationException">The shape has no LED gradient.</exception>
    private static Color ColorOf(Shape shape)
    {
        var color = (shape.Fill as RadialGradientBrush ?? throw new InvalidOperationException("Missing LED gradient.")).GradientStops[2].Color;
        return Color.FromRgb(color.R, color.G, color.B);
    }

    /// <summary>Exposes protected control hooks for verification.</summary>
    private sealed class TestLed : XamlLED
    {
        /// <summary>Registers a content presenter.</summary>
        /// <param name="presenter">The presenter.</param>
        /// <returns>Whether the presenter was registered.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Register(ContentPresenter? presenter) => RegisterContentPresenter(presenter);

        /// <summary>Attaches a presenter and returns the generated layout.</summary>
        /// <returns>The generated layout.</returns>
        /// <exception cref="InvalidOperationException">The control did not provide a layout.</exception>
        public Grid Attach()
        {
            var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
            _ = Register(presenter);
            return presenter.Content as Grid ?? throw new InvalidOperationException("Missing LED layout.");
        }
    }
}
