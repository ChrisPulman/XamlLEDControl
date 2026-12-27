# XamlLEDControl

Display a single status light or a row of selectable LEDs in WPF, Avalonia or WinUI 3. Install the package for your UI framework and add the corresponding namespace to your view.

| Package | Modern targets | .NET Framework | XAML namespace |
| --- | --- | --- | --- |
| XamlLEDControl.WPF | .NET 10 and 11 for Windows | 4.6.2, 4.7, 4.7.1, 4.7.2, 4.8, 4.8.1 | `xmlns:led="https://github.com/ChrisPulman/XamlLEDControl.WPF"` |
| XamlLEDControl.Avalonia | .NET 10 and 11 | — | `xmlns:led="https://github.com/ChrisPulman/XamlLEDControl.Avalonia"` |
| XamlLEDControl.WinUI | .NET 10 and 11 targeting Windows SDK 10.0.19041.0 | — | `xmlns:led="using:CP.XamlLEDControl.WinUI"` |

For Avalonia 12, merge the control theme into your application resources in App.axaml.

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceInclude Source="avares://XamlLEDControl.Avalonia/XamlLED.axaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

WPF and WinUI build the control directly. For example, install the WinUI package in a Windows App SDK application with `dotnet add package XamlLEDControl.WinUI`.

## Single light

```xml
<led:XamlLED Text="Connected" TextPosition="Right"
             LEDSize="36" DefaultOnColor="LimeGreen" DefaultOffColor="DarkGreen"
             IsTrue="{Binding IsConnected}" />
```

The default light is round, green when on and red when off. Set `IsSquare="True"` for rounded corners. The caption uses the control's foreground and font. Place it at the top, bottom, left, right or center.

## Cluster

```xml
<led:XamlLED x:Name="Cluster" Text="Status" TextPosition="Top"
             LedOrientation="Horizontal" LEDSize="32" LedSpacing="4"
             OffOpacity="0.35" AnimationDurationSeconds="0.5" />
```

Assign the lists after `InitializeComponent()`. Use `System.Windows.Media.Colors` in WPF, `Avalonia.Media.Colors` in Avalonia or `Microsoft.UI.Colors` in WinUI.

```csharp
Cluster.LedOnColors = new[] { Colors.Green, Colors.Gold, Colors.Red };
Cluster.LedOffColors = new[] { Colors.DarkGreen, Colors.Goldenrod, Colors.DarkRed };
Cluster.ActiveLed = 1;
```

- Both color properties accept `IReadOnlyList<Color>`, including arrays and `List<Color>`. The on-color list determines the number of lights. Assign a new list to refresh the display after editing colors.
- A positive `ActiveLed` selects a one-based index. Zero or an out-of-range positive index dims all lights. Bind `ActiveLed` to an integer for a status selector.
- With `ActiveLed = -1` and matching list lengths, `IsTrue` switches every light between its paired colors. Changing `IsTrue` returns to this mode.
- `OffOpacity` defaults to 0.4. The default fade lasts 0.1 seconds. Set `AnimationDurationSeconds` to zero for immediate changes.

## Build and test

On x64 Windows with the .NET 11 SDK and .NET 10 and 11 desktop runtimes, run the following from the repository root.

```powershell
dotnet build src/XamlLEDControl.slnx -c Release
dotnet test --solution src/XamlLEDControl.slnx -c Release --no-build --coverage --coverage-output-format cobertura
dotnet pack src/XamlLEDControl.slnx -c Release --no-build -o output
```

The TUnit suites use an STA thread for WPF, headless Avalonia and a native WinUI dispatcher. The WinUI animation test briefly opens a window. Cobertura reports are written under `TestResults`. Run `./build.cmd Test` for the NUKE workflow. Package versions are maintained in `Directory.Packages.props`.

## Versioning

MinVer reads unprefixed Git tags such as `2.0.5`. Use a full clone with tags to reproduce package versions. A tagged commit builds that version. Later commits normally produce a prerelease of the next patch. Run `./build.cmd Print` to see the current version.

The main branch workflow uses the stable part of the calculated version for the build, NuGet packages and matching GitHub release tag. Run `./build.cmd Pack --configuration Release` to build, test and package locally without publishing.

[MIT license](LICENSE)
