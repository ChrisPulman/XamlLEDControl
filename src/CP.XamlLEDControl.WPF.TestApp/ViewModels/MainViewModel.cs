// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CP.XamlLEDControl.WPF;

/// <summary>
/// MainViewModel.
/// </summary>
/// <seealso cref="ReactiveObject" />
public partial class MainViewModel : ReactiveObject
{
    [Reactive]
    private bool _isTrue;
    [Reactive]
    private bool _clusterIsTrue;
    [Reactive]
    private bool _isChecked;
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
            ActiveLed = ActiveLed is < 0 or >= 4 ? 0 : ActiveLed + 1;
        }
    }
}
