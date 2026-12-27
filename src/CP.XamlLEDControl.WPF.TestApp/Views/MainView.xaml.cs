// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Windows.Media;
using System.Windows.Threading;

namespace CP.XamlLEDControl.WPF.TestApp.Views;

/// <summary>Interaction logic for MainView.xaml.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class MainView
{
    /// <summary>Initializes a new instance of the <see cref="MainView"/> class.</summary>
    public MainView()
    {
        InitializeComponent();
        led.LedOnColors = [Colors.Green, Colors.Red, Colors.Green, Colors.Red];
        led.LedOffColors = [Colors.DarkRed, Colors.DarkGreen, Colors.DarkRed, Colors.DarkGreen];

        var model = new MainViewModel();
        DataContext = model;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => model.Toggle();
        Loaded += (_, _) => timer.Start();
        Unloaded += (_, _) => timer.Stop();
    }
}
