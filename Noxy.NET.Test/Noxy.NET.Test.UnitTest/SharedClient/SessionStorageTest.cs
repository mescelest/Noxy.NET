namespace Noxy.NET.Test.SharedClient;

public class SessionStorageTest
{
    private static readonly ClientKeys Keys = new("serverAddress", "serverAddressList", "refreshToken", "signInMethod");
    private readonly MemorySecretStore _store = new();

    private SessionStorage Storage => new(_store, Keys);

    [Fact]
    public async Task UnreadableSecret_IsRemovedAndReadsAsNone()
    {
        _store.ValueMap["refreshToken"] = "old";
        _store.IsUnreadable = true;

        Assert.Null(await Storage.GetRefreshToken());
        Assert.Empty(_store.ValueMap);
    }

    [Fact]
    public async Task UndefinedSignInMethod_IsNull()
    {
        _store.ValueMap["signInMethod"] = "7";

        Assert.Null(await Storage.GetSignInMethod());
    }
}
