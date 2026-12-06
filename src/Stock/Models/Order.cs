namespace Stock.Models;

public class Order
{
    public long Id { get; set; }
    public string Customer { get; set; } = "";
    public string CustomerContact { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public decimal Discount { get; set; }
    public List<OrderItem> Items { get; set; } = new();

    // Preenchidos na listagem (sem carregar os itens completos)
    public int ItemCount { get; set; }
    public decimal ListTotal { get; set; }
    public string ItemsSummary { get; set; } = "";

    public string Code => $"#{Id:0000}";

    public decimal Subtotal => Items.Sum(i => i.Total);

    public decimal Total => Math.Max(0, Subtotal - Discount);
}

public class OrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductSku { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public decimal Total => Quantity * UnitPrice;
}
