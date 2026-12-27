// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]
[assembly: XmlnsDefinition("https://github.com/ChrisPulman/XamlLEDControl.WPF", "CP.XamlLEDControl.WPF")]
[assembly: XmlnsPrefix("https://github.com/ChrisPulman/XamlLEDControl.WPF", "led")]

namespace CP.XamlLEDControl.WPF;

/// <summary>Displays configurable LED indicators and a text label.</summary>
/// <seealso cref="ContentControl" />
[DebuggerDisplay("{Text}, IsTrue = {IsTrue}, ActiveLed = {ActiveLed}")]
public class XamlLED : ContentControl
{
    /// <summary>The led orientation property.</summary>
    public static readonly DependencyProperty LedOrientationProperty =
        DependencyProperty.Register(
            nameof(LedOrientation),
            typeof(Orientation),
            typeof(XamlLED),
            new(Orientation.Horizontal, LedOrientationChanged));

    /// <summary>The is true property.</summary>
    public static readonly DependencyProperty IsTrueProperty =
        DependencyProperty.Register(
            nameof(IsTrue),
            typeof(bool),
            typeof(XamlLED),
            new(false, IsTruePropertyChanged));

    /// <summary>The leds On property.</summary>
    public static readonly DependencyProperty LedOnColorsProperty =
        DependencyProperty.Register(
            nameof(LedOnColors),
            typeof(IReadOnlyList<Color>),
            typeof(XamlLED),
            new FrameworkPropertyMetadata { BindsTwoWayByDefault = true, DefaultValue = new List<Color>([Colors.Green]), PropertyChangedCallback = LedOnColorsChanged, },
            static value => value is IReadOnlyList<Color>);

    /// <summary>The leds off property.</summary>
    public static readonly DependencyProperty LedOffColorsProperty =
        DependencyProperty.Register(
            nameof(LedOffColors),
            typeof(IReadOnlyList<Color>),
            typeof(XamlLED),
            new FrameworkPropertyMetadata { BindsTwoWayByDefault = true, DefaultValue = new List<Color>([Colors.Red]), PropertyChangedCallback = LedOffColorsChanged, },
            static value => value is IReadOnlyList<Color>);

    /// <summary>The off opacity property.</summary>
    public static readonly DependencyProperty OffOpacityProperty =
        DependencyProperty.Register(
            nameof(OffOpacity),
            typeof(double),
            typeof(XamlLED),
            new(0.4, StateChanged),
            static value => value is double number && number >= 0 && number <= 1);

    /// <summary>The active led property.</summary>
    public static readonly DependencyProperty ActiveLedProperty =
        DependencyProperty.Register(
            nameof(ActiveLed),
            typeof(int),
            typeof(XamlLED),
            new FrameworkPropertyMetadata { BindsTwoWayByDefault = true, DefaultValue = -1, PropertyChangedCallback = StateChanged, });

    /// <summary>The text position property.</summary>
    public static readonly DependencyProperty TextPositionProperty =
        DependencyProperty.Register(
            nameof(TextPosition),
            typeof(TextPosition),
            typeof(XamlLED),
            new(TextPosition.Center, TextPositionChanged));

    /// <summary>The text property.</summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(XamlLED),
            new(string.Empty, TextChange));

    /// <summary>The led size property.</summary>
    public static readonly DependencyProperty LEDSizeProperty =
        DependencyProperty.Register(
            nameof(LEDSize),
            typeof(double),
            typeof(XamlLED),
            new(40D, LedSizeChange),
            IsNonNegativeFinite);

    /// <summary>The default on color property.</summary>
    public static readonly DependencyProperty DefaultOnColorProperty =
        DependencyProperty.Register(
            nameof(DefaultOnColor),
            typeof(Color),
            typeof(XamlLED),
            new FrameworkPropertyMetadata { DefaultValue = Colors.Green, PropertyChangedCallback = LedOnColorsChanged, });

    /// <summary>The default off color property.</summary>
    public static readonly DependencyProperty DefaultOffColorProperty =
        DependencyProperty.Register(
            nameof(DefaultOffColor),
            typeof(Color),
            typeof(XamlLED),
            new FrameworkPropertyMetadata { DefaultValue = Colors.Red, PropertyChangedCallback = LedOffColorsChanged, });

    /// <summary>The is square property.</summary>
    public static readonly DependencyProperty IsSquareProperty =
        DependencyProperty.Register(
            nameof(IsSquare),
            typeof(bool),
            typeof(XamlLED),
            new(false, IsSquareChanged));

    /// <summary>Animation duration in seconds for fade on/off of cluster LEDs. Default is 0.1 seconds.</summary>
    public static readonly DependencyProperty AnimationDurationSecondsProperty =
        DependencyProperty.Register(
            nameof(AnimationDurationSeconds),
            typeof(double),
            typeof(XamlLED),
            new(0.1, StateChanged),
            static value => value is double seconds && seconds >= 0 && seconds < TimeSpan.MaxValue.TotalSeconds);

    /// <summary>Spacing (margin) around each LED element.</summary>
    public static readonly DependencyProperty LedSpacingProperty =
        DependencyProperty.Register(
            nameof(LedSpacing),
            typeof(double),
            typeof(XamlLED),
            new(2D, LedSpacingChanged),
            IsNonNegativeFinite);

    /// <summary>Defines the FullAlpha rendering value.</summary>
    private const byte FullAlpha = 255;

    /// <summary>Defines the MiddleGradientOffset rendering value.</summary>
    private const double MiddleGradientOffset = 0.4D;

    /// <summary>Defines the LowColorChannel rendering value.</summary>
    private const byte LowColorChannel = 150;

    /// <summary>Defines the BorderOuterOffset rendering value.</summary>
    private const double BorderOuterOffset = 0.95D;

    /// <summary>Defines the MiddleAlpha rendering value.</summary>
    private const byte MiddleAlpha = 200;

    /// <summary>Defines the DarkBorderChannel rendering value.</summary>
    private const byte DarkBorderChannel = 169;

    /// <summary>Defines the BorderMiddleOffset rendering value.</summary>
    private const double BorderMiddleOffset = 0.9D;

    /// <summary>Defines the BorderInnerOffset rendering value.</summary>
    private const double BorderInnerOffset = 0.8D;

    /// <summary>Defines the GradientCenter rendering value.</summary>
    private const double GradientCenter = 0.5D;

    /// <summary>Defines the CornerSizeDivisor rendering value.</summary>
    private const double CornerSizeDivisor = 10.0;

    /// <summary>Defines the LightBorderChannel rendering value.</summary>
    private const byte LightBorderChannel = 211;

    /// <summary>Defines the InnerGradientOffset rendering value.</summary>
    private const double InnerGradientOffset = 0.1D;

    /// <summary>Defines the StrokeSizeDivisor rendering value.</summary>
    private const double StrokeSizeDivisor = 20.0;

    /// <summary>The margin around the label.</summary>
    private const double TextMargin = 5;

    /// <summary>The diameter reduction for round indicators.</summary>
    private const double EllipseInset = 4;

    /// <summary>The trailing row or column index.</summary>
    private const int OuterGridIndex = 2;

    /// <summary>Stores the leds control state.</summary>
    private readonly List<Shape> _leds = [];

    /// <summary>Stores the ledText control state.</summary>
    private readonly TextBlock _ledText = new();

    /// <summary>Stores the ledStackPanel control state.</summary>
    private readonly StackPanel _ledStackPanel = new();

    /// <summary>Stores the layoutRoot control state.</summary>
    private readonly Grid _layoutRoot = new();

    /// <summary>Initializes a new instance of the <see cref="XamlLED"/> class.</summary>
    public XamlLED()
    {
        _layoutRoot.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        _layoutRoot.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        _layoutRoot.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        _layoutRoot.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _layoutRoot.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _layoutRoot.RowDefinitions.Add(new() { Height = GridLength.Auto });
        Content = _layoutRoot;
        Grid.SetRow(_ledStackPanel, 1);
        Grid.SetColumn(_ledStackPanel, 1);
        Grid.SetColumnSpan(_ledStackPanel, 1);
        Grid.SetRowSpan(_ledStackPanel, 1);
        _ = _layoutRoot.Children.Add(_ledStackPanel);

        _ledText.HorizontalAlignment = HorizontalAlignment.Center;
        _ledText.VerticalAlignment = VerticalAlignment.Center;
        _ledText.TextAlignment = TextAlignment.Center;
        _ledText.Text = Text;
        _ledText.Foreground = Foreground;
        _ledText.FontWeight = FontWeight;
        _ledText.FontSize = FontSize;
        _ledText.FontFamily = FontFamily;
        _ledText.FontStyle = FontStyle;
        _ledText.Margin = new(TextMargin);

        Grid.SetRow(_ledText, 1);
        Grid.SetColumn(_ledText, 1);
        Grid.SetColumnSpan(_ledText, 1);
        Grid.SetRowSpan(_ledText, 1);
        _ = _layoutRoot.Children.Add(_ledText);
        SetCurrentValue(LedOnColorsProperty, new List<Color> { DefaultOnColor });
        SetCurrentValue(LedOffColorsProperty, new List<Color> { DefaultOffColor });
        Loaded += (_, _) => LoadLeds();
    }

    /// <summary>Gets or sets the text.</summary>
    /// <value>The text.</value>
    [Description("Set the Text of the control")]
    [Category("Layout")]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets orientation of the leds.</summary>
    [Description("Gets or sets orientation of the leds")]
    [Category("Layout")]
    public Orientation LedOrientation
    {
        get => (Orientation)GetValue(LedOrientationProperty);
        set => SetValue(LedOrientationProperty, value);
    }

    /// <summary>Gets or sets the text position.</summary>
    /// <value>The text position.</value>
    [Description("Set the Text Position of the control")]
    [Category("Layout")]
    public TextPosition TextPosition
    {
        get => (TextPosition)GetValue(TextPositionProperty);
        set => SetValue(TextPositionProperty, value);
    }

    /// <summary>Gets or sets the on colors. Each entry creates one LED.</summary>
    [Description("Each on color defines one LED in the cluster.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOnColors
    {
        get => (IReadOnlyList<Color>)GetValue(LedOnColorsProperty);
        set => SetValue(LedOnColorsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether this instance is square.</summary>
    /// <value>
    ///   <c>true</c> if this instance is square; otherwise, <c>false</c>.
    /// </value>
    [Description("Gets or sets a value indicating whether the LED is square or round. Default is false.")]
    [Category("Layout")]
    public bool IsSquare
    {
        get => (bool)GetValue(IsSquareProperty);
        set => SetValue(IsSquareProperty, value);
    }

    /// <summary>Gets or sets the default color of the on.</summary>
    /// <value>
    /// The default color of the on.
    /// </value>
    public Color DefaultOnColor
    {
        get => (Color)GetValue(DefaultOnColorProperty);
        set => SetValue(DefaultOnColorProperty, value);
    }

    /// <summary>Gets or sets the off colors paired with the on colors in boolean mode.</summary>
    [Description("Supply one off color per LED for boolean mode.")]
    [Category("Layout")]
    public IReadOnlyList<Color> LedOffColors
    {
        get => (IReadOnlyList<Color>)GetValue(LedOffColorsProperty);
        set => SetValue(LedOffColorsProperty, value);
    }

    /// <summary>Gets or sets the default color of the off.</summary>
    /// <value>
    /// The default color of the off.
    /// </value>
    public Color DefaultOffColor
    {
        get => (Color)GetValue(DefaultOffColorProperty);
        set => SetValue(DefaultOffColorProperty, value);
    }

    /// <summary>Gets or sets the size of the led.</summary>
    /// <value>The size of the led.</value>
    [Description("Set the LED size of the control, default is 40")]
    [Category("Layout")]
    public double LEDSize
    {
        get => (double)GetValue(LEDSizeProperty);
        set => SetValue(LEDSizeProperty, value);
    }

    /// <summary>Gets or sets the spacing (margin) around each LED.</summary>
    [Description("Gets or sets the spacing (margin) around each LED.")]
    [Category("Layout")]
    public double LedSpacing
    {
        get => (double)GetValue(LedSpacingProperty);
        set => SetValue(LedSpacingProperty, value);
    }

    /// <summary>Gets or sets the animation duration for cluster LED fade animations in seconds. Default is 0.1 seconds.</summary>
    [Description("Gets or sets animation duration for cluster LED fade animations in seconds. Default is 0.1 seconds.")]
    [Category("Appearance")]
    public double AnimationDurationSeconds
    {
        get => (double)GetValue(AnimationDurationSecondsProperty);
        set => SetValue(AnimationDurationSecondsProperty, value);
    }

    /// <summary>Gets or sets opacity of led in off mode.</summary>
    [Description("Gets or sets opacity of leds in off mode, only used in multiple Led mode.")]
    [Category("Appearance")]
    public double OffOpacity
    {
        get => (double)GetValue(OffOpacityProperty);
        set => SetValue(OffOpacityProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether this instance is true.</summary>
    /// <value><c>true</c> if this instance is true; otherwise, <c>false</c>.</value>
    [Description("Gets or sets a value indicating whether this instance is true, only valid when a single LED is used")]
    [Category("Control")]
    public bool IsTrue
    {
        get => (bool)GetValue(IsTrueProperty);
        set => SetValue(IsTrueProperty, value);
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
        get => (int)GetValue(ActiveLedProperty);
        set => SetValue(ActiveLedProperty, value);
    }

    /// <summary>Called when a dependency property changes on this control to mirror common properties to the inner TextBlock.</summary>
    /// <param name="e">The change event args.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ForegroundProperty)
        {
            _ledText.Foreground = (Brush)e.NewValue;
        }
        else if (e.Property == FontSizeProperty)
        {
            _ledText.FontSize = (double)e.NewValue;
        }
        else if (e.Property == FontWeightProperty)
        {
            _ledText.FontWeight = (FontWeight)e.NewValue;
        }
        else if (e.Property == FontFamilyProperty)
        {
            _ledText.FontFamily = (FontFamily)e.NewValue;
        }
        else if (e.Property == FontStyleProperty)
        {
            _ledText.FontStyle = (FontStyle)e.NewValue;
        }
    }

    /// <summary>Handles led spacing changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void LedSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not XamlLED led || led._leds.Count == 0)
        {
            return;
        }

        Thickness margin = new((double)e.NewValue);
        foreach (var shape in led._leds)
        {
            shape.Margin = margin;
        }
    }

    /// <summary>Handles led orientation changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void LedOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is XamlLED led)
        {
            led._ledStackPanel.Orientation = (Orientation)e.NewValue;
        }
    }

    /// <summary>Handles led size change.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void LedSizeChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is XamlLED led)
        {
            led.LoadLeds();
        }
    }

    /// <summary>Handles text change.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void TextChange(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((XamlLED)d)._ledText.Text = (string?)e.NewValue ?? string.Empty;

    /// <summary>Handles text position changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void TextPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var caption = ((XamlLED)d)._ledText;
        var position = (TextPosition)e.NewValue;
        Grid.SetRow(caption, position switch { TextPosition.Top => 0, TextPosition.Bottom => OuterGridIndex, _ => 1 });
        Grid.SetColumn(caption, position switch { TextPosition.Left => 0, TextPosition.Right => OuterGridIndex, _ => 1 });
        caption.VerticalAlignment = position switch
        {
            TextPosition.Top => VerticalAlignment.Top,
            TextPosition.Bottom => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center,
        };
        caption.HorizontalAlignment = position switch
        {
            TextPosition.Left => HorizontalAlignment.Left,
            TextPosition.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center,
        };
        caption.TextAlignment = position switch
        {
            TextPosition.Left => TextAlignment.Left,
            TextPosition.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
    }

    /// <summary>Handles is true property changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void IsTruePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var led = (XamlLED)d;
        if (led.ActiveLed == -1)
        {
            led.UpdateState();
        }
        else
        {
            // Preserve the consumer's binding when switching back to boolean mode.
            led.SetCurrentValue(ActiveLedProperty, -1);
        }
    }

    /// <summary>Handles state changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void StateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((XamlLED)d).UpdateState();

    /// <summary>Handles is square changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void IsSquareChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is XamlLED led)
        {
            led.LoadLeds();
        }
    }

    /// <summary>Handles led on colors changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void LedOnColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is Color color)
        {
            d.SetCurrentValue(LedOnColorsProperty, new List<Color> { color });
        }
        else
        {
            ((XamlLED)d).LoadLeds();
        }
    }

    /// <summary>Handles led off colors changed.</summary>
    /// <param name="d">The changed control.</param>
    /// <param name="e">The property change details.</param>
    private static void LedOffColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is Color color)
        {
            d.SetCurrentValue(LedOffColorsProperty, new List<Color> { color });
        }
        else
        {
            ((XamlLED)d).UpdateState();
        }
    }

    /// <summary>Handles is non negative finite.</summary>
    /// <param name="value">The value to validate.</param>
    /// <returns>Whether the value is finite and nonnegative.</returns>
    private static bool IsNonNegativeFinite(object value) => value is double number && number >= 0 && !double.IsInfinity(number);

    /// <summary>Handles get led color.</summary>
    /// <param name="color">The indicator color.</param>
    /// <returns>The indicator fill brush.</returns>
    private static RadialGradientBrush GetLedColor(Color color) => new(
            [
                new GradientStop(Color.FromArgb(LowColorChannel, color.R, color.G, color.B), InnerGradientOffset),
                new GradientStop(Color.FromArgb(MiddleAlpha, color.R, color.G, color.B), MiddleGradientOffset),
                new GradientStop(Color.FromArgb(FullAlpha, color.R, color.G, color.B), 1.0D),
            ])
    { GradientOrigin = new(GradientCenter, GradientCenter), Center = new(GradientCenter, GradientCenter), RadiusX = GradientCenter, RadiusY = GradientCenter, };

    /// <summary>Creates the neutral border gradient.</summary>
    /// <returns>The border brush.</returns>
    private static RadialGradientBrush GetBorderBrush() => new(
        [
            new GradientStop(Color.FromArgb(FullAlpha, LightBorderChannel, LightBorderChannel, LightBorderChannel), BorderInnerOffset),
            new GradientStop(Color.FromArgb(FullAlpha, DarkBorderChannel, DarkBorderChannel, DarkBorderChannel), BorderMiddleOffset),
            new GradientStop(Color.FromArgb(FullAlpha, LowColorChannel, LowColorChannel, LowColorChannel), BorderOuterOffset),
        ])
    { GradientOrigin = new(GradientCenter, GradientCenter), Center = new(GradientCenter, GradientCenter), RadiusX = GradientCenter, RadiusY = GradientCenter, };

    /// <summary>Handles load leds.</summary>
    private void LoadLeds()
    {
        _ledText.Text = Text;
        _ledText.Foreground = Foreground;
        _ledText.FontWeight = FontWeight;
        _ledText.FontSize = FontSize;
        _ledText.FontFamily = FontFamily;
        _ledText.FontStyle = FontStyle;

        _ledStackPanel.Orientation = LedOrientation;
        _ledStackPanel.Children.Clear();
        _leds.Clear();

        foreach (var color in LedOnColors)
        {
            var srgb = GetBorderBrush();

            if (IsSquare)
            {
                var rectangle = new Rectangle
                {
                    Name = $"rectangles{_leds.Count}",
                    Height = LEDSize,
                    Width = LEDSize,
                    Margin = new(LedSpacing),
                    Fill = GetLedColor(color),
                    Stroke = srgb,
                    StrokeThickness = LEDSize / StrokeSizeDivisor,
                    RadiusX = LEDSize / CornerSizeDivisor,
                    RadiusY = LEDSize / CornerSizeDivisor,
                };
                rectangle.Fill.Opacity = OffOpacity;

                _ = _ledStackPanel.Children.Add(rectangle);
                _leds.Add(rectangle);
            }
            else
            {
                var ellipse = new Ellipse
                {
                    Name = $"ellipses{_leds.Count}",
                    Height = LEDSize > EllipseInset ? LEDSize - EllipseInset : LEDSize,
                    Width = LEDSize > EllipseInset ? LEDSize - EllipseInset : LEDSize,
                    Margin = new(LedSpacing),
                    Style = null,
                    StrokeThickness = LEDSize / StrokeSizeDivisor,
                    Fill = GetLedColor(color),
                    Stroke = srgb,
                };
                ellipse.Fill.Opacity = OffOpacity;

                _ = _ledStackPanel.Children.Add(ellipse);
                _leds.Add(ellipse);
            }
        }

        UpdateState();
    }

    /// <summary>Handles update state.</summary>
    private void UpdateState()
    {
        var booleanMode = ActiveLed == -1 && LedOffColors.Count == LedOnColors.Count;
        for (var i = 0; i < _leds.Count; i++)
        {
            var shape = _leds[i];
            var color = booleanMode && !IsTrue ? LedOffColors[i] : LedOnColors[i];
            var opacity = booleanMode || ActiveLed == i + 1 ? 1D : OffOpacity;
            var previous = shape.Fill.Opacity;
            var brush = GetLedColor(color);
            brush.Opacity = opacity;
            shape.Fill = brush;
            if (booleanMode || AnimationDurationSeconds <= 0 || previous.CompareTo(opacity) == 0)
            {
                continue;
            }

            var duration = TimeSpan.FromSeconds(AnimationDurationSeconds);
            brush.BeginAnimation(Brush.OpacityProperty, new DoubleAnimation(previous, opacity, duration) { FillBehavior = FillBehavior.Stop });
        }
    }
}
