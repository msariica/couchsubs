// SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Xunit;

namespace CouchSubs.Shell.Tests;

public class CharacterVoiceSamplesTests
{
    [Fact]
    public void OnlySha256FilenamesCanBeRead()
    {
        Assert.False(CharacterVoiceSamples.SafeFileName("../../settings.json"));
        Assert.False(CharacterVoiceSamples.SafeFileName("jason.wav"));
        Assert.False(CharacterVoiceSamples.SafeFileName(new string('Z', 64) + ".wav"));
        Assert.True(CharacterVoiceSamples.SafeFileName(new string('a', 64) + ".wav"));
    }

    [Fact]
    public void ImportCopiesWavWithoutModifyingUserFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "couchsubs-voice-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "original.wav");
            var bytes = new byte[10_000];
            Encoding.ASCII.GetBytes("RIFF").CopyTo(bytes, 0);
            Encoding.ASCII.GetBytes("WAVE").CopyTo(bytes, 8);
            File.WriteAllBytes(source, bytes);
            var store = new CharacterVoiceSamples(Path.Combine(directory, "imported"));
            var name = store.Import(source);
            Assert.True(CharacterVoiceSamples.SafeFileName(name));
            Assert.Equal(bytes, store.Read(name));
            Assert.Equal(bytes, File.ReadAllBytes(source));
            Assert.Null(store.Read("../original.wav"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
