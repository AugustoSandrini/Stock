namespace Stock.Models;

public enum StockStatus
{
    InStock,
    LowStock,
    OutOfStock
}

public class Product
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Sku { get; set; } = "";
    public int Quantity { get; set; }
    public int MinQuantity { get; set; } = 10;
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public byte[]? Image { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public StockStatus Status =>
        Quantity <= 0 ? StockStatus.OutOfStock :
        Quantity <= MinQuantity ? StockStatus.LowStock :
        StockStatus.InStock;

    public decimal StockValue => Quantity * Price;

    public decimal Margin => Price <= 0 ? 0 : (Price - Cost) / Price;
}
