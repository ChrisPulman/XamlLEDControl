// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace CP.XamlLEDControl.WinUI;

/// <summary>A bindable WinUI LED indicator or one-based selectable LED cluster.</summary>
[DebuggerDisplay("Text = {Text}, ActiveLed = {ActiveLed}, IsTrue = {IsTrue}")]
public sealed class XamlLED : ContentControl
{
    /// <summary>Identifies the <see cref="LedOrientation"/> dependency property.</summary>
    public static readonly DependencyProperty LedOrientationProperty = DependencyProperty.Register(
        nameof(LedOrientation),
        typeof(Orientation),
        typeof(XamlLED),
        new(Orientation.Horizontal, OnPropertyChanged));

    /// <summary>Identifies the <see cref="IsTrue"/> dependency property.</summary>
    public static readonly DependencyProperty IsTrueProperty = DependencyProperty.Register(
        nameof(IsTrue),
        typeof(bool),
        typeof(XamlLED),
        new(false, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedOnColors"/> dependency property.</summary>
    public static readonly DependencyProperty LedOnColorsProperty = DependencyProperty.Register(
        nameof(LedOnColors),
        typeof(IReadOnlyList<Color>),
        typeof(XamlLED),
        new(null, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedOffColors"/> dependency property.</summary>
    public static readonly DependencyProperty LedOffColorsProperty = DependencyProperty.Register(
        nameof(LedOffColors),
        typeof(IReadOnlyList<Color>),
        typeof(XamlLED),
        new(null, OnPropertyChanged));

    /// <summary>Identifies the <see cref="DefaultOnColor"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultOnColorProperty = DependencyProperty.Register(
        nameof(DefaultOnColor),
        typeof(Color),
        typeof(XamlLED),
        new(Colors.Green, OnPropertyChanged));

    /// <summary>Identifies the <see cref="DefaultOffColor"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultOffColorProperty = DependencyProperty.Register(
        nameof(DefaultOffColor),
        typeof(Color),
        typeof(XamlLED),
        new(Colors.Red, OnPropertyChanged));

    /// <summary>Identifies the <see cref="OffOpacity"/> dependency property.</summary>
    public static readonly DependencyProperty OffOpacityProperty = DependencyProperty.Register(
        nameof(OffOpacity),
        typeof(double),
        typeof(XamlLED),
        new(0.4D, OnPropertyChanged));

    /// <summary>Identifies the <see cref="ActiveLed"/> dependency property.</summary>
    public static readonly DependencyProperty ActiveLedProperty = DependencyProperty.Register(
        nameof(ActiveLed),
        typeof(int),
        typeof(XamlLED),
        new(-1, OnPropertyChanged));

    /// <summary>Identifies the <see cref="TextPosition"/> dependency property.</summary>
    public static readonly DependencyProperty TextPositionProperty = DependencyProperty.Register(
        nameof(TextPosition),
        typeof(TextPosition),
        typeof(XamlLED),
        new(TextPosition.Center, OnPropertyChanged));

    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(XamlLED),
        new(string.Empty, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LEDSize"/> dependency property.</summary>
    public static readonly DependencyProperty LEDSizeProperty = DependencyProperty.Register(
        nameof(LEDSize),
        typeof(double),
        typeof(XamlLED),
        new(40D, OnPropertyChanged));

    /// <summary>Identifies the <see cref="IsSquare"/> dependency property.</summary>
    public static readonly DependencyProperty IsSquareProperty = DependencyProperty.Register(
        nameof(IsSquare),
        typeof(bool),
        typeof(XamlLED),
        new(false, OnPropertyChanged));

    /// <summary>Identifies the <see cref="AnimationDurationSeconds"/> dependency property.</summary>
    public static readonly DependencyProperty AnimationDurationSecondsProperty = DependencyProperty.Register(
        nameof(AnimationDurationSeconds),
        typeof(double),
        typeof(XamlLED),
        new(0.1D, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty LedSpacingProperty = DependencyProperty.Register(
        nameof(LedSpacing),
        typeof(double),
        typeof(XamlLED),
        new(2D, OnPropertyChanged));

    /// <summary>Number of rows and columns in the caption layout.</summary>
    private const int LayoutCellCount = 3;

    /// <summary>Last row and column in the caption layout.</summary>
    private const int LastLayoutCell = 2;

    /// <summary>Fallback LED dimensions.</summary>
    private const double DefaultSize = 40;

    /// <summary>Fallback LED margin.</summary>
    private const double DefaultSpacing = 2;

    /// <summary>Fallback off-state opacity.</summary>
    private const double DefaultOffOpacity = 0.4;

    /// <summary>LED corner radius scaling factor.</summary>
    private const double CornerRadiusDivisor = 10;

    /// <summary>LED outline thickness scaling factor.</summary>
    private const double StrokeThicknessDivisor = 20;

    /// <summary>Inner gradient alpha component.</summary>
    private const byte InnerGradientAlpha = 150;

    /// <summary>Middle gradient alpha component.</summary>
    private const byte MiddleGradientAlpha = 200;

    /// <summary>Inner gradient stop position.</summary>
    private const double InnerGradientOffset = 0.1;

    /// <summary>Middle gradient stop position.</summary>
    private const double MiddleGradientOffset = 0.4;

    /// <summary>Minimum opacity difference that triggers animation.</summary>
    private const double OpacityTolerance = 0.00001;

    /// <summary>Maximum duration accepted for an opacity animation.</summary>
    private const double MaximumAnimationSeconds = 3600;

    /// <summary>Storyboards currently owned by the control.</summary>
    private readonly List<Storyboard> _animations = [];

    /// <summary>Root layout for the indicator and caption.</summary>
    private readonly Grid _layout = new();

    /// <summary>Panel containing the LED shapes.</summary>
    private readonly StackPanel _ledPanel = new();

    /// <summary>Caption displayed beside the LEDs.</summary>
    private readonly TextBlock _text = new();

    /// <summary>Initializes a new instance of the <see cref="XamlLED"/> class.</summary>
    public XamlLED()
    {
        for (var i = 0; i < LayoutCellCount; i++)
        {
            _layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        _layout.Children.Add(_ledPanel);
        _layout.Children.Add(_text);
        Content = _layout;
        _text.SetBinding(TextBlock.ForegroundProperty, new Binding { Source = this, Path = new(nameof(Foreground)) });
        _text.SetBinding(TextBlock.FontSizeProperty, new Binding { Source = this, Path = new(nameof(FontSize)) });
        _text.SetBinding(TextBlock.FontFamilyProperty, new Binding { Source = this, Path = new(nameof(FontFamily)) });
        _text.SetBinding(TextBlock.FontWeightProperty, new Binding { Source = this, Path = new(nameof(FontWeight)) });
        _text.SetBinding(TextBlock.FontStyleProperty, new Binding { Source = this, Path = new(nameof(FontStyle)) });
        LedOnColors = (Color[])[Colors.Green];
        LedOffColors = (Color[])[Colors.Red];
        Unloaded += (_, _) => StopAnimations();
        Loaded += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>Gets or sets LedOrientation.</summary>
    public Orientation LedOrientation
    {
        get => (Orientation)GetValue(LedOrientationProperty);
        set => SetValue(LedOrientationProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the indicator is on.</summary>
    public bool IsTrue
    {
        get => (bool)GetValue(IsTrueProperty);
        set => SetValue(IsTrueProperty, value);
    }

    /// <summary>Gets or sets the on colors. Each entry creates one LED.</summary>
    [Description("Each on color defines one LED in the cluster.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOnColors
    {
        get => (IReadOnlyList<Color>)GetValue(LedOnColorsProperty);
        set => SetValue(LedOnColorsProperty, value);
    }

    /// <summary>Gets or sets the off colors paired with the on colors in boolean mode.</summary>
    [Description("Supply one off color per LED for boolean mode.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOffColors
    {
        get => (IReadOnlyList<Color>)GetValue(LedOffColorsProperty);
        set => SetValue(LedOffColorsProperty, value);
    }

    /// <summary>Gets or sets DefaultOnColor.</summary>
    public Color DefaultOnColor
    {
        get => (Color)GetValue(DefaultOnColorProperty);
        set => SetValue(DefaultOnColorProperty, value);
    }

    /// <summary>Gets or sets DefaultOffColor.</summary>
    public Color DefaultOffColor
    {
        get => (Color)GetValue(DefaultOffColorProperty);
        set => SetValue(DefaultOffColorProperty, value);
    }

    /// <summary>Gets or sets OffOpacity.</summary>
    public double OffOpacity
    {
        get => (double)GetValue(OffOpacityProperty);
        set => SetValue(OffOpacityProperty, value);
    }

    /// <summary>Gets or sets ActiveLed.</summary>
    public int ActiveLed
    {
        get => (int)GetValue(ActiveLedProperty);
        set => SetValue(ActiveLedProperty, value);
    }

    /// <summary>Gets or sets TextPosition.</summary>
    public TextPosition TextPosition
    {
        get => (TextPosition)GetValue(TextPositionProperty);
        set => SetValue(TextPositionProperty, value);
    }

    /// <summary>Gets or sets Text.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets LEDSize.</summary>
    public double LEDSize
    {
        get => (double)GetValue(LEDSizeProperty);
        set => SetValue(LEDSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether LEDs are square.</summary>
    public bool IsSquare
    {
        get => (bool)GetValue(IsSquareProperty);
        set => SetValue(IsSquareProperty, value);
    }

    /// <summary>Gets or sets AnimationDurationSeconds.</summary>
    public double AnimationDurationSeconds
    {
        get => (double)GetValue(AnimationDurationSecondsProperty);
        set => SetValue(AnimationDurationSecondsProperty, value);
    }

    /// <summary>Gets or sets LedSpacing.</summary>
    public double LedSpacing
    {
        get => (double)GetValue(LedSpacingProperty);
        set => SetValue(LedSpacingProperty, value);
    }

    /// <summary>Refreshes the visual state after a dependency property changes.</summary>
    /// <param name="sender">The indicator that changed.</param>
    /// <param name="args">The dependency property change.</param>
    private static void OnPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (XamlLED)sender;
        if (args.Property == DefaultOnColorProperty)
        {
            control.LedOnColors = (Color[])[(Color)args.NewValue];
        }
        else if (args.Property == DefaultOffColorProperty)
        {
            control.LedOffColors = (Color[])[(Color)args.NewValue];
        }
        else if (args.Property == IsTrueProperty && control.ActiveLed != -1)
        {
            control.ActiveLed = -1;
        }

        control.Refresh(args.Property == ActiveLedProperty || args.Property == OffOpacityProperty);
    }

    /// <summary>Returns a finite nonnegative value or its fallback.</summary>
    /// <param name="value">The requested value.</param>
    /// <param name="fallback">The fallback value.</param>
    /// <returns>The validated value.</returns>
    private static double FiniteNonnegative(double value, double fallback) => double.IsFinite(value) && value >= 0 ? value : fallback;

    /// <summary>Stops the storyboards owned by this indicator.</summary>
    private void StopAnimations()
    {
        foreach (var animation in _animations)
        {
            animation.Stop();
        }
    }

    /// <summary>Rebuilds the LED shapes and updates caption placement.</summary>
    /// <param name="animate">Whether opacity changes should animate.</param>
    private void Refresh(bool animate = false)
    {
        var previousOpacities = new List<double>();
        foreach (var child in _ledPanel.Children)
        {
            previousOpacities.Add(child.Opacity);
        }

        StopAnimations();
        _animations.Clear();
        _text.Text = Text ?? string.Empty;
        _ledPanel.Orientation = LedOrientation;
        _ledPanel.Children.Clear();
        var onColors = LedOnColors ?? Array.Empty<Color>();
        var offColors = LedOffColors ?? Array.Empty<Color>();
        var size = FiniteNonnegative(LEDSize, DefaultSize);
        var spacing = FiniteNonnegative(LedSpacing, DefaultSpacing);
        var opacity = double.IsFinite(OffOpacity) ? Math.Clamp(OffOpacity, 0, 1) : DefaultOffOpacity;
        for (var i = 0; i < onColors.Count; i++)
        {
            var shape = CreateLed(i, onColors, offColors, size, spacing, opacity);
            _ledPanel.Children.Add(shape);
            AnimateOpacity(shape, i, previousOpacities, animate);
        }

        PositionCaption();
    }

    /// <summary>Creates an LED using its selected state and paired color.</summary>
    /// <param name="index">The zero-based LED index.</param>
    /// <param name="onColors">The on-state palette.</param>
    /// <param name="offColors">The off-state palette.</param>
    /// <param name="size">The LED dimensions.</param>
    /// <param name="spacing">The LED margin.</param>
    /// <param name="opacity">The off-state opacity.</param>
    /// <returns>The configured LED shape.</returns>
    private Shape CreateLed(int index, IReadOnlyList<Color> onColors, IReadOnlyList<Color> offColors, double size, double spacing, double opacity)
    {
        var paired = ActiveLed == -1 && offColors.Count == onColors.Count;
        var selected = ActiveLed == -1 ? paired && IsTrue : ActiveLed == index + 1;
        var color = !selected && paired ? offColors[index] : onColors[index];
        var shape = CreateShape(index, size, spacing, color);
        shape.Opacity = paired || selected ? 1 : opacity;
        return shape;
    }

    /// <summary>Creates a shape with the indicator's gradient and outline.</summary>
    /// <param name="index">The zero-based LED index.</param>
    /// <param name="size">The LED dimensions.</param>
    /// <param name="spacing">The surrounding margin.</param>
    /// <param name="color">The gradient base color.</param>
    /// <returns>The configured LED shape.</returns>
    private Shape CreateShape(int index, double size, double spacing, Color color)
    {
        Shape shape = IsSquare ? new Rectangle { RadiusX = size / CornerRadiusDivisor, RadiusY = size / CornerRadiusDivisor } : new Ellipse();
        shape.Name = $"LED{index + 1}";
        shape.Width = size;
        shape.Height = size;
        shape.Margin = new(spacing);
        shape.Fill = new RadialGradientBrush
        {
            GradientStops =
            {
                new GradientStop { Color = Color.FromArgb(InnerGradientAlpha, color.R, color.G, color.B), Offset = InnerGradientOffset },
                new GradientStop { Color = Color.FromArgb(MiddleGradientAlpha, color.R, color.G, color.B), Offset = MiddleGradientOffset },
                new GradientStop { Color = color, Offset = 1 },
            },
        };
        shape.Stroke = new SolidColorBrush(Colors.DarkGray);
        shape.StrokeThickness = size / StrokeThicknessDivisor;
        return shape;
    }

    /// <summary>Animates an LED when its previous opacity is available and differs.</summary>
    /// <param name="shape">The updated LED shape.</param>
    /// <param name="index">The zero-based LED index.</param>
    /// <param name="previousOpacities">The previous shape opacities.</param>
    /// <param name="animate">Whether animation was requested.</param>
    private void AnimateOpacity(Shape shape, int index, List<double> previousOpacities, bool animate)
    {
        if (!animate || !IsLoaded || ActiveLed == -1 || index >= previousOpacities.Count)
        {
            return;
        }

        if (Math.Abs(previousOpacities[index] - shape.Opacity) <= OpacityTolerance || AnimationDurationSeconds <= 0 || !double.IsFinite(AnimationDurationSeconds))
        {
            return;
        }

        var animation = new DoubleAnimation
        {
            From = previousOpacities[index],
            To = shape.Opacity,
            Duration = new(TimeSpan.FromSeconds(Math.Min(AnimationDurationSeconds, MaximumAnimationSeconds))),
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(animation, shape);
        Storyboard.SetTargetProperty(animation, nameof(Opacity));
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        _animations.Add(storyboard);
        storyboard.Begin();
    }

    /// <summary>Positions the caption in the surrounding layout cells.</summary>
    private void PositionCaption()
    {
        Grid.SetRow(_ledPanel, 1);
        Grid.SetColumn(_ledPanel, 1);
        var row = TextPosition switch
        {
            TextPosition.Top => 0,
            TextPosition.Bottom => LastLayoutCell,
            _ => 1,
        };
        var column = TextPosition switch
        {
            TextPosition.Left => 0,
            TextPosition.Right => LastLayoutCell,
            _ => 1,
        };
        Grid.SetRow(_text, row);
        Grid.SetColumn(_text, column);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        _text.VerticalAlignment = VerticalAlignment.Center;
    }
}
