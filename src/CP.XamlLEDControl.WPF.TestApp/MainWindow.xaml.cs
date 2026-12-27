// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CrissCross.WPF.UI.Appearance;

namespace CP.XamlLEDControl.WPF.TestApp;

/// <summary>Interaction logic for MainWindow.xaml.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class MainWindow
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => SystemThemeWatcher.Watch(this);
        Closing += (_, _) => SystemThemeWatcher.UnWatch(this);
    }
}
