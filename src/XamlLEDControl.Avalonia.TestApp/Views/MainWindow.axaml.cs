// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Controls;

namespace XamlLEDControl.Avalonia.TestApp.Views;

/// <summary>Hosts the sample controls.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class MainWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow() => InitializeComponent();
}
