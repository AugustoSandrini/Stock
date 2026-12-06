using System.Globalization;
using Microsoft.Data.Sqlite;
using Stock.Models;
using static Stock.Data.ProductRepository;

namespace Stock.Data;

/// <summary>
/// Pedidos. Regra de estoque: salvar um pedido retira do estoque a quantidade de cada item;
/// editar devolve a versão antiga e retira a nova; excluir devolve tudo. Sempre dentro de uma transação.
/// </summary>
public class OrderRepository
{
    // Separadores usados no GROUP_CONCAT (char(30) e char(31) do SQLite)
    private const char RecordSep = (char)30;
    private const char FieldSep = (char)31;

    public List<Order> GetAll()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT o.id, o.customer, o.customer_contact, o.date, o.discount,
                   COALESCE(SUM(i.quantity), 0),
                   GROUP_CONCAT(i.quantity || char(31) || i.unit_price || char(31) || i.product_name, char(30))
            FROM orders o
            LEFT JOIN order_items i ON i.order_id = o.id
            GROUP BY o.id
            ORDER BY o.date DESC, o.id DESC
            """;
        using var r = cmd.ExecuteReader();
        var list = new List<Order>();
        while (r.Read())
        {
            var o = ReadOrder(r);
            o.ItemCount = r.GetInt32(5);
            decimal subtotal = 0;
            var names = new List<string>();
            if (!r.IsDBNull(6))
            {
                foreach (var line in r.GetString(6).Split(RecordSep, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split(FieldSep);
                    int qty = int.Parse(parts[0], CultureInfo.InvariantCulture);
                    subtotal += qty * Dec(parts[1]);
                    names.Add($"{qty}x {parts[2]}");
                }
            }
            o.ItemsSummary = string.Join(", ", names);
            o.ListTotal = Math.Max(0, subtotal - o.Discount);
            list.Add(o);
        }
        return list;
    }

    public int Count()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM orders";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public Order? GetById(long id)
    {
        using var conn = Database.Open();
        Order? order;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT id, customer, customer_contact, date, discount FROM orders WHERE id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            order = r.Read() ? ReadOrder(r) : null;
        }
        if (order is null) return null;

        order.Items = ReadItems(conn, null, id);
        order.ItemCount = order.Items.Sum(i => i.Quantity);
        order.ListTotal = order.Total;
        return order;
    }

    private static Order ReadOrder(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Customer = r.GetString(1),
        CustomerContact = r.GetString(2),
        Date = DateTime.Parse(r.GetString(3), CultureInfo.InvariantCulture),
        Discount = Dec(r.GetString(4))
    };

    private static List<OrderItem> ReadItems(SqliteConnection conn, SqliteTransaction? tx, long orderId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT id, order_id, product_id, product_name, product_sku, quantity, unit_price
            FROM order_items WHERE order_id = $id ORDER BY id
            """;
        cmd.Parameters.AddWithValue("$id", orderId);
        using var r = cmd.ExecuteReader();
        var items = new List<OrderItem>();
        while (r.Read())
        {
            items.Add(new OrderItem
            {
                Id = r.GetInt64(0),
                OrderId = r.GetInt64(1),
                ProductId = r.GetInt64(2),
                ProductName = r.GetString(3),
                ProductSku = r.GetString(4),
                Quantity = r.GetInt32(5),
                UnitPrice = Dec(r.GetString(6))
            });
        }
        return items;
    }

    /// <summary>sign = +1 devolve ao estoque; sign = -1 retira do estoque.</summary>
    private static void AdjustStock(SqliteConnection conn, SqliteTransaction tx, IEnumerable<OrderItem> items, int sign)
    {
        foreach (var group in items.GroupBy(i => i.ProductId))
        {
            int delta = sign * group.Sum(i => i.Quantity);
            string name;
            int current;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT name, quantity FROM products WHERE id = $id";
                cmd.Parameters.AddWithValue("$id", group.Key);
                using var r = cmd.ExecuteReader();
                if (!r.Read())
                {
                    // Produto excluído do cadastro: ao devolver, ignora; ao retirar, é erro.
                    if (delta >= 0) continue;
                    throw new InvalidOperationException(
                        $"O produto \"{group.First().ProductName}\" foi excluído do estoque. Remova-o do pedido.");
                }
                name = r.GetString(0);
                current = r.GetInt32(1);
            }

            if (current + delta < 0)
                throw new InvalidOperationException(
                    $"Estoque insuficiente para \"{name}\": disponível {current} un., solicitado {-delta} un.");

            using var upd = conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE products SET quantity = quantity + $d WHERE id = $id";
            upd.Parameters.AddWithValue("$d", delta);
            upd.Parameters.AddWithValue("$id", group.Key);
            upd.ExecuteNonQuery();
        }
    }

    private static void InsertItems(SqliteConnection conn, SqliteTransaction tx, Order order)
    {
        foreach (var item in order.Items)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO order_items (order_id, product_id, product_name, product_sku, quantity, unit_price)
                VALUES ($order, $product, $name, $sku, $qty, $price);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$order", order.Id);
            cmd.Parameters.AddWithValue("$product", item.ProductId);
            cmd.Parameters.AddWithValue("$name", item.ProductName);
            cmd.Parameters.AddWithValue("$sku", item.ProductSku);
            cmd.Parameters.AddWithValue("$qty", item.Quantity);
            cmd.Parameters.AddWithValue("$price", Dec(item.UnitPrice));
            item.Id = Convert.ToInt64(cmd.ExecuteScalar());
            item.OrderId = order.Id;
        }
    }

    private static void WriteOrder(SqliteConnection conn, SqliteTransaction tx, Order order)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        if (order.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO orders (customer, customer_contact, date, discount)
                VALUES ($customer, $contact, $date, $discount);
                SELECT last_insert_rowid();
                """;
        }
        else
        {
            cmd.CommandText = """
                UPDATE orders SET customer = $customer, customer_contact = $contact, date = $date, discount = $discount
                WHERE id = $id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", order.Id);
        }
        cmd.Parameters.AddWithValue("$customer", order.Customer.Trim());
        cmd.Parameters.AddWithValue("$contact", order.CustomerContact.Trim());
        cmd.Parameters.AddWithValue("$date", order.Date.ToString("o", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$discount", Dec(order.Discount));
        order.Id = Convert.ToInt64(cmd.ExecuteScalar());
    }

    public void Save(Order order)
    {
        if (order.Items.Count == 0)
            throw new InvalidOperationException("Adicione pelo menos um produto ao pedido.");

        using var conn = Database.Open();
        using var tx = conn.BeginTransaction();

        if (order.Id != 0)
        {
            // Devolve o estoque da versão anterior antes de aplicar a nova.
            AdjustStock(conn, tx, ReadItems(conn, tx, order.Id), +1);
            using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM order_items WHERE order_id = $id";
            del.Parameters.AddWithValue("$id", order.Id);
            del.ExecuteNonQuery();
        }

        WriteOrder(conn, tx, order);
        InsertItems(conn, tx, order);
        AdjustStock(conn, tx, order.Items, -1);
        tx.Commit();
    }

    /// <summary>Exclui o pedido e devolve os itens ao estoque.</summary>
    public void Delete(long orderId)
    {
        using var conn = Database.Open();
        using var tx = conn.BeginTransaction();
        AdjustStock(conn, tx, ReadItems(conn, tx, orderId), +1);

        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "DELETE FROM orders WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", orderId);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    /// <summary>Insere um pedido sem mexer no estoque (usado só pelos dados de exemplo).</summary>
    internal static void InsertWithoutStock(SqliteConnection conn, SqliteTransaction tx, Order order)
    {
        WriteOrder(conn, tx, order);
        InsertItems(conn, tx, order);
    }
}
