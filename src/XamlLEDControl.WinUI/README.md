# XamlLEDControl.WinUI

WinUI 3 LED indicator for .NET 10 and .NET 11 on Windows. Install `XamlLEDControl.WinUI` into a Windows App SDK application, then use:

```xml
<Page xmlns:led="using:CP.XamlLEDControl.WinUI">
    <led:XamlLED Text="Running" IsTrue="{Binding IsRunning}" LEDSize="40" />
</Page>
```

`LedOnColors` determines the LED count. Assign independent color lists to `LedOnColors` and `LedOffColors` to display a cluster. With matching counts and `ActiveLed = -1`, `IsTrue` selects the on/off colors. `ActiveLed = 0` dims every LED; positive values select a one-based LED index. Changing `IsTrue` returns to boolean mode. Replace color lists after editing them to refresh the visual tree.

`IsSquare`, `LEDSize`, `LedSpacing`, `LedOrientation`, `TextPosition`, `OffOpacity`, and `AnimationDurationSeconds` configure presentation. Font properties and `Foreground` flow to the caption. Selection fades use WinUI storyboards and stop when unloaded. The control builds its visual tree directly and needs no resource dictionary registration.
