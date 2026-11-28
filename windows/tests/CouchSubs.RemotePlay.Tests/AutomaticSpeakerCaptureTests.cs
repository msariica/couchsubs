// SPDX-License-Identifier: AGPL-3.0-only

using CouchSubs.RemotePlay;
using Xunit;

namespace CouchSubs.RemotePlay.Tests;

public class AutomaticSpeakerCaptureTests
{
    [Fact]
    public void MissingModelsFailClosedWithoutRecordingOrBlockingGameAudio()
    {
        var missing = Path.Combine(Path.GetTempPath(), "couchsubs-nonexistent-" + Guid.NewGuid().ToString("N"));
        using var recorder = new AutomaticSpeakerCapture(applicationDirectory: missing);
        Assert.False(recorder.IsReady);
        for (var index = 0; index < 1000; index++)
            recorder.Accept(new GameAudioFrame(new byte[1920], 2, 48000));
    }

    [Fact]
    public void MissingWorkerCanBeDisposedMoreThanOnce()
    {
        var missing = Path.Combine(Path.GetTempPath(), "couchsubs-nonexistent-" + Guid.NewGuid().ToString("N"));
        var recorder = new AutomaticSpeakerCapture(applicationDirectory: missing);
        recorder.Dispose();
        recorder.Dispose();
    }
}
