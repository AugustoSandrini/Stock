using System.IO;
using Microsoft.Data.Sqlite;

namespace Stock.Data;

/// <summary>
/// Banco SQLite local. O arquivo fica em %LOCALAPPDATA%\Stock\stock.db,
/// então o app funciona em qualquer pasta (inclusive pendrive) sem precisar de permissão de administrador.
/// </summary>
public static class Database
{
    /// <summary>Pasta dos dados. Pode ser trocada pela variável de ambiente STOCK_DATA_DIR (útil para testes).</summary>
    public static string FolderPath { get; } =
        Environment.GetEnvironmentVariable("STOCK_DATA_DIR") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Stock");

    public static string FilePath { get; } = Path.Combine(FolderPath, "stock.db");

    private static string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = FilePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        ForeignKeys = true
    }.ToString();

    public static SqliteConnection Open()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        return conn;
    }

    public static void Initialize()
    {
        Directory.CreateDirectory(FolderPath);
        bool isNew = !File.Exists(FilePath);

        using var conn = Open();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                PRAGMA journal_mode = WAL;

                CREATE TABLE IF NOT EXISTS products (
                    id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    name         TEXT    NOT NULL,
                    sku          TEXT    NOT NULL UNIQUE COLLATE NOCASE,
                    quantity     INTEGER NOT NULL DEFAULT 0 CHECK (quantity >= 0),
                    min_quantity INTEGER NOT NULL DEFAULT 10 CHECK (min_quantity >= 0),
                    price        TEXT    NOT NULL DEFAULT '0',
                    cost         TEXT    NOT NULL DEFAULT '0',
                    image        BLOB,
                    created_at   TEXT    NOT NULL
                );

                CREATE TABLE IF NOT EXISTS orders (
                    id               INTEGER PRIMARY KEY AUTOINCREMENT,
                    customer         TEXT    NOT NULL,
                    customer_contact TEXT    NOT NULL DEFAULT '',
                    date             TEXT    NOT NULL,
                    discount         TEXT    NOT NULL DEFAULT '0'
                );

                CREATE TABLE IF NOT EXISTS order_items (
                    id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    order_id     INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
                    product_id   INTEGER NOT NULL,
                    product_name TEXT    NOT NULL,
                    product_sku  TEXT    NOT NULL,
                    quantity     INTEGER NOT NULL CHECK (quantity > 0),
                    unit_price   TEXT    NOT NULL
                );

                CREATE INDEX IF NOT EXISTS ix_order_items_order ON order_items(order_id);
                """;
            cmd.ExecuteNonQuery();
        }

        if (isNew)
            SeedData.Insert(conn);
    }
}
