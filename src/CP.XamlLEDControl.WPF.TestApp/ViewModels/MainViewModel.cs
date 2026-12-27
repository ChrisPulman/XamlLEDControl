// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CP.XamlLEDControl.WPF;

/// <summary>Provides the sample indicator state.</summary>
/// <seealso cref="ReactiveObject" />
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class MainViewModel : ReactiveObject
{
    /// <summary>The number of cluster indicators.</summary>
    private const int ClusterLedCount = 4;

    /// <summary>Whether the single indicator is on.</summary>
    [Reactive]
    private bool _isTrue;

    /// <summary>Whether the cluster is on.</summary>
    [Reactive]
    private bool _clusterIsTrue;

    /// <summary>Whether the cluster uses Boolean mode.</summary>
    [Reactive]
    private bool _isChecked;

    /// <summary>The active cluster indicator index.</summary>
    [Reactive]
    private int _activeLed;

    /// <summary>Advances the sample indicators.</summary>
    [ReactiveCommand]
    public void Toggle()
    {
        IsTrue = !IsTrue;
        if (IsChecked)
        {
            ActiveLed = -1;
            ClusterIsTrue = !ClusterIsTrue;
        }
        else
        {
            ClusterIsTrue = false;
            ActiveLed = ActiveLed is < 0 or >= ClusterLedCount ? 0 : ActiveLed + 1;
        }
    }
}
