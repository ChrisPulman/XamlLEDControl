// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace XamlLEDControl.Avalonia.TestApp.ViewModels;

/// <summary>Provides the sample indicator state.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public class MainViewModel
{
    /// <summary>Gets the Title.</summary>
    /// <value>
    /// The Title.
    /// </value>
    public string Title { get; } = "XamlLEDControl for Avalonia";
}
