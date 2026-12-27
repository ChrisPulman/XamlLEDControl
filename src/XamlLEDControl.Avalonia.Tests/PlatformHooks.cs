// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Avalonia;
using Avalonia.Headless;
using TUnit.Core;

namespace XamlLEDControl.Avalonia.Tests;

/// <summary>Initializes the headless test platform.</summary>
public static class PlatformHooks
{
    /// <summary>Creates the platform services.</summary>
    [Before(HookType.TestSession)]
    public static void Initialize() => AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
}
