// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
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

namespace XamlLEDControl.WinUI.Tests;

/// <summary>Verifies the WinUI LED visual tree and dependency properties.</summary>
public class LedTests
{
    private static readonly Task<DispatcherQueue> Dispatcher = StartDispatcher();

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DefaultsRenderOneRedCircle() => await RunOnUI(async () =>
    {
        var led = new XamlLED();
        var shape = (Shape)Panel(led).Children[0];
        await Assert.That(shape is Ellipse).IsTrue();
        await Assert.That(shape.Width).IsEqualTo(40);
        await Assert.That(((RadialGradientBrush)shape.Fill).GradientStops[2].Color).IsEqualTo(Colors.Red);
        await Assert.That(shape.Opacity).IsEqualTo(1);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClusterUsesOneBasedSelectionAndIndependentCollections() => await RunOnUI(async () =>
    {
        var first = new XamlLED { LedOnColors = [Colors.Green, Colors.Blue], LedOffColors = [], ActiveLed = 2, OffOpacity = 0.2 };
        var second = new XamlLED();
        await Assert.That(Panel(first).Children.Count).IsEqualTo(2);
        await Assert.That(Math.Abs(Panel(first).Children[0].Opacity - 0.2) < 0.00001).IsTrue();
        await Assert.That(Panel(first).Children[1].Opacity).IsEqualTo(1);
        first.LedOnColors.Add(Colors.Yellow);
        await Assert.That(second.LedOnColors.Count).IsEqualTo(1);
        first.IsTrue = true;
        await Assert.That(first.ActiveLed).IsEqualTo(-1);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PropertiesRebuildShapeAndPositionText() => await RunOnUI(async () =>
    {
        var led = new XamlLED { IsSquare = true, LEDSize = 64, LedSpacing = 5, LedOrientation = Orientation.Vertical, TextPosition = TextPosition.Left, Text = "Ready" };
        var panel = Panel(led);
        var shape = (Shape)panel.Children[0];
        var text = (TextBlock)((Grid)led.Content).Children[1];
        await Assert.That(shape is Rectangle).IsTrue();
        await Assert.That(shape.Width).IsEqualTo(64);
        await Assert.That(shape.Margin.Left).IsEqualTo(5);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(text.Text).IsEqualTo("Ready");
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(0);
        led.DefaultOffColor = Colors.Purple;
        await Assert.That(((RadialGradientBrush)((Shape)Panel(led).Children[0]).Fill).GradientStops[2].Color).IsEqualTo(Colors.Purple);
        led.IsTrue = true;
        await Assert.That(((RadialGradientBrush)((Shape)Panel(led).Children[0]).Fill).GradientStops[2].Color).IsEqualTo(Colors.Green);
    });

    /// <summary>Verifies LED state and layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InvalidGeometryAndSelectionRemainSafe() => await RunOnUI(async () =>
    {
        var led = new XamlLED { LEDSize = double.NaN, LedSpacing = -1, OffOpacity = 5, ActiveLed = 99 };
        var shape = (Shape)Panel(led).Children[0];
        await Assert.That(shape.Width).IsEqualTo(40);
        await Assert.That(shape.Margin.Left).IsEqualTo(2);
        await Assert.That(shape.Opacity).IsEqualTo(1);
        led.OffOpacity = double.NaN;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - 0.4) < 0.00001).IsTrue();
        led.Text = "Ready";
        led.Text = null!;
        await Assert.That(((TextBlock)((Grid)led.Content).Children[1]).Text).IsEqualTo(string.Empty);
        led.LedOnColors = null!;
        await Assert.That(Panel(led).Children.Count).IsEqualTo(0);
    });

    /// <summary>Verifies layout positions, color updates, and cluster modes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PositionsColorsAndClusterPropertiesUpdate() => await RunOnUI(async () =>
    {
        var led = new XamlLED { LedOnColors = [Colors.Blue, Colors.Green], LedOffColors = [Colors.Red], AnimationDurationSeconds = 0 };
        foreach (var position in Enum.GetValues<TextPosition>())
        {
            led.TextPosition = position;
            var text = (TextBlock)((Grid)led.Content).Children[1];
            await Assert.That(Grid.GetRow(text)).IsEqualTo(position == TextPosition.Top ? 0 : position == TextPosition.Bottom ? 2 : 1);
            await Assert.That(Grid.GetColumn(text)).IsEqualTo(position == TextPosition.Left ? 0 : position == TextPosition.Right ? 2 : 1);
        }

        led.IsTrue = true;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - led.OffOpacity) < 0.00001).IsTrue();
        led.ActiveLed = 0;
        await Assert.That(Math.Abs(Panel(led).Children[0].Opacity - led.OffOpacity) < 0.00001).IsTrue();
        led.ActiveLed = 1;
        await Assert.That(Panel(led).Children[0].Opacity).IsEqualTo(1);
        led.DefaultOnColor = Colors.Yellow;
        await Assert.That(led.LedOnColors[0]).IsEqualTo(Colors.Yellow);
        await Assert.That(led.AnimationDurationSeconds).IsEqualTo(0);
        await Assert.That(led.TextPosition).IsEqualTo(TextPosition.Center);
        await Assert.That(led.IsSquare).IsFalse();
        await Assert.That(led.LEDSize).IsEqualTo(40);
        await Assert.That(led.LedSpacing).IsEqualTo(2);
    });

    /// <summary>Exercises live storyboard transitions and unload cleanup.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task LoadedClusterCanInterruptAFade() => await RunOnUI(async () =>
    {
        var led = new XamlLED { LedOnColors = [Colors.Blue, Colors.Green], ActiveLed = 1 };
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        led.Loaded += (_, _) => loaded.TrySetResult();
        var window = new Window { Content = led };
        try
        {
            window.Activate();
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(10));
            led.ActiveLed = 2;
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

    private static StackPanel Panel(XamlLED led) => (StackPanel)((Grid)led.Content).Children[0];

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
                completion.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private static async Task RunOnUI(Func<Task> action)
    {
        var dispatcher = await Dispatcher.WaitAsync(TimeSpan.FromSeconds(30));
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        dispatcher.TryEnqueue(async () =>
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
        });
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }
}
