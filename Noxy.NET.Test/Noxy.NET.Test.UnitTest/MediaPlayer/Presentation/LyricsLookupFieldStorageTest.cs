using Microsoft.Extensions.Logging.Abstractions;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsLookupFieldStorageTest
{
    private readonly FakeDevicePreferenceStorage _storageDevicePreference = new();
    private readonly LyricsLookupFieldStorage _storage;

    public LyricsLookupFieldStorageTest()
    {
        _storage = new(_storageDevicePreference, NullLogger<LyricsLookupFieldStorage>.Instance);
    }

    [Fact]
    public async Task Load_GivesTheDefault_WhenNothingIsStored()
    {
        Assert.Equal(LyricsLookupFields.Default, await _storage.Load());
    }

    [Fact]
    public async Task Load_GivesWhatWasSaved()
    {
        await _storage.Save(new(false, true, false));

        Assert.Equal(new LyricsLookupFields(false, true, false), await _storage.Load());
    }

    [Fact]
    public async Task LoadAndSave_DoNotThrow_WhenTheStoreCannotBeReached()
    {
        _storageDevicePreference.Failure = new IOException();

        await _storage.Save(new(false, true, false));

        Assert.Equal(LyricsLookupFields.Default, await _storage.Load());
    }
}
