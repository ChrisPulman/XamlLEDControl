<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Images/Branding/hero-dark.png">
  <img src="Images/Branding/hero-light.png" alt="XamlLED for WPF, Avalonia and WinUI 3" width="1600">
</picture>

# XamlLED

Show whether a device is connected, which stage a job has reached, or which alarms are active. Bind one LED to a Boolean, select a light in a row or column by number, or switch a whole group between two color palettes. Add a caption so people can read the state without relying on color.

## Choose your package

Run the command for your app in the project directory.

| UI framework | Install | Supported targets |
| --- | --- | --- |
| [WPF](https://www.nuget.org/packages/XamlLEDControl.WPF/) | `dotnet add package XamlLEDControl.WPF` | .NET 10 and 11 for Windows, .NET Framework 4.6.2, 4.7, 4.7.1, 4.7.2, 4.8 and 4.8.1 |
| [Avalonia 12](https://www.nuget.org/packages/XamlLEDControl.Avalonia/) | `dotnet add package XamlLEDControl.Avalonia` | .NET 10 and 11 |
| [WinUI 3](https://www.nuget.org/packages/XamlLEDControl.WinUI/) | `dotnet add package XamlLEDControl.WinUI` | `net10.0-windows10.0.19041.0` and `net11.0-windows10.0.19041.0` |

For WinUI, use a Windows App SDK project. The control targets Windows SDK 10.0.19041.0 with a minimum Windows version of 10.0.17763.0.

## Set up your view

Add the matching namespace to the opening tag of your window, page or user control.

| Framework | XAML namespace |
| --- | --- |
| WPF | `xmlns:led="https://github.com/ChrisPulman/XamlLEDControl.WPF"` |
| Avalonia | `xmlns:led="https://github.com/ChrisPulman/XamlLEDControl.Avalonia"` |
| WinUI 3 | `xmlns:led="using:CP.XamlLEDControl.WinUI"` |

**Avalonia only** — Merge the control theme into `App.axaml`. If your application already has merged dictionaries, add just the `ResourceInclude` to that collection.

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceInclude Source="avares://XamlLEDControl.Avalonia/XamlLED.axaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

WPF and WinUI need no additional resources.

## Show a connection state

Place this control in your layout. Bind `IsConnected` and `ConnectionLabel` to properties on your view model. For example, return “Online” or “Offline” from the label and raise property change notifications for both values when the connection changes.

```xml
<led:XamlLED IsTrue="{Binding IsConnected}"
             Text="{Binding ConnectionLabel}" TextPosition="Right"
             DefaultOnColor="LimeGreen" DefaultOffColor="DarkRed"
             LEDSize="28" FontSize="16" />
```

For a quick preview without a view model, replace the bindings with `IsTrue="True"` and `Text="Online"`.

## Create a light in C#

Use the imports for your framework. The remaining C# examples work with any of these sets.

**WPF**

```csharp
using CP.XamlLEDControl.WPF;
using Colors = System.Windows.Media.Colors;
```

**Avalonia**

```csharp
using CP.XamlLEDControl.Avalonia;
using Colors = Avalonia.Media.Colors;
```

**WinUI 3**

```csharp
using CP.XamlLEDControl.WinUI;
using Colors = Microsoft.UI.Colors;
```

Add `<StackPanel x:Name="StatusPanel" />` to your view. In the constructor after `InitializeComponent()`, create a square indicator and add it to the panel.

```csharp
var pump = new XamlLED
{
    Text = "Pump stopped",
    TextPosition = TextPosition.Right,
    IsSquare = true,
    LEDSize = 24,
    DefaultOnColor = Colors.LimeGreen,
    DefaultOffColor = Colors.Gray
};
StatusPanel.Children.Add(pump);
```

When the pump starts, update the same instance on the UI thread. Keep it in a field if you need to access it from another method.

```csharp
pump.IsTrue = true;
pump.Text = "Pump running";
```

## Highlight a stage in a sequence

Add a named cluster to your view. This example stacks the lights vertically and places the caption above them.

```xml
<led:XamlLED x:Name="Stages" TextPosition="Top"
             LedOrientation="Vertical" LEDSize="32" LedSpacing="4"
             OffOpacity="0.2" AnimationDurationSeconds="0.25" />
```

After `InitializeComponent()`, supply one on color per stage. The first light has index **1**. The selected light is fully opaque and the others keep their on colors at reduced opacity.

```csharp
Stages.LedOnColors = new[] { Colors.Gold, Colors.DodgerBlue, Colors.LimeGreen };
Stages.ActiveLed = 2;
Stages.Text = "Processing";
```

Set `Stages.ActiveLed = 3;` to highlight the last stage or `Stages.ActiveLed = 0;` to dim all three. For MVVM, bind `ActiveLed="{Binding StageNumber}"` and `Text="{Binding StageName}"` instead of assigning those properties in code. The control displays the selection supplied by your app.

## Switch a whole cluster on or off

To reuse the same cluster as a group, give each light an off color and explicitly return to Boolean mode.

```csharp
Stages.LedOffColors = new[] { Colors.DarkGoldenrod, Colors.Navy, Colors.DarkGreen };
Stages.ActiveLed = -1;
Stages.IsTrue = false;
Stages.Text = "Standby";
```

Set `IsTrue` to `true` to show all three on colors. Both palettes display at full opacity in this mode. For independent Boolean states, use a separate `XamlLED` for each binding.

| State | What you see |
| --- | --- |
| `ActiveLed = -1` and equal palette lengths | `IsTrue` chooses the on or off palette. |
| `ActiveLed` between 1 and the number of lights | One bright light. All others use `OffOpacity`. |
| Any other index, or `-1` with unequal palette lengths | All on colors appear at `OffOpacity`. |

Changing `IsTrue` resets `ActiveLed` to `-1`. Assigning the current Boolean value again does not trigger that reset. Set `ActiveLed` explicitly when switching modes, and avoid driving both properties from competing bindings.

## Property reference

| Property | Default | How to use it |
| --- | --- | --- |
| `IsTrue` | `false` | Switch between matching on and off palettes. |
| `ActiveLed` | `-1` | Choose Boolean mode, a one-based selection or zero to dim all lights. |
| `DefaultOnColor` | `Green` | Set the on color for a single light. Changing it replaces the entire on palette with one color. |
| `DefaultOffColor` | `Red` | Set the off color for a single light. Changing it replaces the entire off palette with one color. |
| `LedOnColors` | One green entry | Set the colors in display order. The list length controls the light count. An empty list draws no lights. |
| `LedOffColors` | One red entry | Supply one off color for each on color in Boolean mode. |
| `OffOpacity` | `0.4` | Set unselected lights from transparent (`0`) to fully opaque (`1`). |
| `AnimationDurationSeconds` | `0.1` | Set the duration of opacity changes. Use `0` for immediate updates. |
| `LedOrientation` | `Horizontal` | Arrange lights in a row or use `Vertical` for a column. |
| `LEDSize` | `40` | Set the nominal size of each light in device-independent units. |
| `LedSpacing` | `2` | Set the margin around each light. Adjacent margins add together. |
| `IsSquare` | `false` | Use `true` for a square with rounded corners. |
| `Text` | Empty | Set the caption. Use this property for the label because the control manages its own content. |
| `TextPosition` | `Center` | Overlay the caption or place it at `Left`, `Right`, `Top` or `Bottom`. |

Both palettes accept `IReadOnlyList<Color>`, including arrays and `List<Color>`. Assign a new list to refresh the display after editing colors. Use `System.Windows.Media.Color` for WPF, `Avalonia.Media.Color` for Avalonia or `Windows.UI.Color` for WinUI.

Style the caption with `Foreground`, `FontFamily`, `FontSize` and `FontWeight`. Use finite, nonnegative sizes, margins and durations. For consistent behavior across frameworks, keep opacity between 0 and 1 and fades at or below 3,600 seconds.

[Source and issues](https://github.com/ChrisPulman/XamlLEDControl) · [Branding pack](https://github.com/ChrisPulman/XamlLEDControl/tree/main/Images/Branding) · [MIT license](https://github.com/ChrisPulman/XamlLEDControl/blob/main/LICENSE)
