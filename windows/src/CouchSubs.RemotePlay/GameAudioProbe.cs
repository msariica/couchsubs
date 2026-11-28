// SPDX-License-Identifier: AGPL-3.0-only

using System.Text;

namespace CouchSubs.RemotePlay;

/// <summary>Chiaki/Opus'tan çözülen, kanal iç içe PCM16 ham ses bloğu (yalnız RAM).</summary>
public sealed record GameAudioFrame(byte[] Pcm, int Channels, int SampleRate);

/// <summary>
/// Yalnız COUCHSUBS_AUDIO_PROBE=1 açıkken ilk 10 saniyelik oyun sesini tek WAV'a kaydeden tanı aracı.
/// Ses blokları ağ iş parçacığında yalnız RAM'e kopyalanır; dosya ayrı iş parçacığında yazılır.
/// Otomatik karakter tanıma YAPMAZ ve hiçbir sesi internete göndermez.
/// </summary>
public sealed class GameAudioProbe
{
    private readonly object gate = new();
    private readonly MemoryStream pcm = new();
    private readonly string folder;
    private readonly int seconds;
    private bool completed;
    private int channels;
    private int rate;

    public GameAudioProbe(string? folder = null, int seconds = 10)
    {
        this.folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CouchSubs", "audio-probes");
        this.seconds = Math.Clamp(seconds, 1, 30);
    }

    public void Accept(GameAudioFrame frame)
    {
        if (frame.Channels is < 1 or > 2 || frame.SampleRate is < 8000 or > 48000 || frame.Pcm.Length % 2 != 0)
            return;
        byte[]? done = null;
        int doneChannels = 0, doneRate = 0;
        lock (gate)
        {
            if (completed) return;
            if (rate == 0) { rate = frame.SampleRate; channels = frame.Channels; }
            if (rate != frame.SampleRate || channels != frame.Channels) return;

            var limit = (long)rate * channels * 2 * seconds;
            var remaining = limit - pcm.Length;
            var toWrite = (int)Math.Min(remaining, frame.Pcm.Length);
            if (toWrite > 0) pcm.Write(frame.Pcm, 0, toWrite);
            if (pcm.Length < limit) return;
            completed = true;
            doneChannels = channels;
            doneRate = rate;
            done = pcm.ToArray();
        }
        var bytes = done;
        _ = Task.Run(() => SaveWave(bytes!, doneChannels, doneRate));
    }

    private void SaveWave(byte[] data, int channelCount, int sampleRate)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"ps5-ses-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.wav");
            File.WriteAllBytes(file, WaveBytes(data, channelCount, sampleRate));
            RemotePlayLog.Note($"PS5 oyun sesi test kaydı hazır: {file}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            RemotePlayLog.Note($"PS5 ses testi WAV kaydedilemedi: {error.Message}");
        }
    }

    public static byte[] WaveBytes(byte[] data, int channelCount, int sampleRate)
    {
        if (channelCount is < 1 or > 2 || sampleRate is < 8000 or > 48000 || data.Length > 10_000_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "PCM biçimi geçersiz.");
        using var buffer = new MemoryStream(44 + data.Length);
        using var writer = new BinaryWriter(buffer, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write((uint)(36 + data.Length));
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16u); // PCM fmt bloğu
        writer.Write((ushort)1); // PCM
        writer.Write((ushort)channelCount);
        writer.Write((uint)sampleRate);
        writer.Write((uint)(sampleRate * channelCount * 2));
        writer.Write((ushort)(channelCount * 2));
        writer.Write((ushort)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write((uint)data.Length);
        writer.Write(data);
        return buffer.ToArray();
    }
}
