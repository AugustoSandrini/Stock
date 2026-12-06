using Microsoft.Data.Sqlite;
using Stock.Models;

namespace Stock.Data;

/// <summary>Dados de exemplo (os mesmos do protótipo no Figma), inseridos só na primeira execução.</summary>
internal static class SeedData
{
    public static void Insert(SqliteConnection conn)
    {
        using var tx = conn.BeginTransaction();
        var created = DateTime.Now.AddDays(-30);

        var products = new[]
        {
            new Product { Name = "Caneca cerâmica 350ml",   Sku = "SKU-1001", Quantity = 48, Price = 39.90m,  Cost = 18.00m },
            new Product { Name = "Camiseta básica algodão M", Sku = "SKU-1002", Quantity = 6,  Price = 59.90m,  Cost = 24.50m },
            new Product { Name = "Fone Bluetooth X200",     Sku = "SKU-1003", Quantity = 22, Price = 149.90m, Cost = 82.00m },
            new Product { Name = "Carregador USB-C 20W",    Sku = "SKU-1004", Quantity = 0,  Price = 79.90m,  Cost = 35.00m },
            new Product { Name = "Garrafa térmica 500ml",   Sku = "SKU-1005", Quantity = 31, Price = 89.90m,  Cost = 41.00m },
            new Product { Name = "Mochila para notebook 15\"", Sku = "SKU-1006", Quantity = 4, Price = 219.90m, Cost = 120.00m },
            new Product { Name = "Cabo HDMI 2m",            Sku = "SKU-1007", Quantity = 57, Price = 34.90m,  Cost = 12.00m },
        };
        foreach (var p in products)
        {
            p.CreatedAt = created;
            ProductRepository.Save(conn, tx, p);
        }

        OrderItem Item(int index, int qty) => new()
        {
            ProductId = products[index].Id,
            ProductName = products[index].Name,
            ProductSku = products[index].Sku,
            Quantity = qty,
            UnitPrice = products[index].Price
        };

        var today = DateTime.Today;
        var orders = new[]
        {
            new Order { Customer = "Ana Souza",     CustomerContact = "(11) 98765-4321", Date = today.AddDays(-12).AddHours(10), Items = { Item(0, 2), Item(6, 1) } },
            new Order { Customer = "Bruno Lima",    CustomerContact = "bruno.lima@email.com", Date = today.AddDays(-9).AddHours(15), Items = { Item(2, 1) } },
            new Order { Customer = "Carla Mendes",  CustomerContact = "(21) 99876-1234", Date = today.AddDays(-7).AddHours(11), Items = { Item(4, 2), Item(0, 1) } },
            new Order { Customer = "Diego Rocha",   CustomerContact = "(31) 98888-7777", Date = today.AddDays(-4).AddHours(9),  Items = { Item(5, 1), Item(6, 2) } },
            new Order { Customer = "Elisa Martins", CustomerContact = "elisa@email.com", Date = today.AddDays(-2).AddHours(16), Items = { Item(1, 3) } },
            new Order { Customer = "Felipe Costa",  CustomerContact = "(41) 97777-6666", Date = today.AddDays(-1).AddHours(14), Items = { Item(2, 1), Item(0, 2), Item(6, 1) } },
        };
        foreach (var o in orders)
            OrderRepository.InsertWithoutStock(conn, tx, o);

        tx.Commit();
    }
}
