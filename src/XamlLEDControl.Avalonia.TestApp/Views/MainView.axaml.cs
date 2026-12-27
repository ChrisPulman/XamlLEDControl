// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace XamlLEDControl.Avalonia.TestApp.Views;

/// <summary>Displays the sample indicators.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class MainView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="MainView"/> class.</summary>
    public MainView()
    {
        InitializeComponent();
        led.LedOnColors = [Colors.Green, Colors.Red, Colors.Green, Colors.Red];
        led.LedOffColors = [Colors.DarkRed, Colors.DarkGreen, Colors.DarkRed, Colors.DarkGreen];
    }

    /// <summary>Toggles the sample indicators.</summary>
    /// <param name="sender">The button raising the event.</param>
    /// <param name="e">The routed event data.</param>
    public void Button_Click(object? sender, RoutedEventArgs e)
    {
        if (chkBox.IsChecked == true)
        {
            led.IsTrue = !led.IsTrue;
        }
        else
        {
            led.IsTrue = false;
            led.ActiveLed = led.ActiveLed < 0 || led.ActiveLed >= led.LedOnColors.Count ? 0 : led.ActiveLed + 1;
        }

        led1.IsTrue = !led1.IsTrue;
    }
}
