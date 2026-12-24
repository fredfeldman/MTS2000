using MTS2000.Core.Protocol;

namespace MTS2000.Tests;

public class FirmwareReplyValidationTests
{
    [Fact]
    public void QueryFirmwareVersion_RetriesAfterCorruptedReply()
    {
        using var transport = new FakeRadioTransport { CorruptFirmwareReplies = 1 };
        using var session = new RadioProgrammingSession(transport);

        Assert.Equal(16.20M, session.QueryFirmwareVersion());
        Assert.Equal(0, transport.CorruptFirmwareReplies);
    }

    [Fact]
    public void QueryFirmwareVersion_RejectsNonDecimalVersion()
    {
        using var transport = new FakeRadioTransport { FirmwareMajorBcd = 0xFF };
        using var session = new RadioProgrammingSession(transport);

        Assert.Throws<InvalidOperationException>(() => session.QueryFirmwareVersion());
    }
}

public class CorruptFirmwareReplyTests
{
    [Fact]
    public void QueryFirmwareVersion_FailsWhenEveryReplyIsCorrupted()
    {
        using var transport = new FakeRadioTransport { CorruptFirmwareReplies = int.MaxValue };
        using var session = new RadioProgrammingSession(transport);

        var error = Assert.Throws<InvalidOperationException>(() => session.QueryFirmwareVersion());
        Assert.Contains("corrupted", error.Message);
    }
}
