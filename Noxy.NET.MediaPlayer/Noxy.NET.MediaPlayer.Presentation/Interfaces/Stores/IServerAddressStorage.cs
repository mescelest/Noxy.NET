namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

public interface IServerAddressStorage
{
    // The address in use, or the saved addresses, changed.
    event Action? Changed;

    // The address of the API that is in use, or null when none is chosen.
    Task<string?> GetAddress();

    // Saves the address normalized (an absolute http or https address without a trailing slash) when it is new, and makes it the one in use. Throws ArgumentException for anything else.
    Task SetAddress(string address);

    // Stops using the address in use. The saved addresses stay.
    Task ClearAddress();

    // Every saved address, in the order they were added.
    Task<List<string>> GetAddressList();

    // Replaces a saved address in place, and follows it when it is the one in use. Throws ArgumentException when the new address is invalid, and InvalidOperationException when the saved address is unknown or another saved address already has the new one. The message of an InvalidOperationException is shown to the user.
    Task ReplaceAddress(string oldAddress, string newAddress);

    // Removes a saved address, and stops using it when it was the one in use.
    Task RemoveAddress(string address);

    // Makes an address the one in use without saving it, so a sign-in can be tried on it; the address is normalised as SetAddress does, and an invalid one throws ArgumentException. An address that is already saved is switched to as SetAddress does. A trying address is not in GetAddressList, and is dropped by every other change of the address and by an app start.
    Task TryAddress(string address);

    // Saves the trying address and keeps it in use, once a sign-in or sign-up on it has succeeded. Does nothing when no address is trying.
    Task ConfirmAddress();
}
