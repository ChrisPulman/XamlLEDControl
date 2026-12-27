// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Data;

using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;

[assembly: XmlnsDefinition("https://github.com/ChrisPulman/XamlLEDControl.Avalonia", "CP.XamlLEDControl.Avalonia")]
[assembly: XmlnsPrefix("https://github.com/ChrisPulman/XamlLEDControl.Avalonia", "led")]

namespace CP.XamlLEDControl.Avalonia;

/// <summary>
/// XamlLED.
/// </summary>
public class XamlLED : ContentControl
{
    /// <summary>
    /// The led orientation property.
    /// </summary>
    public static readonly StyledProperty<Orientation> LedOrientationProperty =
        AvaloniaProperty.Register<XamlLED, Orientation>(
            nameof(LedOrientation),
            defaultValue: Orientation.Horizontal);

    /// <summary>
    /// The is true property.
    /// </summary>
    public static readonly StyledProperty<bool> IsTrueProperty =
        AvaloniaProperty.Register<XamlLED, bool>(
            nameof(IsTrue),
            defaultValue: false);

    /// <summary>
    /// The leds On property.
    /// </summary>
    public static readonly StyledProperty<List<Color>> LedOnColorsProperty =
        AvaloniaProperty.Register<XamlLED, List<Color>>(
            nameof(LedOnColors),
            defaultValue: new List<Color>([Colors.Green]),
            validate: value => value != null,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The leds off property.
    /// </summary>
    public static readonly StyledProperty<List<Color>> LedOffColorsProperty =
        AvaloniaProperty.Register<XamlLED, List<Color>>(
            nameof(LedOffColors),
            defaultValue: new List<Color>([Colors.Red]),
            validate: value => value != null,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The default on color property.
    /// </summary>
    public static readonly StyledProperty<Color> DefaultOnColorProperty =
        AvaloniaProperty.Register<XamlLED, Color>(
            nameof(DefaultOnColor),
            defaultValue: Colors.Green,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The default off color property.
    /// </summary>
    public static readonly StyledProperty<Color> DefaultOffColorProperty =
        AvaloniaProperty.Register<XamlLED, Color>(
            nameof(DefaultOffColor),
            defaultValue: Colors.Red,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The off opacity property.
    /// </summary>
    public static readonly StyledProperty<double> OffOpacityProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(OffOpacity),
            defaultValue: 0.4,
            validate: value => IsFiniteNonNegative(value) && value <= 1);

    /// <summary>
    /// The active led property.
    /// </summary>
    public static readonly StyledProperty<int> ActiveLedProperty =
        AvaloniaProperty.Register<XamlLED, int>(
            nameof(ActiveLed),
            defaultValue: -1,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The text position property.
    /// </summary>
    public static readonly StyledProperty<TextPosition> TextPositionProperty =
        AvaloniaProperty.Register<XamlLED, TextPosition>(
            nameof(TextPosition),
            defaultValue: TextPosition.Center);

    /// <summary>
    /// The text property.
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<XamlLED, string>(
            nameof(Text),
            defaultValue: string.Empty);

    /// <summary>
    /// The led size property.
    /// </summary>
    public static readonly StyledProperty<double> LEDSizeProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(LEDSize),
            defaultValue: 40D,
            validate: IsFiniteNonNegative);

    /// <summary>
    /// The is true property.
    /// </summary>
    public static readonly StyledProperty<bool> IsSquareProperty =
        AvaloniaProperty.Register<XamlLED, bool>(
            nameof(IsSquare),
            defaultValue: false);

    /// <summary>
    /// Gets or sets animation duration in seconds for fade on/off of cluster LEDs.
    /// </summary>
    public static readonly StyledProperty<double> AnimationDurationSecondsProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(AnimationDurationSeconds),
            defaultValue: 0.1d,
            validate: value => IsFiniteNonNegative(value) && value < TimeSpan.MaxValue.TotalSeconds);

    /// <summary>
    /// Gets or sets spacing (margin) around each LED element.
    /// </summary>
    public static readonly StyledProperty<double> LedSpacingProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(LedSpacing),
            defaultValue: 2d,
            validate: IsFiniteNonNegative);

    private readonly List<Shape> _leds = [];
    private readonly TextBlock _ledText = new();
    private readonly StackPanel _ledStackPanel = new();
    private readonly Grid _layoutRoot = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlLED"/> class.
    /// </summary>
    public XamlLED()
    {
        for (var i = 0; i < 3; i++)
        {
            _layoutRoot.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _layoutRoot.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        Grid.SetRow(_ledStackPanel, 1);
        Grid.SetColumn(_ledStackPanel, 1);
        _layoutRoot.Children.Add(_ledStackPanel);
        _ledText.Margin = new Thickness(5);
        _layoutRoot.Children.Add(_ledText);
        SetCurrentValue(LedOnColorsProperty, new List<Color> { DefaultOnColor });
        SetCurrentValue(LedOffColorsProperty, new List<Color> { DefaultOffColor });
        UpdateText();
        LoadLeds();
    }

    /// <summary>
    /// Gets or sets the text.
    /// </summary>
    /// <value>The text.</value>
    [Description("Set the Text of the control")]
    [Category("Layout")]
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets orientation of the leds.
    /// </summary>
    [Description("Gets or sets orientation of the leds")]
    [Category("Layout")]
    public Orientation LedOrientation
    {
        get => GetValue(LedOrientationProperty);
        set => SetValue(LedOrientationProperty, value);
    }

    /// <summary>
    /// Gets or sets the text position.
    /// </summary>
    /// <value>The text position.</value>
    [Description("Set the Text Position of the control")]
    [Category("Layout")]
    public TextPosition TextPosition
    {
        get => GetValue(TextPositionProperty);
        set => SetValue(TextPositionProperty, value);
    }

    /// <summary>
    /// Gets or sets colors of the leds in on mode. Amount of colors equal the amount of leds displayed.
    /// </summary>
    [Description("Gets or sets colors of the leds in On mode. Amount of colors equal the amount of leds displayed.")]
    [Category("Layout")]
    public List<Color> LedOnColors
    {
        get => GetValue(LedOnColorsProperty);
        set => SetValue(LedOnColorsProperty, value);
    }

    /// <summary>
    /// Gets or sets colors of the leds in on mode. Amount of colors equal the amount of leds displayed.
    /// </summary>
    [Description("Gets or sets colors of the led in On mode.")]
    [Category("Layout")]
    public Color DefaultOnColor
    {
        get => GetValue(DefaultOnColorProperty);
        set => SetValue(DefaultOnColorProperty, value);
    }

    /// <summary>
    /// Gets or sets colors of the leds in off mode. Amount of colors equal the amount of leds displayed.
    /// </summary>
    [Description("Gets or sets colors of the led in On mode.")]
    [Category("Layout")]
    public Color DefaultOffColor
    {
        get => GetValue(DefaultOffColorProperty);
        set => SetValue(DefaultOffColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the leds off.
    /// </summary>
    /// <value>
    /// The leds off.
    /// </value>
    [Description("Gets or sets colors of the leds in Off mode. Amount of On colors is equal the amount of leds displayed.")]
    [Category("Layout")]
    public List<Color> LedOffColors
    {
        get => GetValue(LedOffColorsProperty);
        set => SetValue(LedOffColorsProperty, value);
    }

    /// <summary>
    /// Gets or sets the size of the led.
    /// </summary>
    /// <value>The size of the led.</value>
    [Description("Set the LED size of the control, default is 40")]
    [Category("Layout")]
    public double LEDSize
    {
        get => GetValue(LEDSizeProperty);
        set => SetValue(LEDSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets the spacing (margin) around each LED.
    /// </summary>
    [Description("Gets or sets the spacing (margin) around each LED.")]
    [Category("Layout")]
    public double LedSpacing
    {
        get => GetValue(LedSpacingProperty);
        set => SetValue(LedSpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets animation duration for cluster LED fade animations in seconds.
    /// </summary>
    [Description("Gets or sets animation duration for cluster LED fade animations in seconds.")]
    [Category("Appearance")]
    public double AnimationDurationSeconds
    {
        get => GetValue(AnimationDurationSecondsProperty);
        set => SetValue(AnimationDurationSecondsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this instance is true.
    /// </summary>
    /// <value><c>true</c> if this instance is true; otherwise, <c>false</c>.</value>
    [Description("Gets or sets a value indicating whether this instance is true, only valid when a single LED is used")]
    [Category("Control")]
    public bool IsTrue
    {
        get => GetValue(IsTrueProperty);
        set => SetValue(IsTrueProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this instance is true.
    /// </summary>
    /// <value><c>true</c> if this instance is true; otherwise, <c>false</c>.</value>
    [Description("Gets or sets a value indicating whether the LED is square or round.Default is false.")]
    [Category("Appearance")]
    public bool IsSquare
    {
        get => GetValue(IsSquareProperty);
        set => SetValue(IsSquareProperty, value);
    }

    /// <summary>
    /// Gets or sets ative index of the leds
    /// Value 0 = nothing active
    /// Value 1 = first led active
    /// Value 2 = second led active etc.
    /// </summary>
    [Description("Gets or sets a value indicating which instance is On, only used in multiple Led mode")]
    [Category("Control")]
    public int ActiveLed
    {
        get => GetValue(ActiveLedProperty);
        set => SetValue(ActiveLedProperty, value);
    }

    /// <summary>
    /// Gets or sets opacity of LED in off mode for cluster mode.
    /// </summary>
    [Description("Gets or sets opacity of LEDs in off mode, only used in multiple LED mode.")]
    [Category("Appearance")]
    public double OffOpacity
    {
        get => GetValue(OffOpacityProperty);
        set => SetValue(OffOpacityProperty, value);
    }

    /// <inheritdoc/>
    protected override bool RegisterContentPresenter(ContentPresenter presenter)
    {
        if (presenter is null)
        {
            return false;
        }

        if (presenter.Name == "PART_ContentPresenter" && presenter.Content is null)
        {
            presenter.Content = _layoutRoot;
        }

        return base.RegisterContentPresenter(presenter);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change is null)
        {
            throw new ArgumentNullException(nameof(change));
        }

        base.OnPropertyChanged(change);
        if (change.Property == DefaultOnColorProperty)
        {
            SetCurrentValue(LedOnColorsProperty, new List<Color> { DefaultOnColor });
        }
        else if (change.Property == DefaultOffColorProperty)
        {
            SetCurrentValue(LedOffColorsProperty, new List<Color> { DefaultOffColor });
        }
        else if (change.Property == LedOnColorsProperty || change.Property == LedOffColorsProperty ||
                 change.Property == LEDSizeProperty || change.Property == IsSquareProperty)
        {
            LoadLeds();
        }
        else if (change.Property == IsTrueProperty)
        {
            SetCurrentValue(ActiveLedProperty, -1);
            UpdateState();
        }
        else if (change.Property == ActiveLedProperty || change.Property == OffOpacityProperty ||
                 change.Property == AnimationDurationSecondsProperty)
        {
            UpdateState();
        }
        else if (change.Property == LedSpacingProperty)
        {
            foreach (var shape in _leds)
            {
                shape.Margin = new Thickness(LedSpacing);
            }
        }
        else if (change.Property == TextProperty || change.Property == TextPositionProperty ||
                 change.Property == ForegroundProperty || change.Property == FontFamilyProperty ||
                 change.Property == FontSizeProperty || change.Property == FontWeightProperty ||
                 change.Property == LedOrientationProperty)
        {
            UpdateText();
        }
    }

    private static bool IsFiniteNonNegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

    private static RadialGradientBrush GetLedColor(Color color) => new()
    {
        GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
        Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
        RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
        RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.FromArgb(150, color.R, color.G, color.B), 0.1),
            new GradientStop(Color.FromArgb(200, color.R, color.G, color.B), 0.4),
            new GradientStop(Color.FromArgb(255, color.R, color.G, color.B), 1),
        ],
    };

    private void UpdateText()
    {
        _ledText.Text = Text;
        _ledText.Foreground = Foreground;
        _ledText.FontFamily = FontFamily;
        _ledText.FontSize = FontSize;
        _ledText.FontWeight = FontWeight;
        _ledStackPanel.Orientation = LedOrientation;
        Grid.SetRow(_ledText, TextPosition == TextPosition.Top ? 0 : TextPosition == TextPosition.Bottom ? 2 : 1);
        Grid.SetColumn(_ledText, TextPosition == TextPosition.Left ? 0 : TextPosition == TextPosition.Right ? 2 : 1);
        _ledText.HorizontalAlignment = TextPosition == TextPosition.Left ? HorizontalAlignment.Left : TextPosition == TextPosition.Right ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        _ledText.VerticalAlignment = TextPosition == TextPosition.Top ? VerticalAlignment.Top : TextPosition == TextPosition.Bottom ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        _ledText.TextAlignment = TextPosition == TextPosition.Left ? TextAlignment.Left : TextPosition == TextPosition.Right ? TextAlignment.Right : TextAlignment.Center;
    }

    private void LoadLeds()
    {
        _ledStackPanel.Children.Clear();
        _leds.Clear();
        foreach (var color in LedOnColors)
        {
            Shape shape;
            if (IsSquare)
            {
                shape = new Rectangle { RadiusX = LEDSize / 10, RadiusY = LEDSize / 10 };
            }
            else
            {
                shape = new Ellipse();
            }

            shape.Name = $"leds{_leds.Count}";
            shape.Width = shape.Height = !IsSquare && LEDSize > 4 ? LEDSize - 4 : LEDSize;
            shape.Margin = new Thickness(LedSpacing);
            shape.StrokeThickness = LEDSize / 20;
            shape.Stroke = new RadialGradientBrush
            {
                GradientStops =
                [
                    new GradientStop(Colors.LightGray, 0.8),
                    new GradientStop(Colors.DarkGray, 0.9),
                    new GradientStop(Color.FromRgb(150, 150, 150), 0.95),
                ],
            };
            shape.Fill = GetLedColor(color);
            _ledStackPanel.Children.Add(shape);
            _leds.Add(shape);
        }

        UpdateState();
    }

    private void UpdateState()
    {
        var booleanMode = ActiveLed == -1 && LedOnColors.Count == LedOffColors.Count;
        for (var i = 0; i < _leds.Count; i++)
        {
            var shape = _leds[i];
            shape.Transitions = null;
            shape.Fill = GetLedColor(booleanMode && !IsTrue ? LedOffColors[i] : LedOnColors[i]);
            if (!booleanMode && AnimationDurationSeconds > 0)
            {
                shape.Transitions = new Transitions
                {
                    new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromSeconds(AnimationDurationSeconds) },
                };
            }

            shape.Opacity = booleanMode || ActiveLed == i + 1 ? 1 : OffOpacity;
        }
    }
}
