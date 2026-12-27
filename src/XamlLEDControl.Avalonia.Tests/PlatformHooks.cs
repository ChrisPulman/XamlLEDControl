// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Headless;
using TUnit.Core;

namespace XamlLEDControl.Avalonia.Tests;

/// <summary>Initializes the headless test platform.</summary>
public static class PlatformHooks
{
    /// <summary>Creates the platform services.</summary>
    [Before(HookType.TestSession)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Initialize() => AppBuilder.Configure<Application>().UseHeadless(new()).SetupWithoutStarting();
}
