// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;

[assembly: XmlnsDefinition("https://github.com/ChrisPulman/XamlLEDControl.Avalonia", "CP.XamlLEDControl.Avalonia")]
[assembly: XmlnsPrefix("https://github.com/ChrisPulman/XamlLEDControl.Avalonia", "led")]

namespace CP.XamlLEDControl.Avalonia;

/// <summary>Displays a configurable LED indicator.</summary>
[DebuggerDisplay("Text = {Text}, ActiveLed = {ActiveLed}")]
public class XamlLED : ContentControl
{
    /// <summary>The led orientation property.</summary>
    public static readonly StyledProperty<Orientation> LedOrientationProperty =
        AvaloniaProperty.Register<XamlLED, Orientation>(
            nameof(LedOrientation),
            defaultValue: Orientation.Horizontal);

    /// <summary>The is true property.</summary>
    public static readonly StyledProperty<bool> IsTrueProperty =
        AvaloniaProperty.Register<XamlLED, bool>(
            nameof(IsTrue),
            defaultValue: false);

    /// <summary>The leds On property.</summary>
    public static readonly StyledProperty<IReadOnlyList<Color>> LedOnColorsProperty =
        AvaloniaProperty.Register<XamlLED, IReadOnlyList<Color>>(
            nameof(LedOnColors),
            defaultValue: [Colors.Green],
            validate: static value => value is not null,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The leds off property.</summary>
    public static readonly StyledProperty<IReadOnlyList<Color>> LedOffColorsProperty =
        AvaloniaProperty.Register<XamlLED, IReadOnlyList<Color>>(
            nameof(LedOffColors),
            defaultValue: [Colors.Red],
            validate: static value => value is not null,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The default on color property.</summary>
    public static readonly StyledProperty<Color> DefaultOnColorProperty =
        AvaloniaProperty.Register<XamlLED, Color>(
            nameof(DefaultOnColor),
            defaultValue: Colors.Green,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The default off color property.</summary>
    public static readonly StyledProperty<Color> DefaultOffColorProperty =
        AvaloniaProperty.Register<XamlLED, Color>(
            nameof(DefaultOffColor),
            defaultValue: Colors.Red,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The off opacity property.</summary>
    public static readonly StyledProperty<double> OffOpacityProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(OffOpacity),
            defaultValue: MiddleOffset,
            validate: static value => IsFiniteNonNegative(value) && value <= 1);

    /// <summary>The active led property.</summary>
    public static readonly StyledProperty<int> ActiveLedProperty =
        AvaloniaProperty.Register<XamlLED, int>(
            nameof(ActiveLed),
            defaultValue: -1,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The text position property.</summary>
    public static readonly StyledProperty<TextPosition> TextPositionProperty =
        AvaloniaProperty.Register<XamlLED, TextPosition>(
            nameof(TextPosition),
            defaultValue: TextPosition.Center);

    /// <summary>The text property.</summary>
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<XamlLED, string>(
            nameof(Text),
            defaultValue: string.Empty);

    /// <summary>The led size property.</summary>
    public static readonly StyledProperty<double> LEDSizeProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(LEDSize),
            defaultValue: 40D,
            validate: IsFiniteNonNegative);

    /// <summary>The is true property.</summary>
    public static readonly StyledProperty<bool> IsSquareProperty =
        AvaloniaProperty.Register<XamlLED, bool>(
            nameof(IsSquare),
            defaultValue: false);

    /// <summary>Gets or sets animation duration in seconds for fade on/off of cluster LEDs.</summary>
    public static readonly StyledProperty<double> AnimationDurationSecondsProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(AnimationDurationSeconds),
            defaultValue: 0.1D,
            validate: static value => IsFiniteNonNegative(value) && value < TimeSpan.MaxValue.TotalSeconds);

    /// <summary>Gets or sets spacing (margin) around each LED element.</summary>
    public static readonly StyledProperty<double> LedSpacingProperty =
        AvaloniaProperty.Register<XamlLED, double>(
            nameof(LedSpacing),
            defaultValue: 2D,
            validate: IsFiniteNonNegative);

    /// <summary>The LayoutCellCount rendering value.</summary>
    private const int LayoutCellCount = 3;

    /// <summary>The TextMargin rendering value.</summary>
    private const int TextMargin = 5;

    /// <summary>The GradientCenter rendering value.</summary>
    private const double GradientCenter = 0.5;

    /// <summary>The InnerOpacity rendering value.</summary>
    private const byte InnerOpacity = 150;

    /// <summary>The MiddleOpacity rendering value.</summary>
    private const byte MiddleOpacity = 200;

    /// <summary>The OuterOpacity rendering value.</summary>
    private const byte OuterOpacity = 255;

    /// <summary>The InnerOffset rendering value.</summary>
    private const double InnerOffset = 0.1;

    /// <summary>The MiddleOffset rendering value.</summary>
    private const double MiddleOffset = 0.4;

    /// <summary>The CornerRadiusDivisor rendering value.</summary>
    private const int CornerRadiusDivisor = 10;

    /// <summary>The StrokeWidthDivisor rendering value.</summary>
    private const int StrokeWidthDivisor = 20;

    /// <summary>The RoundSizeAdjustment rendering value.</summary>
    private const int RoundSizeAdjustment = 4;

    /// <summary>The StrokeInnerOffset rendering value.</summary>
    private const double StrokeInnerOffset = 0.8;

    /// <summary>The StrokeMiddleOffset rendering value.</summary>
    private const double StrokeMiddleOffset = 0.9;

    /// <summary>The StrokeOuterOffset rendering value.</summary>
    private const double StrokeOuterOffset = 0.95;

    /// <summary>The gray component of the outer indicator stroke.</summary>
    private const byte StrokeGrayComponent = 150;

    /// <summary>The OuterLayoutCell rendering value.</summary>
    private const int OuterLayoutCell = 2;

    /// <summary>The rendered LED shapes.</summary>
    private readonly List<Shape> _leds = [];

    /// <summary>The LED caption.</summary>
    private readonly TextBlock _ledText = new();

    /// <summary>The panel containing the LED shapes.</summary>
    private readonly StackPanel _ledStackPanel = new();

    /// <summary>The caption and indicator layout.</summary>
    private readonly Grid _layoutRoot = new();

    /// <summary>Initializes a new instance of the <see cref="XamlLED"/> class.</summary>
    public XamlLED()
    {
        for (var i = 0; i < LayoutCellCount; i++)
        {
            _layoutRoot.ColumnDefinitions.Add(new(GridLength.Auto));
            _layoutRoot.RowDefinitions.Add(new(GridLength.Auto));
        }

        Grid.SetRow(_ledStackPanel, 1);
        Grid.SetColumn(_ledStackPanel, 1);
        _layoutRoot.Children.Add(_ledStackPanel);
        _ledText.Margin = new(TextMargin);
        _layoutRoot.Children.Add(_ledText);
        SetCurrentValue(LedOnColorsProperty, [DefaultOnColor]);
        SetCurrentValue(LedOffColorsProperty, [DefaultOffColor]);
        UpdateText();
        LoadLeds();
    }

    /// <summary>Gets or sets the text.</summary>
    /// <value>The text.</value>
    [Description("Set the Text of the control")]
    [Category("Layout")]
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets orientation of the leds.</summary>
    [Description("Gets or sets orientation of the leds")]
    [Category("Layout")]
    public Orientation LedOrientation
    {
        get => GetValue(LedOrientationProperty);
        set => SetValue(LedOrientationProperty, value);
    }

    /// <summary>Gets or sets the text position.</summary>
    /// <value>The text position.</value>
    [Description("Set the Text Position of the control")]
    [Category("Layout")]
    public TextPosition TextPosition
    {
        get => GetValue(TextPositionProperty);
        set => SetValue(TextPositionProperty, value);
    }

    /// <summary>Gets or sets the on colors. Each entry creates one LED.</summary>
    [Description("Each on color defines one LED in the cluster.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOnColors
    {
        get => GetValue(LedOnColorsProperty);
        set => SetValue(LedOnColorsProperty, value);
    }

    /// <summary>Gets or sets colors of the leds in on mode. Amount of colors equal the amount of leds displayed.</summary>
    [Description("Gets or sets colors of the led in On mode.")]
    [Category("Layout")]
    public Color DefaultOnColor
    {
        get => GetValue(DefaultOnColorProperty);
        set => SetValue(DefaultOnColorProperty, value);
    }

    /// <summary>Gets or sets colors of the leds in off mode. Amount of colors equal the amount of leds displayed.</summary>
    [Description("Gets or sets colors of the led in On mode.")]
    [Category("Layout")]
    public Color DefaultOffColor
    {
        get => GetValue(DefaultOffColorProperty);
        set => SetValue(DefaultOffColorProperty, value);
    }

    /// <summary>Gets or sets the off colors paired with the on colors in boolean mode.</summary>
    [Description("Supply one off color per LED for boolean mode.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOffColors
    {
        get => GetValue(LedOffColorsProperty);
        set => SetValue(LedOffColorsProperty, value);
    }

    /// <summary>Gets or sets the size of the led.</summary>
    /// <value>The size of the led.</value>
    [Description("Set the LED size of the control, default is 40")]
    [Category("Layout")]
    public double LEDSize
    {
        get => GetValue(LEDSizeProperty);
        set => SetValue(LEDSizeProperty, value);
    }

    /// <summary>Gets or sets the spacing (margin) around each LED.</summary>
    [Description("Gets or sets the spacing (margin) around each LED.")]
    [Category("Layout")]
    public double LedSpacing
    {
        get => GetValue(LedSpacingProperty);
        set => SetValue(LedSpacingProperty, value);
    }

    /// <summary>Gets or sets animation duration for cluster LED fade animations in seconds.</summary>
    [Description("Gets or sets animation duration for cluster LED fade animations in seconds.")]
    [Category("Appearance")]
    public double AnimationDurationSeconds
    {
        get => GetValue(AnimationDurationSecondsProperty);
        set => SetValue(AnimationDurationSecondsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether this instance is true.</summary>
    /// <value><c>true</c> if this instance is true; otherwise, <c>false</c>.</value>
    [Description("Gets or sets a value indicating whether this instance is true, only valid when a single LED is used")]
    [Category("Control")]
    public bool IsTrue
    {
        get => GetValue(IsTrueProperty);
        set => SetValue(IsTrueProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether this instance is true.</summary>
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
    /// Value OuterLayoutCell = second led active etc.
    /// </summary>
    [Description("Gets or sets a value indicating which instance is On, only used in multiple Led mode")]
    [Category("Control")]
    public int ActiveLed
    {
        get => GetValue(ActiveLedProperty);
        set => SetValue(ActiveLedProperty, value);
    }

    /// <summary>Gets or sets opacity of LED in off mode for cluster mode.</summary>
    [Description("Gets or sets opacity of LEDs in off mode, only used in multiple LED mode.")]
    [Category("Appearance")]
    public double OffOpacity
    {
        get => GetValue(OffOpacityProperty);
        set => SetValue(OffOpacityProperty, value);
    }

    /// <inheritdoc/>
    protected override bool RegisterContentPresenter(ContentPresenter? presenter)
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
        ArgumentNullException.ThrowIfNull(change);

        base.OnPropertyChanged(change);
        UpdateColorProperties(change.Property);
        UpdateLayoutProperties(change.Property);
        UpdateStateProperties(change.Property);
    }

    /// <summary>Checks whether a property affects the caption.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the caption needs updating.</returns>
    private static bool IsCaptionProperty(AvaloniaProperty property) =>
        property == TextProperty || property == TextPositionProperty
        || property == ForegroundProperty || property == FontFamilyProperty
        || property == FontSizeProperty || property == FontWeightProperty
        || property == LedOrientationProperty;

    /// <summary>Checks a nonnegative finite property value.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is finite and nonnegative.</returns>
    private static bool IsFiniteNonNegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

    /// <summary>Creates the indicator fill gradient.</summary>
    /// <param name="color">The indicator color.</param>
    /// <returns>The indicator gradient.</returns>
    private static RadialGradientBrush GetLedColor(Color color) => new()
    {
        GradientOrigin = new(GradientCenter, GradientCenter, RelativeUnit.Relative),
        Center = new(GradientCenter, GradientCenter, RelativeUnit.Relative),
        RadiusX = new(GradientCenter, RelativeUnit.Relative),
        RadiusY = new(GradientCenter, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.FromArgb(InnerOpacity, color.R, color.G, color.B), InnerOffset),
            new GradientStop(Color.FromArgb(MiddleOpacity, color.R, color.G, color.B), MiddleOffset),
            new GradientStop(Color.FromArgb(OuterOpacity, color.R, color.G, color.B), 1),
        ],
    };

    /// <summary>Applies changes to the configured indicator colors.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateColorProperties(AvaloniaProperty property)
    {
        if (property == DefaultOnColorProperty)
        {
            SetCurrentValue(LedOnColorsProperty, [DefaultOnColor]);
        }
        else if (property == DefaultOffColorProperty)
        {
            SetCurrentValue(LedOffColorsProperty, [DefaultOffColor]);
        }
    }

    /// <summary>Applies changes to the indicator layout.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateLayoutProperties(AvaloniaProperty property)
    {
        if (property == LedOnColorsProperty || property == LedOffColorsProperty
            || property == LEDSizeProperty || property == IsSquareProperty)
        {
            LoadLeds();
        }
        else if (property == LedSpacingProperty)
        {
            foreach (var shape in _leds)
            {
                shape.Margin = new(LedSpacing);
            }
        }
        else if (IsCaptionProperty(property))
        {
            UpdateText();
        }
    }

    /// <summary>Applies changes to the active indicator state.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateStateProperties(AvaloniaProperty property)
    {
        if (property == IsTrueProperty)
        {
            SetCurrentValue(ActiveLedProperty, -1);
            UpdateState();
        }
        else if (property == ActiveLedProperty || property == OffOpacityProperty
                 || property == AnimationDurationSecondsProperty)
        {
            UpdateState();
        }
    }

    /// <summary>Updates the caption and its layout.</summary>
    private void UpdateText()
    {
        _ledText.Text = Text;
        _ledText.Foreground = Foreground;
        _ledText.FontFamily = FontFamily;
        _ledText.FontSize = FontSize;
        _ledText.FontWeight = FontWeight;
        _ledStackPanel.Orientation = LedOrientation;
        Grid.SetRow(_ledText, TextPosition switch { TextPosition.Top => 0, TextPosition.Bottom => OuterLayoutCell, _ => 1 });
        Grid.SetColumn(_ledText, TextPosition switch { TextPosition.Left => 0, TextPosition.Right => OuterLayoutCell, _ => 1 });
        UpdateTextAlignment();
    }

    /// <summary>Applies caption alignment for the selected position.</summary>
    private void UpdateTextAlignment()
    {
        _ledText.HorizontalAlignment = TextPosition switch { TextPosition.Left => HorizontalAlignment.Left, TextPosition.Right => HorizontalAlignment.Right, _ => HorizontalAlignment.Center };
        _ledText.VerticalAlignment = TextPosition switch { TextPosition.Top => VerticalAlignment.Top, TextPosition.Bottom => VerticalAlignment.Bottom, _ => VerticalAlignment.Center };
        _ledText.TextAlignment = TextPosition switch { TextPosition.Left => TextAlignment.Left, TextPosition.Right => TextAlignment.Right, _ => TextAlignment.Center };
    }

    /// <summary>Recreates the configured LED shapes.</summary>
    private void LoadLeds()
    {
        _ledStackPanel.Children.Clear();
        _leds.Clear();
        foreach (var color in LedOnColors)
        {
            Shape shape = IsSquare ? new Rectangle { RadiusX = LEDSize / CornerRadiusDivisor, RadiusY = LEDSize / CornerRadiusDivisor } : new Ellipse();

            shape.Name = $"leds{_leds.Count}";
            shape.Width = !IsSquare && LEDSize > RoundSizeAdjustment ? LEDSize - RoundSizeAdjustment : LEDSize;
            shape.Height = shape.Width;
            shape.Margin = new(LedSpacing);
            shape.StrokeThickness = LEDSize / StrokeWidthDivisor;
            shape.Stroke = new RadialGradientBrush
            {
                GradientStops =
                [
                    new GradientStop(Colors.LightGray, StrokeInnerOffset),
                    new GradientStop(Colors.DarkGray, StrokeMiddleOffset),
                    new GradientStop(Color.FromRgb(StrokeGrayComponent, StrokeGrayComponent, StrokeGrayComponent), StrokeOuterOffset),
                ],
            };
            shape.Fill = GetLedColor(color);
            _ledStackPanel.Children.Add(shape);
            _leds.Add(shape);
        }

        UpdateState();
    }

    /// <summary>Applies the current indicator state.</summary>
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
                shape.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromSeconds(AnimationDurationSeconds) }];
            }

            shape.Opacity = booleanMode || ActiveLed == i + 1 ? 1 : OffOpacity;
        }
    }
}
