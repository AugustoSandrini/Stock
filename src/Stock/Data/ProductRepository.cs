using System.Globalization;
using Microsoft.Data.Sqlite;
using Stock.Models;

namespace Stock.Data;

public class ProductRepository
{
    internal static string Dec(decimal value) => value.ToString(CultureInfo.InvariantCulture);
    internal static decimal Dec(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private const string Columns = "id, name, sku, quantity, min_quantity, price, cost, image, created_at";

    private static Product Read(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Name = r.GetString(1),
        Sku = r.GetString(2),
        Quantity = r.GetInt32(3),
        MinQuantity = r.GetInt32(4),
        Price = Dec(r.GetString(5)),
        Cost = Dec(r.GetString(6)),
        Image = r.IsDBNull(7) ? null : (byte[])r[7],
        CreatedAt = DateTime.Parse(r.GetString(8), CultureInfo.InvariantCulture)
    };

    public List<Product> GetAll()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {Columns} FROM products ORDER BY id";
        using var r = cmd.ExecuteReader();
        var list = new List<Product>();
        while (r.Read()) list.Add(Read(r));
        return list;
    }

    public Product? GetById(long id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {Columns} FROM products WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Read(r) : null;
    }

    public int Count()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM products";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public bool SkuExists(string sku, long ignoreId = 0)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM products WHERE sku = $sku COLLATE NOCASE AND id <> $id";
        cmd.Parameters.AddWithValue("$sku", sku.Trim());
        cmd.Parameters.AddWithValue("$id", ignoreId);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    /// <summary>Sugere o prÃ³ximo SKU no padrÃ£o SKU-1001, SKU-1002...</summary>
    public string NextSku()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT sku FROM products WHERE sku LIKE 'SKU-%'";
        using var r = cmd.ExecuteReader();
        int max = 1000;
        while (r.Read())
        {
            var s = r.GetString(0);
            if (int.TryParse(s.AsSpan(4), out var n) && n > max) max = n;
        }
        return $"SKU-{max + 1}";
    }

    public void Save(Product p)
    {
        using var conn = Database.Open();
        Save(conn, null, p);
    }

    internal static void Save(SqliteConnection conn, SqliteTransaction? tx, Product p)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        if (p.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO products (name, sku, quantity, min_quantity, price, cost, image, created_at)
                VALUES ($name, $sku, $qty, $min, $price, $cost, $image, $created);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$created", p.CreatedAt.ToString("o", CultureInfo.InvariantCulture));
        }
        else
        {
            cmd.CommandText = """
                UPDATE products SET name = $name, sku = $sku, quantity = $qty,
                       min_quantity = $min, price = $price, cost = $cost, image = $image
                WHERE id = $id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", p.Id);
        }
        cmd.Parameters.AddWithValue("$name", p.Name.Trim());
        cmd.Parameters.AddWithValue("$sku", p.Sku.Trim());
        cmd.Parameters.AddWithValue("$qty", p.Quantity);
        cmd.Parameters.AddWithValue("$min", p.MinQuantity);
        cmd.Parameters.AddWithValue("$price", Dec(p.Price));
        cmd.Parameters.AddWithValue("$cost", Dec(p.Cost));
        cmd.Parameters.Add("$image", SqliteType.Blob).Value = (object?)p.Image ?? DBNull.Value;
        p.Id = Convert.ToInt64(cmd.ExecuteScalar());
    }

    public void Delete(long id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM products WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
