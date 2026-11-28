// SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using CouchSubs.RemotePlay;
using Xunit;

namespace CouchSubs.RemotePlay.Tests;

public class GameAudioProbeTests
{
    [Fact]
    public void WritesValidPcm16WaveHeader()
    {
        var pcm = new byte[48000 / 10 * 2 * 2]; // 100 ms, 48kHz stereo
        var wav = GameAudioProbe.WaveBytes(pcm, 2, 48000);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVEfmt ", Encoding.ASCII.GetString(wav, 8, 8));
        Assert.Equal("data", Encoding.ASCII.GetString(wav, 36, 4));
        Assert.Equal((uint)wav.Length - 8u, BitConverter.ToUInt32(wav, 4));
        Assert.Equal((uint)pcm.Length, BitConverter.ToUInt32(wav, 40));
        Assert.Equal((ushort)2, BitConverter.ToUInt16(wav, 22));
        Assert.Equal(48000u, BitConverter.ToUInt32(wav, 24));
    }

    [Fact]
    public void RejectsInvalidRateBeforeWaveCreation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GameAudioProbe.WaveBytes([1, 2], 2, 96000));
    }
}
