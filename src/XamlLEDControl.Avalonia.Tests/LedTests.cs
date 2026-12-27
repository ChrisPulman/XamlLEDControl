// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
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
    /// <summary>Verifies the observable control contract.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task DefaultsAreIndependentAndRenderOff()
    {
        var first = new TestLed();
        var second = new TestLed();
        first.LedOnColors.Add(Colors.Blue);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        await Assert.That(second.LedOffColors.Count).IsEqualTo(1);
        await Assert.That(second.IsTrue).IsFalse();
        await Assert.That(second.ActiveLed).IsEqualTo(-1);
        await Assert.That(second.LEDSize).IsEqualTo(40);
        await Assert.That(second.LedSpacing).IsEqualTo(2);
        await Assert.That(second.OffOpacity).IsEqualTo(0.4);
        await Assert.That(second.AnimationDurationSeconds).IsEqualTo(0.1);
        var grid = second.Attach();
        var shape = (Shape)((StackPanel)grid.Children[0]).Children[0];
        await Assert.That(shape).IsTypeOf<Ellipse>();
        await Assert.That(shape.Width).IsEqualTo(36);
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
        await Assert.That(grid.Children.Count).IsEqualTo(2);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(3);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(3);
        await Assert.That(led.Register(null!)).IsFalse();
        var unrelated = new ContentPresenter { Name = "Other" };
        led.Register(unrelated);
        await Assert.That(unrelated.Content).IsNull();
        var occupied = new ContentPresenter { Name = "PART_ContentPresenter", Content = "Existing" };
        led.Register(occupied);
        await Assert.That(occupied.Content).IsEqualTo("Existing");
    }

    /// <summary>Verifies the observable control contract.</summary>
    /// <returns>The verification task.</returns>
    [Test]
    public async Task AppearanceAndClusterStateSurviveRebuilding()
    {
        var led = new TestLed
        {
            AnimationDurationSeconds = 0,
            LedOnColors = [Colors.Blue, Colors.Yellow],
            LedOffColors = [Colors.Black],
            ActiveLed = 2,
        };
        var panel = (StackPanel)led.Attach().Children[0];
        await Assert.That(panel.Children.Count).IsEqualTo(2);
        await Assert.That(panel.Children[0].Opacity).IsEqualTo(0.4);
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(1);
        led.IsSquare = true;
        led.LEDSize = 20;
        led.LedSpacing = 7;
        led.OffOpacity = 0.2;
        var square = (Rectangle)panel.Children[0];
        await Assert.That(square.Width).IsEqualTo(20);
        await Assert.That(square.RadiusX).IsEqualTo(2);
        await Assert.That(square.Margin).IsEqualTo(new Thickness(7));
        await Assert.That(square.Opacity).IsEqualTo(0.2);
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(1);
        led.ActiveLed = 0;
        await Assert.That(panel.Children[1].Opacity).IsEqualTo(0.2);
        led.ActiveLed = 100;
        await Assert.That(panel.Children[0].Opacity).IsEqualTo(0.2);
        led.AnimationDurationSeconds = 0.5;
        await Assert.That(((Shape)panel.Children[0]).Transitions!.Count).IsEqualTo(1);
        led.IsSquare = false;
        led.LEDSize = 4;
        await Assert.That(((Shape)panel.Children[0]).Width).IsEqualTo(4);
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
        led.Text = "Running";
        led.FontSize = 24;
        led.FontFamily = FontFamily.Default;
        led.FontWeight = FontWeight.Bold;
        led.Foreground = Brushes.Blue;
        await Assert.That(text.Text).IsEqualTo("Running");
        await Assert.That(text.FontSize).IsEqualTo(24);
        await Assert.That(text.FontWeight).IsEqualTo(FontWeight.Bold);
        await Assert.That(text.Foreground).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(led.Text).IsEqualTo("Running");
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
        await Assert.That(() => { led.OffOpacity = 2; }).Throws<ArgumentException>();
        await Assert.That(() => { led.AnimationDurationSeconds = double.MaxValue; }).Throws<ArgumentException>();
        await Assert.That(() => { led.LedOnColors = null!; }).Throws<ArgumentException>();
        await Assert.That(() => { led.LedOffColors = null!; }).Throws<ArgumentException>();
        await Assert.That(() => led.Change(null!)).Throws<ArgumentNullException>();
        led.FontFamily = new FontFamily("Arial");
        led.Background = Brushes.Black;
        var resources = new ResourceInclude(new Uri("avares://XamlLEDControl.Avalonia/"))
        {
            Source = new Uri("avares://XamlLEDControl.Avalonia/XamlLED.axaml"),
        };
        led.Theme = (ControlTheme)resources.Loaded[typeof(XamlLED)]!;
        led.ApplyTemplate();
        led.Measure(new Size(200, 200));
        led.Arrange(new Rect(0, 0, 200, 200));
        await Assert.That(led.Template).IsNotNull();
        await Assert.That(led.FontFamily.Name).IsEqualTo("Arial");
    }

    private static Color ColorOf(Shape shape)
    {
        var color = ((RadialGradientBrush)shape.Fill!).GradientStops[2].Color;
        return Color.FromRgb(color.R, color.G, color.B);
    }

    private sealed class TestLed : XamlLED
    {
        public void Change(AvaloniaPropertyChangedEventArgs change) => OnPropertyChanged(change);

        public bool Register(ContentPresenter presenter) => RegisterContentPresenter(presenter);

        public Grid Attach()
        {
            var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
            Register(presenter);
            return (Grid)presenter.Content!;
        }
    }
}
