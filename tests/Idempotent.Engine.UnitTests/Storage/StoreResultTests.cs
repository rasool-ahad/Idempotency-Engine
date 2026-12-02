using Idempotent.Engine.Abstractions;

namespace Idempotent.Engine.UnitTests;

public sealed class StoreResultTests
{
    [Fact]
    public void Replay_outcome_requires_response_bytes()
    {
        Assert.Throws<ArgumentException>(() => AcquireResult.FromStatus(AcquireStatus.Replay));
        Assert.Throws<ArgumentException>(() => ReadResult.FromStatus(ReadStatus.Replay));

        var response = new StoredResponse(new byte[] { 1, 2, 3 });
        Assert.Same(response, AcquireResult.Replay(response).Response);
        Assert.Same(response, ReadResult.Replay(response).Response);
    }
}
