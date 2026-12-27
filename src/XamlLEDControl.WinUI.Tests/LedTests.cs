// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using CP.XamlLEDControl.WinUI;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using TUnit.Assertions;
using TUnit.Core;
using Windows.UI;

namespace XamlLEDControl.WinUI.Tests;

/// <summary>Verifies the WinUI LED visual tree and dependency properties.</summary>
public class LedTests
{
    /// <summary>The text used to verify label updates.</summary>
    private const string ReadyText = "Ready";

    /// <summary>The default LED size.</summary>
    private const int DefaultSize = 40;

    /// <summary>The alternate LED size.</summary>
    private const int AlternateSize = 64;

    /// <summary>The one-based index of the second LED.</summary>
    private const int SecondLed = 2;

    /// <summary>The number of LEDs in the cluster.</summary>
    private const int ClusterCount = 2;

    /// <summary>The color stop containing the main LED color.</summary>
    private const int MainColorStop = 2;

    /// <summary>The default spacing around LEDs.</summary>
    private const int DefaultSpacing = 2;

    /// <summary>The last row or column of the label layout.</summary>
    private const int LastGridTrack = 2;

    /// <summary>An opacity above the supported range.</summary>
    private const double InvalidOpacity = 5;

    /// <summary>The spacing used by the layout test.</summary>
    private const int AlternateSpacing = 5;

    /// <summary>An index outside the cluster.</summary>
    private const int InvalidSelection = 99;

    /// <summary>The dimmed opacity used by the cluster test.</summary>
    private const double DimOpacity = 0.2;

    /// <summary>The default opacity for inactive LEDs.</summary>
    private const double DefaultOffOpacity = 0.4;

    /// <summary>The tolerance for opacity comparisons.</summary>
    private const double OpacityTolerance = 0.00001;

    /// <summary>The timeout in seconds for loading the test window.</summary>
    private const int LoadTimeoutSeconds = 10;

    /// <summary>The timeout in seconds for dispatched operations.</summary>
    private const int DispatchTimeoutSeconds = 30;

    /// <summary>The shared WinUI dispatcher.</summary>
    private static readonly Task<DispatcherQueue> Dispatcher = StartDispatcher();

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DefaultsRenderOneRedCircle() => RunOnUI(static async () =>
    {
        var led = new XamlLED();
        var shape = (Shape)Panel(led).Children[0];
        await Assert.That(shape is Ellipse).IsTrue();
        await Assert.That(shape.Width).IsEqualTo(DefaultSize);
        await Assert.That(((RadialGradientBrush)shape.Fill).GradientStops[MainColorStop].Color).IsEqualTo(Colors.Red);
        await Assert.That(shape.Opacity).IsEqualTo(1);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ClusterUsesOneBasedSelectionAndIndependentCollections() => RunOnUI(static async () =>
    {
        var first = new XamlLED { LedOnColors = (Color[])[Colors.Green, Colors.Blue], LedOffColors = (Color[])[], ActiveLed = SecondLed, OffOpacity = DimOpacity };
        var second = new XamlLED();
        await Assert.That(Panel(first).Children.Count).IsEqualTo(ClusterCount);
        await Assert.That(Math.Abs(Panel(first).Children[0].Opacity - DimOpacity) < OpacityTolerance).IsTrue();
        await Assert.That(Panel(first).Children[1].Opacity).IsEqualTo(1);
        first.LedOnColors = (Color[])[Colors.Yellow];
        await Assert.That(Panel(first).Children.Count).IsEqualTo(1);
        await Assert.That(first.LedOnColors[0]).IsEqualTo(Colors.Yellow);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        first.IsTrue = true;
        await Assert.That(first.ActiveLed).IsEqualTo(-1);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PropertiesRebuildShapeAndPositionText() => RunOnUI(static async () =>
    {
        var led = new XamlLED { IsSquare = true, LEDSize = AlternateSize, LedSpacing = AlternateSpacing, LedOrientation = Orientation.Vertical, TextPosition = TextPosition.Left, Text = ReadyText };
        var panel = Panel(led);
        var shape = (Shape)panel.Children[0];
        var text = (TextBlock)((Grid)led.Content).Children[1];
        await Assert.That(shape is Rectangle).IsTrue();
        await Assert.That(shape.Width).IsEqualTo(AlternateSize);
        await Assert.That(shape.Margin.Left).IsEqualTo(AlternateSpacing);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(text.Text).IsEqualTo(ReadyText);
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(0);
        led.DefaultOffColor = Colors.Purple;
        await Assert.That(((RadialGradientBrush)((Shape)Panel(led).Children[0]).Fill).GradientStops[MainColorStop].Color).IsEqualTo(Colors.Purple);
        led.IsTrue = true;
        await Assert.That(((RadialGradientBrush)((Shape)Panel(led).Children[0]).Fill).GradientStops[MainColorStop].Color).IsEqualTo(Colors.Green);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task InvalidGeometryAndSelectionRemainSafe() => RunOnUI(static async () =>
    {
        var led = new XamlLED { LEDSize = double.NaN, LedSpacing = -1, OffOpacity = InvalidOpacity, ActiveLed = InvalidSelection };
        var shape = (Shape)Panel(led).Children[0];
        await Assert.That(shape.Width).IsEqualTo(DefaultSize);
        await Assert.That(shape.Margin.Left).IsEqualTo(DefaultSpacing);
        await Assert.That(shape.Opacity).IsEqualTo(1);
        led.OffOpacity = double.NaN;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - DefaultOffOpacity) < OpacityTolerance).IsTrue();
        led.Text = ReadyText;
        led.SetValue(XamlLED.TextProperty, null);
        await Assert.That(((TextBlock)((Grid)led.Content).Children[1]).Text).IsEqualTo(string.Empty);
        led.SetValue(XamlLED.LedOnColorsProperty, null);
        await Assert.That(Panel(led).Children.Count).IsEqualTo(0);
    });

    /// <summary>Verifies layout positions, color updates, and cluster modes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PositionsColorsAndClusterPropertiesUpdate() => RunOnUI(static async () =>
    {
        var led = new XamlLED { LedOnColors = (Color[])[Colors.Blue, Colors.Green], LedOffColors = (Color[])[Colors.Red], AnimationDurationSeconds = 0 };
        foreach (var position in Enum.GetValues<TextPosition>())
        {
            led.TextPosition = position;
            var text = (TextBlock)((Grid)led.Content).Children[1];
            await Assert.That(Grid.GetRow(text)).IsEqualTo(position switch { TextPosition.Top => 0, TextPosition.Bottom => LastGridTrack, _ => 1 });
            await Assert.That(Grid.GetColumn(text)).IsEqualTo(position switch { TextPosition.Left => 0, TextPosition.Right => LastGridTrack, _ => 1 });
        }

        led.IsTrue = true;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - led.OffOpacity) < OpacityTolerance).IsTrue();
        led.ActiveLed = 0;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - led.OffOpacity) < OpacityTolerance).IsTrue();
        led.ActiveLed = 1;
        await Assert.That(Panel(led).Children[0].Opacity).IsEqualTo(1);
        led.DefaultOnColor = Colors.Yellow;
        await Assert.That(led.LedOnColors[0]).IsEqualTo(Colors.Yellow);
        await Assert.That(led.AnimationDurationSeconds).IsEqualTo(0);
        await Assert.That(led.TextPosition).IsEqualTo(TextPosition.Center);
        await Assert.That(led.IsSquare).IsFalse();
        await Assert.That(led.LEDSize).IsEqualTo(DefaultSize);
        await Assert.That(led.LedSpacing).IsEqualTo(DefaultSpacing);
    });

    /// <summary>Exercises live storyboard transitions and unload cleanup.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [NotInParallel]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task LoadedClusterCanInterruptAFade() => RunOnUI(static async () =>
    {
        var led = new XamlLED { LedOnColors = (Color[])[Colors.Blue, Colors.Green], ActiveLed = 1 };
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        led.Loaded += (_, _) => loaded.TrySetResult();
        var window = new Window { Content = led };
        try
        {
            window.Activate();
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(LoadTimeoutSeconds));
            led.ActiveLed = SecondLed;
            led.ActiveLed = 1;
            led.AnimationDurationSeconds = 0;
            await Assert.That(Panel(led).Children[0].Opacity).IsEqualTo(1);
            await Assert.That(Panel(led).Children[1].Opacity).IsLessThan(1);
            await Assert.That(led.DefaultOnColor).IsEqualTo(Colors.Green);
            await Assert.That(led.DefaultOffColor).IsEqualTo(Colors.Red);
            led.ActiveLed = 0;
            await Assert.That(Panel(led).Children[0].Opacity).IsLessThan(1);
        }
        finally
        {
            window.Close();
        }
    });

    /// <summary>Gets the LED cluster panel.</summary>
    /// <param name="led">The LED control.</param>
    /// <returns>The cluster panel.</returns>
    private static StackPanel Panel(XamlLED led) => (StackPanel)((Grid)led.Content).Children[0];

    /// <summary>Starts the WinUI dispatcher thread.</summary>
    /// <returns>The initialized dispatcher.</returns>
    private static Task<DispatcherQueue> StartDispatcher()
    {
        var completion = new TaskCompletionSource<DispatcherQueue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                WinRT.ComWrappersSupport.InitializeComWrappers();
                Application.Start(args =>
                {
                    SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                    _ = new TestApplication();
                    completion.SetResult(DispatcherQueue.GetForCurrentThread());
                });
            }
            catch (Exception error)
            {
                _ = completion.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    /// <summary>Runs an asynchronous operation on the WinUI dispatcher.</summary>
    /// <param name="action">The operation to dispatch.</param>
    /// <returns>The dispatched operation.</returns>
    private static async Task RunOnUI(Func<Task> action)
    {
        var dispatcher = await Dispatcher.WaitAsync(TimeSpan.FromSeconds(DispatchTimeoutSeconds));
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!dispatcher.TryEnqueue(() => _ = CompleteAction(action, completion)))
        {
            completion.SetException(new InvalidOperationException("The WinUI dispatcher rejected the test operation."));
        }

        await completion.Task.WaitAsync(TimeSpan.FromSeconds(DispatchTimeoutSeconds));
    }

    /// <summary>Completes a dispatched operation and forwards failures to its caller.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <param name="completion">The completion source for its caller.</param>
    /// <returns>The asynchronous operation.</returns>
    private static async Task CompleteAction(Func<Task> action, TaskCompletionSource completion)
    {
        try
        {
            await action();
            completion.SetResult();
        }
        catch (Exception error)
        {
            completion.SetException(error);
        }
    }
}
