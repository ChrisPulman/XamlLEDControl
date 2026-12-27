// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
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
public sealed class XamlLED : ContentControl
{
    /// <summary>Identifies the <see cref="LedOrientation"/> dependency property.</summary>
    public static readonly DependencyProperty LedOrientationProperty = DependencyProperty.Register(nameof(LedOrientation), typeof(Orientation), typeof(XamlLED), new PropertyMetadata(Orientation.Horizontal, OnPropertyChanged));

    /// <summary>Identifies the <see cref="IsTrue"/> dependency property.</summary>
    public static readonly DependencyProperty IsTrueProperty = DependencyProperty.Register(nameof(IsTrue), typeof(bool), typeof(XamlLED), new PropertyMetadata(false, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedOnColors"/> dependency property.</summary>
    public static readonly DependencyProperty LedOnColorsProperty = DependencyProperty.Register(nameof(LedOnColors), typeof(List<Color>), typeof(XamlLED), new PropertyMetadata(null, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedOffColors"/> dependency property.</summary>
    public static readonly DependencyProperty LedOffColorsProperty = DependencyProperty.Register(nameof(LedOffColors), typeof(List<Color>), typeof(XamlLED), new PropertyMetadata(null, OnPropertyChanged));

    /// <summary>Identifies the <see cref="DefaultOnColor"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultOnColorProperty = DependencyProperty.Register(nameof(DefaultOnColor), typeof(Color), typeof(XamlLED), new PropertyMetadata(Colors.Green, OnPropertyChanged));

    /// <summary>Identifies the <see cref="DefaultOffColor"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultOffColorProperty = DependencyProperty.Register(nameof(DefaultOffColor), typeof(Color), typeof(XamlLED), new PropertyMetadata(Colors.Red, OnPropertyChanged));

    /// <summary>Identifies the <see cref="OffOpacity"/> dependency property.</summary>
    public static readonly DependencyProperty OffOpacityProperty = DependencyProperty.Register(nameof(OffOpacity), typeof(double), typeof(XamlLED), new PropertyMetadata(0.4d, OnPropertyChanged));

    /// <summary>Identifies the <see cref="ActiveLed"/> dependency property.</summary>
    public static readonly DependencyProperty ActiveLedProperty = DependencyProperty.Register(nameof(ActiveLed), typeof(int), typeof(XamlLED), new PropertyMetadata(-1, OnPropertyChanged));

    /// <summary>Identifies the <see cref="TextPosition"/> dependency property.</summary>
    public static readonly DependencyProperty TextPositionProperty = DependencyProperty.Register(nameof(TextPosition), typeof(TextPosition), typeof(XamlLED), new PropertyMetadata(TextPosition.Center, OnPropertyChanged));

    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(XamlLED), new PropertyMetadata(string.Empty, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LEDSize"/> dependency property.</summary>
    public static readonly DependencyProperty LEDSizeProperty = DependencyProperty.Register(nameof(LEDSize), typeof(double), typeof(XamlLED), new PropertyMetadata(40d, OnPropertyChanged));

    /// <summary>Identifies the <see cref="IsSquare"/> dependency property.</summary>
    public static readonly DependencyProperty IsSquareProperty = DependencyProperty.Register(nameof(IsSquare), typeof(bool), typeof(XamlLED), new PropertyMetadata(false, OnPropertyChanged));

    /// <summary>Identifies the <see cref="AnimationDurationSeconds"/> dependency property.</summary>
    public static readonly DependencyProperty AnimationDurationSecondsProperty = DependencyProperty.Register(nameof(AnimationDurationSeconds), typeof(double), typeof(XamlLED), new PropertyMetadata(0.1d, OnPropertyChanged));

    /// <summary>Identifies the <see cref="LedSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty LedSpacingProperty = DependencyProperty.Register(nameof(LedSpacing), typeof(double), typeof(XamlLED), new PropertyMetadata(2d, OnPropertyChanged));

    private readonly List<Storyboard> _animations = [];
    private readonly Grid _layout = new();
    private readonly StackPanel _ledPanel = new();
    private readonly TextBlock _text = new();

    /// <summary>Initializes a new instance of the <see cref="XamlLED"/> class.</summary>
    public XamlLED()
    {
        for (var i = 0; i < 3; i++)
        {
            _layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        _layout.Children.Add(_ledPanel);
        _layout.Children.Add(_text);
        Content = _layout;
        _text.SetBinding(TextBlock.ForegroundProperty, new Binding { Source = this, Path = new PropertyPath(nameof(Foreground)) });
        _text.SetBinding(TextBlock.FontSizeProperty, new Binding { Source = this, Path = new PropertyPath(nameof(FontSize)) });
        _text.SetBinding(TextBlock.FontFamilyProperty, new Binding { Source = this, Path = new PropertyPath(nameof(FontFamily)) });
        _text.SetBinding(TextBlock.FontWeightProperty, new Binding { Source = this, Path = new PropertyPath(nameof(FontWeight)) });
        _text.SetBinding(TextBlock.FontStyleProperty, new Binding { Source = this, Path = new PropertyPath(nameof(FontStyle)) });
        LedOnColors = [Colors.Green];
        LedOffColors = [Colors.Red];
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

    /// <summary>Gets or sets LedOnColors.</summary>
    public List<Color> LedOnColors
    {
        get => (List<Color>)GetValue(LedOnColorsProperty);
        set => SetValue(LedOnColorsProperty, value);
    }

    /// <summary>Gets or sets LedOffColors.</summary>
    public List<Color> LedOffColors
    {
        get => (List<Color>)GetValue(LedOffColorsProperty);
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

    private static void OnPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (XamlLED)sender;
        if (args.Property == DefaultOnColorProperty)
        {
            control.LedOnColors = [(Color)args.NewValue];
        }
        else if (args.Property == DefaultOffColorProperty)
        {
            control.LedOffColors = [(Color)args.NewValue];
        }
        else if (args.Property == IsTrueProperty && control.ActiveLed != -1)
        {
            control.ActiveLed = -1;
        }

        control.Refresh(args.Property == ActiveLedProperty || args.Property == OffOpacityProperty);
    }

    private static double FiniteNonnegative(double value, double fallback) => double.IsFinite(value) && value >= 0 ? value : fallback;

    private void StopAnimations()
    {
        foreach (var animation in _animations)
        {
            animation.Stop();
        }
    }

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
        var onColors = LedOnColors;
        var offColors = LedOffColors;
        var size = FiniteNonnegative(LEDSize, 40);
        var spacing = FiniteNonnegative(LedSpacing, 2);
        var opacity = double.IsFinite(OffOpacity) ? Math.Clamp(OffOpacity, 0, 1) : 0.4;
        for (var i = 0; i < (onColors?.Count ?? 0); i++)
        {
            var paired = ActiveLed == -1 && offColors?.Count == onColors!.Count;
            var selected = ActiveLed == -1 ? paired && IsTrue : ActiveLed == i + 1;
            var color = !selected && paired ? offColors![i] : onColors![i];
            Shape shape = IsSquare ? new Rectangle { RadiusX = size / 10, RadiusY = size / 10 } : new Ellipse();
            shape.Name = $"LED{i + 1}";
            shape.Width = size;
            shape.Height = size;
            shape.Margin = new Thickness(spacing);
            shape.Fill = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop { Color = Color.FromArgb(150, color.R, color.G, color.B), Offset = 0.1 },
                    new GradientStop { Color = Color.FromArgb(200, color.R, color.G, color.B), Offset = 0.4 },
                    new GradientStop { Color = color, Offset = 1 },
                },
            };
            shape.Stroke = new SolidColorBrush(Colors.DarkGray);
            shape.StrokeThickness = size / 20;
            shape.Opacity = paired || selected ? 1 : opacity;
            _ledPanel.Children.Add(shape);
            if (animate && IsLoaded && ActiveLed != -1 && i < previousOpacities.Count && Math.Abs(previousOpacities[i] - shape.Opacity) > 0.00001 && AnimationDurationSeconds > 0 && double.IsFinite(AnimationDurationSeconds))
            {
                var animation = new DoubleAnimation
                {
                    From = previousOpacities[i],
                    To = shape.Opacity,
                    Duration = new Duration(TimeSpan.FromSeconds(Math.Min(AnimationDurationSeconds, 3600))),
                    EnableDependentAnimation = true,
                };
                Storyboard.SetTarget(animation, shape);
                Storyboard.SetTargetProperty(animation, nameof(Opacity));
                var storyboard = new Storyboard();
                storyboard.Children.Add(animation);
                _animations.Add(storyboard);
                storyboard.Begin();
            }
        }

        Grid.SetRow(_ledPanel, 1);
        Grid.SetColumn(_ledPanel, 1);
        Grid.SetRow(_text, TextPosition == TextPosition.Top ? 0 : TextPosition == TextPosition.Bottom ? 2 : 1);
        Grid.SetColumn(_text, TextPosition == TextPosition.Left ? 0 : TextPosition == TextPosition.Right ? 2 : 1);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        _text.VerticalAlignment = VerticalAlignment.Center;
    }
}
