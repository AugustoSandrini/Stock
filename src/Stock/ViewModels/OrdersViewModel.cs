using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Stock.Models;

namespace Stock.ViewModels;

public class OrdersViewModel : PageViewModel
{
    private readonly ObservableCollection<Order> _items = new();
    private string _search = "";

    public OrdersViewModel(MainViewModel main) : base(main)
    {
        Items = CollectionViewSource.GetDefaultView(_items);
        Items.Filter = Matches;
        NewCommand = new RelayCommand(() => Main.EditOrder(null));
        EditCommand = new RelayCommand(o => Main.EditOrder(((Order)o!).Id));
        DeleteCommand = new RelayCommand(async o => await DeleteAsync((Order)o!));
        Load();
    }

    public override string? Section => "Pedidos";
    public override Action? Back => Main.GoHome;

    public ICollectionView Items { get; }
    public ICommand NewCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }

    public string Search
    {
        get => _search;
        set
        {
            if (Set(ref _search, value))
            {
                Items.Refresh();
                OnPropertyChanged(nameof(IsFilteredEmpty));
            }
        }
    }

    public string Summary
    {
        get
        {
            var count = _items.Count == 1 ? "1 pedido" : $"{_items.Count} pedidos";
            return $"{count} · Total vendido: {_items.Sum(o => o.ListTotal):C}";
        }
    }

    public bool IsEmpty => _items.Count == 0;
    public bool IsFilteredEmpty => _items.Count > 0 && Items.IsEmpty;

    private bool Matches(object obj)
    {
        if (string.IsNullOrWhiteSpace(_search)) return true;
        var o = (Order)obj;
        var term = _search.Trim();
        return o.Customer.Contains(term, StringComparison.CurrentCultureIgnoreCase)
            || o.Code.Contains(term, StringComparison.CurrentCultureIgnoreCase)
            || o.ItemsSummary.Contains(term, StringComparison.CurrentCultureIgnoreCase);
    }

    private void Load()
    {
        _items.Clear();
        foreach (var o in Main.Orders.GetAll()) _items.Add(o);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsFilteredEmpty));
    }

    private async Task DeleteAsync(Order o)
    {
        bool ok = await Main.ConfirmAsync(
            "Excluir pedido?",
            $"O pedido {o.Code} de {o.Customer} será excluído e os itens voltarão para o estoque. Esta ação não pode ser desfeita.");
        if (!ok) return;

        Main.Orders.Delete(o.Id);
        Load();
        Main.ShowToast("Pedido excluído. Itens devolvidos ao estoque.");
    }
}
