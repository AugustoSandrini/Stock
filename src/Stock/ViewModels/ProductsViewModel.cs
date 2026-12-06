using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Stock.Models;

namespace Stock.ViewModels;

public class ProductsViewModel : PageViewModel
{
    private readonly ObservableCollection<Product> _items = new();
    private string _search = "";

    public ProductsViewModel(MainViewModel main) : base(main)
    {
        Items = CollectionViewSource.GetDefaultView(_items);
        Items.Filter = Matches;
        NewCommand = new RelayCommand(() => Main.EditProduct(null));
        EditCommand = new RelayCommand(p => Main.EditProduct(((Product)p!).Id));
        DeleteCommand = new RelayCommand(async p => await DeleteAsync((Product)p!));
        Load();
    }

    public override string? Section => "Estoque";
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
            var count = _items.Count == 1 ? "1 produto" : $"{_items.Count} produtos";
            return $"{count} · Valor em estoque: {_items.Sum(p => p.StockValue):C}";
        }
    }

    public bool IsEmpty => _items.Count == 0;
    public bool IsFilteredEmpty => _items.Count > 0 && Items.IsEmpty;

    private bool Matches(object o)
    {
        if (string.IsNullOrWhiteSpace(_search)) return true;
        var p = (Product)o;
        var term = _search.Trim();
        return p.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
            || p.Sku.Contains(term, StringComparison.CurrentCultureIgnoreCase);
    }

    private void Load()
    {
        _items.Clear();
        foreach (var p in Main.Products.GetAll()) _items.Add(p);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsFilteredEmpty));
    }

    private async Task DeleteAsync(Product p)
    {
        bool ok = await Main.ConfirmAsync(
            "Excluir produto?",
            $"O produto \"{p.Name}\" será removido permanentemente do estoque. Esta ação não pode ser desfeita.");
        if (!ok) return;

        Main.Products.Delete(p.Id);
        Load();
        Main.ShowToast("Produto excluído.");
    }
}
