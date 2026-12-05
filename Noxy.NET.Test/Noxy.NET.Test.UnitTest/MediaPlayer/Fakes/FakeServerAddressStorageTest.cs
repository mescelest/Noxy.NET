namespace Noxy.NET.Test.MediaPlayer.Fakes;

// The fake carries the contract of IServerAddressStorage for the other tests, and the App's implementation mirrors it, so the contract of the trying address is pinned here.
public class FakeServerAddressStorageTest
{
    private readonly FakeServerAddressStorage _storage = new("https://saved.example");

    [Fact]
    public async Task TryAddress_NewAddress_IsInUseButNotListed()
    {
        await _storage.TryAddress("https://new.example/");

        Assert.Equal("https://new.example", await _storage.GetAddress());
        Assert.Equal(["https://saved.example"], await _storage.GetAddressList());
    }

    [Fact]
    public async Task TryAddress_SavedAddress_IsInUseWithNothingTrying()
    {
        await _storage.TryAddress("https://saved.example/");
        await _storage.ConfirmAddress();

        Assert.Equal("https://saved.example", await _storage.GetAddress());
        Assert.Equal(["https://saved.example"], await _storage.GetAddressList());
    }

    [Fact]
    public async Task ConfirmAddress_AfterTry_AddsToListAndKeepsInUse()
    {
        await _storage.TryAddress("https://new.example");
        await _storage.ConfirmAddress();

        Assert.Equal("https://new.example", await _storage.GetAddress());
        Assert.Equal(["https://saved.example", "https://new.example"], await _storage.GetAddressList());
    }

    [Fact]
    public async Task ConfirmAddress_NothingTrying_DoesNothing()
    {
        int changed = 0;
        _storage.Changed += () => changed++;

        await _storage.ConfirmAddress();

        Assert.Equal(0, changed);
        Assert.Equal(["https://saved.example"], await _storage.GetAddressList());
    }

    [Fact]
    public async Task TryAddress_Invalid_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.TryAddress("not an address"));

        Assert.Equal("https://saved.example", await _storage.GetAddress());
    }

    [Fact]
    public async Task SetAddress_AfterTry_DropsTrying()
    {
        await _storage.TryAddress("https://new.example");
        await _storage.SetAddress("https://saved.example");
        await _storage.ConfirmAddress();

        Assert.Equal("https://saved.example", await _storage.GetAddress());
        Assert.Equal(["https://saved.example"], await _storage.GetAddressList());
    }

    [Fact]
    public async Task ClearAddress_AfterTry_LeavesNoAddressInUse()
    {
        await _storage.TryAddress("https://new.example");
        await _storage.ClearAddress();
        await _storage.ConfirmAddress();

        Assert.Null(await _storage.GetAddress());
        Assert.Equal(["https://saved.example"], await _storage.GetAddressList());
    }
}
