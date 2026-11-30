namespace Noxy.NET.MediaPlayer.Domain.Exceptions;

// A save refers to something that was deleted (or changed) by another request in the meantime. Doing the work again, with a fresh look at the database, finds how things stand now.
public class ItemChangedException(Exception? innerException = null) : Exception("An item this change depends on was deleted or changed by someone else.", innerException);
