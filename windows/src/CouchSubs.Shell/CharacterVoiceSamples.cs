// SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;
using CouchSubs.Core.Dubbing;

namespace CouchSubs.Shell;

/// <summary>
/// Oyundan alınan kısa WAV örneklerini bilgisayarda tutar. Kullanıcının özgün kaydı üzerine yazılmaz;
/// içerik özeti dosya adı olur. Ayarlarda yalnız bu güvenli dosya adı saklanır.
/// </summary>
public sealed class CharacterVoiceSamples
{
    public const long MaxSampleBytes = 15 * 1024 * 1024;
    private const long MinSampleBytes = 4096;

    public static CharacterVoiceSamples Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CouchSubs", "character-voices"));

    private readonly string directory;

    public CharacterVoiceSamples(string directory) => this.directory = directory;

    /// <summary>
    /// 4–15 saniyelik, tek konuşmacılı WAV önerilir. Giriş dosyası silinmez/değiştirilmez.
    /// RIFF/WAVE üst bilgisi ve boyut sınırı kontrol edilir; decoder tam doğrulamayı sentezde yapar.
    /// </summary>
    public string Import(string source)
    {
        if (!File.Exists(source)) throw new FileNotFoundException("Ses örneği bulunamadı.", source);
        var size = new FileInfo(source).Length;
        if (size is < MinSampleBytes or > MaxSampleBytes)
            throw new InvalidDataException("Ses örneği 4 KB–15 MB arasında WAV olmalı.");

        var data = File.ReadAllBytes(source);
        if (data.Length < 12 || !data.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            || !data.AsSpan(8, 4).SequenceEqual("WAVE"u8))
            throw new InvalidDataException("Geçerli bir RIFF/WAV ses kaydı seç.");

        var filename = Convert.ToHexStringLower(SHA256.HashData(data)) + ".wav";
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, filename);
        if (!File.Exists(target)) File.WriteAllBytes(target, data);
        return filename;
    }

    /// <summary>Ayarlardaki bozuk/dışarıdan girilmiş yollar diske erişemez: sadece SHA-256 dosya adı kabul edilir.</summary>
    public byte[]? Read(string filename)
    {
        if (!SafeFileName(filename)) return null;
        var path = Path.Combine(directory, filename);
        if (!File.Exists(path)) return null;
        var length = new FileInfo(path).Length;
        if (length is < MinSampleBytes or > MaxSampleBytes) return null;
        return File.ReadAllBytes(path);
    }

    public static bool SafeFileName(string? filename) => filename is { Length: 68 }
        && filename.EndsWith(".wav", StringComparison.Ordinal)
        && filename.AsSpan(0, 64).IndexOfAnyExcept("0123456789abcdef") < 0;
}
