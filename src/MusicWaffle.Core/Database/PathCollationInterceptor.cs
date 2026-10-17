using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MusicWaffle.Core.Database;

/// <summary>
/// SQLite's built-in NOCASE folds only A-Z, so paths with Cyrillic, Greek, accented letters, etc.
/// would be treated as case-sensitive. This registers a Unicode-aware collation on every connection EF opens.
/// Collations exist per connection, not in the database file, so they must be registered on each open.
/// </summary>
internal sealed class PathCollationInterceptor : DbConnectionInterceptor
{
    public const string Name = "ALT_NOCASE";
    
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (connection is SqliteConnection sqlite)
        {
            sqlite.CreateCollation(Name, (x, y) => string.Compare(x, y, StringComparison.OrdinalIgnoreCase));
        }
    }
}