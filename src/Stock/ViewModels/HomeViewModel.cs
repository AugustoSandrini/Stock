using System.Windows.Input;

namespace Stock.ViewModels;

public class HomeViewModel : PageViewModel
{
    public HomeViewModel(MainViewModel main) : base(main)
    {
        int products = main.Products.Count();
        int orders = main.Orders.Count();
        ProductsInfo = products == 1 ? "1 produto cadastrado" : $"{products} produtos cadastrados";
        OrdersInfo = orders == 1 ? "1 pedido registrado" : $"{orders} pedidos registrados";
        OpenProductsCommand = new RelayCommand(main.GoProducts);
        OpenOrdersCommand = new RelayCommand(main.GoOrders);
    }

    public override string? Section => null;
    public override Action? Back => null;

    public string ProductsInfo { get; }
    public string OrdersInfo { get; }
    public string Version => $"Stock v{typeof(HomeViewModel).Assembly.GetName().Version?.ToString(2)}";

    public ICommand OpenProductsCommand { get; }
    public ICommand OpenOrdersCommand { get; }
}
