using System.IO;
using MTS2000.App.Services;
using MTS2000.App.ViewModels;
using MTS2000.Core.Protocol;

namespace MTS2000.Tests;

/// <summary>What happens to the radio, and what the user is told, when an EEPROM write is interrupted.</summary>
public sealed class RawMemoryWriteTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("mts2000-raw-").FullName;

    [Fact]
    public void WriteEeprom_CancelledAfterFrameIsSent_StillCompletesThatFrame()
    {
        using var cancellation = new CancellationTokenSource();
        using var transport = new FakeRadioTransport { WriteReceived = cancellation.Cancel };
        using var session = new RadioProgrammingSession(transport);

        session.WriteEeprom(0x2000, [0xAB], cancellation.Token);

        Assert.True(cancellation.IsCancellationRequested);
        Assert.Equal(0xAB, transport.Eeprom[0x2000]);
    }

    [Fact]
    public async Task CancelledWrite_ReportsProgressAndBackup()
    {
        var radio = new GatedRadioCommunicationService();
        var viewModel = CreateViewModel(radio);
        radio.MemoryWriting = _ => viewModel.CancelOperationCommand.Execute(null);

        await viewModel.ExecuteRawMemoryWriteAsync(Path.Combine(_directory, "image.bin"), 0x100, Data(600));

        Assert.Contains("cancelled", viewModel.StatusMessage);
        AssertReportsPartialWrite(viewModel);
    }

    [Fact]
    public async Task FailedWrite_ReportsProgressAndBackup()
    {
        var radio = new GatedRadioCommunicationService
        {
            MemoryWriting = address =>
            {
                if (address != 0x100)
                {
                    throw new InvalidOperationException("simulated write failure");
                }
            },
        };
        var viewModel = CreateViewModel(radio);

        await viewModel.ExecuteRawMemoryWriteAsync(Path.Combine(_directory, "image.bin"), 0x100, Data(600));

        Assert.Contains("simulated write failure", viewModel.StatusMessage);
        AssertReportsPartialWrite(viewModel);
    }

    [Fact]
    public async Task FailureBeforeWriting_SaysNothingWasWritten()
    {
        var viewModel = CreateViewModel(new GatedRadioCommunicationService());

        // The backup cannot be saved because its folder does not exist.
        await viewModel.ExecuteRawMemoryWriteAsync(Path.Combine(_directory, "missing", "image.bin"), 0, Data(10));

        Assert.Contains("Nothing was written", viewModel.StatusMessage);
    }

    private void AssertReportsPartialWrite(MainViewModel viewModel)
    {
        var backup = Assert.Single(Directory.GetFiles(_directory, "*.before-write-*.bin"));
        Assert.Contains("Only 255 of 600 bytes", viewModel.StatusMessage);
        Assert.Contains(Path.GetFileName(backup), viewModel.StatusMessage);
        Assert.Contains(backup, viewModel.LogText);
        Assert.False(viewModel.IsBusy);
    }

    private MainViewModel CreateViewModel(GatedRadioCommunicationService radio) =>
        new(radio, new DebugLogService(Path.Combine(_directory, "logs"))) { IsConnected = true };

    private static byte[] Data(int length) => Enumerable.Repeat((byte)0x5A, length).ToArray();

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
