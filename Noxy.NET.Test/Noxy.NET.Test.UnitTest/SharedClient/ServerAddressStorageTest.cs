namespace Noxy.NET.Test.SharedClient;

public class ServerAddressStorageTest
{
    private static readonly ClientKeys Keys = new("serverAddress", "serverAddressList", "refreshToken", "signInMethod");
    private readonly MemoryKeyValueStore _store = new();

    private ServerAddressStorage Storage => new(_store, Keys);

    // What an installed media player already holds.
    [Fact]
    public async Task SavedAddresses_AreReadFromTheOldKeys()
    {
        _store.Set("serverAddress", "https://b.example");
        _store.Set("serverAddressList", """["https://a.example","https://b.example"]""");

        Assert.Equal("https://b.example", await Storage.GetAddress());
        Assert.Equal(["https://a.example", "https://b.example"], await Storage.GetAddressList());
    }

    [Fact]
    public async Task TryAddress_IsNotSaved_UntilConfirmed()
    {
        ServerAddressStorage storage = Storage;
        await storage.TryAddress("https://a.example/");

        Assert.Equal("https://a.example", await storage.GetAddress());
        Assert.Empty(await storage.GetAddressList());

        await storage.ConfirmAddress();

        Assert.Equal(["https://a.example"], await storage.GetAddressList());
    }

    [Fact]
    public async Task ReplaceAddress_OntoAnotherSaved_Throws()
    {
        ServerAddressStorage storage = Storage;
        await storage.SetAddress("https://a.example");
        await storage.SetAddress("https://b.example");

        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.ReplaceAddress("https://a.example", "https://b.example"));
    }

    [Fact]
    public async Task UnreadableList_KeepsTheAddressInUse()
    {
        _store.Set("serverAddress", "https://a.example");
        _store.Set("serverAddressList", "not json");

        Assert.Equal(["https://a.example"], await Storage.GetAddressList());
    }
}
