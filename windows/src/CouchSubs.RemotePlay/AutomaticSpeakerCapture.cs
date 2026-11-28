// SPDX-License-Identifier: AGPL-3.0-only

using System.Buffers.Binary;
using System.Diagnostics;
using System.Threading.Channels;

namespace CouchSubs.RemotePlay;

/// <summary>
/// Deneysel, yerel otomatik konuşmacı izleme. PS5'in PCM paketleri yalnız sınırlı bir kuyruğa
/// konur; CPU üzerinde çalışan Python işleyicisi VAD/konuşmacı izi çıkarır. Oyun ağ iş parçacığı
/// hiçbir zaman Python'u veya diski beklemez. Oyun sesinin tamamı kaydedilmez; yalnız yeterli
/// konuşma bulunduğunda kısa örnekler kullanıcının yerel klasörüne yazılır.
/// </summary>
public sealed class AutomaticSpeakerCapture : IDisposable
{
    private const int MaxQueuedFrames = 64;
    private readonly Channel<GameAudioFrame> frames = Channel.CreateBounded<GameAudioFrame>(
        new BoundedChannelOptions(MaxQueuedFrames)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropOldest,
        });
    private readonly Process? worker;
    private readonly Task? writeTask;
    private bool disposed;

    public bool IsReady => worker is not null;

    public AutomaticSpeakerCapture(string? applicationDirectory = null, string? voiceDirectory = null)
    {
        var root = applicationDirectory ?? AppContext.BaseDirectory;
        var python = Path.Combine(root, "ct2", "python.exe");
        var script = Path.Combine(root, "ct2", "auto_speakers.py");
        var models = Path.Combine(root, "speaker-models");
        var vad = Path.Combine(models, "silero_vad.onnx");
        var embedding = Path.Combine(models, "3dspeaker_speech_campplus_sv_zh_en_16k-common_advanced.onnx");
        if (!File.Exists(python) || !File.Exists(script) || !File.Exists(vad) || !File.Exists(embedding))
        {
            RemotePlayLog.Note("Otomatik konuşmacı tanıma için Python veya model dosyası eksik; "
                + "ses kaydı kapalı. Güncel couchsubs-windows paketini kullanın.");
            frames.Writer.TryComplete();
            return;
        }

        var folder = voiceDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CouchSubs", "character-voices");
        var start = new ProcessStartInfo(python)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = root,
        };
        start.ArgumentList.Add("-u");
        start.ArgumentList.Add(script);
        start.ArgumentList.Add("--vad");
        start.ArgumentList.Add(vad);
        start.ArgumentList.Add("--embedding");
        start.ArgumentList.Add(embedding);
        start.ArgumentList.Add("--voices");
        start.ArgumentList.Add(folder);

        try
        {
            worker = Process.Start(start) ?? throw new InvalidOperationException("Python işleyicisi başlatılamadı.");
            writeTask = Task.Run(() => WriteFramesAsync(worker));
            _ = Task.Run(() => ReadLinesAsync(worker.StandardOutput, "Konuşmacı"));
            _ = Task.Run(() => ReadLinesAsync(worker.StandardError, "Konuşmacı hatası"));
            RemotePlayLog.Note("PS5 otomatik konuşmacı tanıma açıldı (yerel, CPU). Sesleri manuel seçmeniz gerekmiyor.");
        }
        catch (Exception error) when (error is IOException or System.ComponentModel.Win32Exception
            or InvalidOperationException or UnauthorizedAccessException)
        {
            frames.Writer.TryComplete();
            RemotePlayLog.Note($"Otomatik konuşmacı işleyicisi açılamadı: {error.Message}");
        }
    }

    /// <summary>Gerçek zamanlı ses geri çağrısından; asla bloke olmaz.</summary>
    public void Accept(GameAudioFrame frame)
    {
        if (worker is null || Volatile.Read(ref disposed)) return;
        if (frame.Channels is < 1 or > 2 || frame.SampleRate is < 8000 or > 48000
            || frame.Pcm.Length is < 2 or > 32768 || frame.Pcm.Length % (frame.Channels * 2) != 0)
            return;
        frames.Writer.TryWrite(frame);
    }

    private async Task WriteFramesAsync(Process process)
    {
        try
        {
            var input = process.StandardInput.BaseStream;
            var header = new byte[12];
            await foreach (var frame in frames.Reader.ReadAllAsync())
            {
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(0, 4), (uint)frame.Pcm.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4, 4), (uint)frame.Channels);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8, 4), (uint)frame.SampleRate);
                await input.WriteAsync(header);
                await input.WriteAsync(frame.Pcm);
                await input.FlushAsync();
            }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
            if (!Volatile.Read(ref disposed)) RemotePlayLog.Note($"Konuşmacı ses hattı kapandı: {error.Message}");
        }
    }

    private static async Task ReadLinesAsync(StreamReader reader, string heading)
    {
        try
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                if (line.Length > 512) line = line[..512];
                RemotePlayLog.Note($"{heading}: {line}");
            }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
            RemotePlayLog.Note($"{heading} günlüğü durdu: {error.Message}");
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        Volatile.Write(ref disposed, true);
        frames.Writer.TryComplete();
        if (worker is null) return;
        try
        {
            if (!worker.HasExited) worker.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
        // Okuma/yazma görevleri işlemin kapanmasıyla tamamlanır; UI'da beklenmez.
        _ = writeTask;
        worker.Dispose();
    }
}
