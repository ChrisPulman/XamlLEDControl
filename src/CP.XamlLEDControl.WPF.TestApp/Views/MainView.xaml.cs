// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Threading;

namespace CP.XamlLEDControl.WPF.TestApp.Views;

/// <summary>
/// Interaction logic for MainView.xaml.
/// </summary>
public partial class MainView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainView"/> class.
    /// </summary>
    public MainView()
    {
        InitializeComponent();
        led.LedOnColors = new List<Color>([Colors.Green, Colors.Red, Colors.Green, Colors.Red]);
        led.LedOffColors = new List<Color>([Colors.DarkRed, Colors.DarkGreen, Colors.DarkRed, Colors.DarkGreen]);

        var model = new MainViewModel();
        DataContext = model;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => model.Toggle();
        Loaded += (_, _) => timer.Start();
        Unloaded += (_, _) => timer.Stop();
    }
}
