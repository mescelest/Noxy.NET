namespace Noxy.NET.IdleGame.Contract;

// The server could not be asked, or said no. The message is for the user.
public class RemoteException(string message, bool isUnreachable) : Exception(message)
{
    public bool IsUnreachable => isUnreachable;
}
