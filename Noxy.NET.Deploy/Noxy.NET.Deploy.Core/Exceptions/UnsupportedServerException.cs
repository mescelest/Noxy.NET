namespace Noxy.NET.Deploy.Exceptions;

// The server cannot run the API the way the tool sets it up.
public class UnsupportedServerException(string message) : Exception(message);
