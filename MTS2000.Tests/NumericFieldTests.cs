using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MTS2000.App;
using MTS2000.App.Services;
using MTS2000.App.ViewModels;

namespace MTS2000.Tests;

/// <summary>Typing into the numeric fields of the real <see cref="MainWindow"/> (never shown).</summary>
public sealed class NumericFieldTests : IDisposable
{
    private readonly string _logDirectory = Path.Combine(Path.GetTempPath(), $"mts2000-field-log-{Guid.NewGuid():N}");

    [Fact]
    public void DecimalFrequency_IsKeptAsTyped() => WithWindow((window, viewModel) =>
    {
        Type(window.ReceiveFrequencyBox, "154.505");
        Assert.Equal("154.505", window.ReceiveFrequencyBox.Text);

        Leave(window.ReceiveFrequencyBox);
        Assert.Equal(154.505, viewModel.SelectedChannel!.ReceiveFrequencyMhz);
        Assert.True(viewModel.IsDirty);
    });

    [Theory]
    [InlineData("9999")]
    [InlineData("NaN")]
    public void RejectedFrequency_LeavesModelUntouchedAndBlocksSave(string typed) => WithWindow((window, viewModel) =>
    {
        Type(window.ReceiveFrequencyBox, typed);
        Leave(window.ReceiveFrequencyBox);

        Assert.Equal(154, viewModel.SelectedChannel!.ReceiveFrequencyMhz);
        Assert.True(Validation.GetHasError(window.ReceiveFrequencyBox));

        Assert.NotNull(viewModel.CommitCodeplugEdits!()); // checked first: an unblocked save opens a dialog and hangs
        viewModel.SaveCodeplugCommand.Execute(null);
        Assert.StartsWith("Not saved. Receive frequency:", viewModel.StatusMessage);
        Assert.Equal(typed, window.ReceiveFrequencyBox.Text);
    });

    [Fact]
    public void RejectedFrequency_IsDroppedWhenSwitchingChannel() => WithWindow((window, viewModel) =>
    {
        var original = viewModel.SelectedChannel!;
        Type(window.ReceiveFrequencyBox, "9999");
        Leave(window.ReceiveFrequencyBox);
        viewModel.AddChannelCommand.Execute(null);
        Pump();
        viewModel.SelectedChannel = original;
        Pump();

        Assert.Equal(154, original.ReceiveFrequencyMhz);
        Assert.Equal("154", window.ReceiveFrequencyBox.Text);
        Assert.Null(viewModel.CommitCodeplugEdits!());
    });

    [Fact]
    public void EditStillInProgress_IsCommittedWithoutLosingFocus() => WithWindow((window, viewModel) =>
    {
        Type(window.TransmitFrequencyBox, "146.52");

        Assert.Null(viewModel.CommitCodeplugEdits!());
        Assert.Equal(146.52, viewModel.SelectedChannel!.TransmitFrequencyMhz);
    });

    [Fact]
    public void NonIntegerSquelch_BlocksSave() => WithWindow((window, viewModel) =>
    {
        Type(window.SquelchLevelBox, "5.5");

        Assert.NotNull(viewModel.CommitCodeplugEdits!());
        viewModel.SaveCodeplugCommand.Execute(null);
        Assert.StartsWith("Not saved. Squelch level:", viewModel.StatusMessage);
    });

    [Fact]
    public void RejectedRawLength_BlocksRawReadButNotCodeplug() => WithWindow((window, viewModel) =>
    {
        Type(window.RawMemoryLengthBox, "70000");

        Assert.NotNull(viewModel.CommitRawMemoryEdits!());
        viewModel.ReadRawMemoryCommand.Execute(null);
        Assert.StartsWith("Not read. Length:", viewModel.StatusMessage);
        Assert.Equal(256, viewModel.RawMemoryLength);
        Assert.Null(viewModel.CommitCodeplugEdits!());
    });

    [Fact]
    public void NoSelectedChannel_HasNothingToCommit() => WithWindow((_, viewModel) =>
    {
        viewModel.SelectedChannel = null;
        Pump();
        Assert.Null(viewModel.CommitCodeplugEdits!());
    });

    private static void Type(TextBox box, string text)
    {
        box.SelectAll();
        foreach (var character in text)
        {
            box.SelectedText = character.ToString();
            box.Select(box.SelectionStart + box.SelectionLength, 0);
        }
    }

    private static void Leave(TextBox box) => box.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, box));

    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private void WithWindow(Action<MainWindow, MainViewModel> test)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var viewModel = new MainViewModel(new GatedRadioCommunicationService(), new DebugLogService(_logDirectory));
                var window = new MainWindow(viewModel);
                Pump(); // bindings activate from the dispatcher queue
                test(window, viewModel);
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    public void Dispose()
    {
        if (Directory.Exists(_logDirectory))
        {
            Directory.Delete(_logDirectory, recursive: true);
        }
    }
}
