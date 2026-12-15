namespace Noxy.NET.PoE2ItemFilter.Application.Exceptions;

// The server could not be asked, or said no. The message is for the user.
public class RemoteException(string message) : Exception(message);
