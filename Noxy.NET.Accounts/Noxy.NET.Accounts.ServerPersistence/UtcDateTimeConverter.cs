using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Noxy.NET.Accounts.ServerPersistence;

// SQLite forgets that a time is UTC, and a client would then read it as its own local time.
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(x => x, x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
