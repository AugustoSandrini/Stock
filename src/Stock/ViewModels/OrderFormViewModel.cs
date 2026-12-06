using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Stock.Models;

namespace Stock.ViewModels;

public class OrderFormViewModel : PageViewModel
{
    private readonly Order _order;
    private readonly List<Product> _products;
    private readonly Dictionary<long, int> _alreadyReserved; // quantidades já retiradas do estoque por este pedido
    private string _customer = "", _contact = "", _discount = "", _productSearch = "";
    private string? _customerError, _discountError, _itemsError;
    private bool _isSuggestionsOpen;

    public OrderFormViewModel(MainViewModel main, long? orderId) : base(main)
    {
        _order = orderId is long id
            ? main.Orders.GetById(id) ?? throw new InvalidOperationException("Pedido não encontrado.")
            : new Order();
        IsNew = _order.Id == 0;
        _products = main.Products.GetAll();
        _alreadyReserved = _order.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        _customer = _order.Customer;
        _contact = _order.CustomerContact;
        _discount = _order.Discount > 0 ? Parsing.Money(_order.Discount) : "";

        Items.CollectionChanged += OnItemsChanged;
        foreach (var item in _order.Items)
        {
            var product = _products.FirstOrDefault(p => p.Id == item.ProductId);
            Items.Add(new OrderLineViewModel(this, item.ProductId, item.ProductName, item.ProductSku,
                item.UnitPrice, product?.Image, item.Quantity, Available(item.ProductId)));
        }

        AddProductCommand = new RelayCommand(p => AddProduct(p as ProductOption ?? Suggestions.FirstOrDefault(s => s.CanAdd)));
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(Main.GoOrders);
        UpdateSuggestions();
    }

    public override string? Section => IsNew ? "Pedidos / Novo pedido" : "Pedidos / Editar pedido";
    public override Action? Back => Main.GoOrders;

    public bool IsNew { get; }
    public string Title => IsNew ? "Novo pedido" : $"Pedido {_order.Code}";
    public string Subtitle => IsNew
        ? "Informe o cliente e adicione os produtos do pedido"
        : $"Criado em {_order.Date:dd/MM/yyyy 'às' HH:mm}";
    public string SaveText => IsNew ? "Criar pedido" : "Salvar alterações";

    public ObservableCollection<OrderLineViewModel> Items { get; } = new();
    public ObservableCollection<ProductOption> Suggestions { get; } = new();

    public ICommand AddProductCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    // ---------- Cliente ----------
    public string Customer { get => _customer; set { if (Set(ref _customer, value)) CustomerError = null; } }
    public string Contact { get => _contact; set => Set(ref _contact, value); }
    public string? CustomerError { get => _customerError; set => Set(ref _customerError, value); }

    // ---------- Busca de produtos ----------
    public string ProductSearch
    {
        get => _productSearch;
        set
        {
            if (Set(ref _productSearch, value))
            {
                UpdateSuggestions();
                IsSuggestionsOpen = true;
            }
        }
    }

    public bool IsSuggestionsOpen
    {
        get => _isSuggestionsOpen;
        set => Set(ref _isSuggestionsOpen, value);
    }

    public bool HasNoSuggestions => Suggestions.Count == 0;

    /// <summary>Quanto ainda dá para colocar no pedido (estoque atual + o que este pedido já tinha reservado).</summary>
    internal int Available(long productId)
    {
        var stock = _products.FirstOrDefault(p => p.Id == productId)?.Quantity ?? 0;
        return stock + _alreadyReserved.GetValueOrDefault(productId);
    }

    private void UpdateSuggestions()
    {
        var term = _productSearch.Trim();
        Suggestions.Clear();
        foreach (var p in _products
                     .Where(p => term.Length == 0
                                 || p.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                                 || p.Sku.Contains(term, StringComparison.CurrentCultureIgnoreCase))
                     .Take(8))
        {
            int inOrder = Items.Where(i => i.ProductId == p.Id).Sum(i => i.Quantity);
            Suggestions.Add(new ProductOption(p, Available(p.Id) - inOrder));
        }
        OnPropertyChanged(nameof(HasNoSuggestions));
    }

    private void AddProduct(ProductOption? option)
    {
        if (option is null) return;
        if (!option.CanAdd)
        {
            Main.ShowToast($"\"{option.Product.Name}\" está sem estoque disponível.");
            return;
        }

        var existing = Items.FirstOrDefault(i => i.ProductId == option.Product.Id);
        if (existing is not null)
            existing.Quantity += 1;
        else
            Items.Add(new OrderLineViewModel(this, option.Product.Id, option.Product.Name, option.Product.Sku,
                option.Product.Price, option.Product.Image, 1, Available(option.Product.Id)));

        _productSearch = "";
        OnPropertyChanged(nameof(ProductSearch));
        IsSuggestionsOpen = false;
        UpdateSuggestions();
    }

    internal void Remove(OrderLineViewModel line)
    {
        Items.Remove(line);
        UpdateSuggestions();
    }

    // ---------- Resumo ----------
    public string Discount
    {
        get => _discount;
        set { if (Set(ref _discount, value)) { DiscountError = null; NotifyTotals(); } }
    }
    public string? DiscountError { get => _discountError; set => Set(ref _discountError, value); }
    public string? ItemsError { get => _itemsError; set => Set(ref _itemsError, value); }

    private decimal DiscountValue => Parsing.TryMoney(_discount, out var d) ? d : 0;
    public int ItemCount => Items.Sum(i => i.Quantity);
    public decimal Subtotal => Items.Sum(i => i.Total);
    public decimal Total => Math.Max(0, Subtotal - DiscountValue);
    public bool HasItems => Items.Count > 0;

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ItemsError = null;
        OnPropertyChanged(nameof(HasItems));
        NotifyTotals();
    }

    internal void NotifyTotals()
    {
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Total));
    }

    // ---------- Salvar ----------
    private void Save()
    {
        bool ok = true;
        if (string.IsNullOrWhiteSpace(Customer)) { CustomerError = "Informe o nome do cliente."; ok = false; }
        if (Items.Count == 0) { ItemsError = "Adicione pelo menos um produto ao pedido."; ok = false; }
        if (!string.IsNullOrWhiteSpace(Discount) && !Parsing.TryMoney(Discount, out _))
        {
            DiscountError = "Desconto inválido."; ok = false;
        }
        else if (DiscountValue > Subtotal)
        {
            DiscountError = "O desconto não pode ser maior que o subtotal."; ok = false;
        }
        var over = Items.FirstOrDefault(i => i.Quantity > i.Available);
        if (over is not null)
        {
            ItemsError = $"Estoque insuficiente para \"{over.Name}\" (disponível: {over.Available} un.).";
            ok = false;
        }
        if (!ok) return;

        _order.Customer = Customer.Trim();
        _order.CustomerContact = Contact.Trim();
        _order.Discount = DiscountValue;
        _order.Items = Items.Select(i => new OrderItem
        {
            ProductId = i.ProductId,
            ProductName = i.Name,
            ProductSku = i.Sku,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList();

        try
        {
            Main.Orders.Save(_order);
        }
        catch (InvalidOperationException ex)
        {
            ItemsError = ex.Message;
            return;
        }

        Main.GoOrders();
        Main.ShowToast(IsNew ? $"Pedido {_order.Code} criado. Estoque atualizado." : "Pedido atualizado.");
    }
}

/// <summary>Produto exibido na lista de sugestões ao adicionar itens.</summary>
public class ProductOption
{
    public ProductOption(Product product, int available)
    {
        Product = product;
        Available = Math.Max(0, available);
    }

    public Product Product { get; }
    public int Available { get; }
    public bool CanAdd => Available > 0;
    public string AvailableText => CanAdd ? $"{Available} un. disponíveis" : "Sem estoque";
}

public class OrderLineViewModel : ObservableObject
{
    private readonly OrderFormViewModel _owner;
    private int _quantity;
    private string _quantityText;

    public OrderLineViewModel(OrderFormViewModel owner, long productId, string name, string sku,
        decimal unitPrice, byte[]? image, int quantity, int available)
    {
        _owner = owner;
        ProductId = productId;
        Name = name;
        Sku = sku;
        UnitPrice = unitPrice;
        Image = image;
        Available = available;
        _quantity = quantity;
        _quantityText = quantity.ToString();

        IncreaseCommand = new RelayCommand(() => Quantity++, () => Quantity < Available);
        DecreaseCommand = new RelayCommand(() => Quantity--, () => Quantity > 1);
        RemoveCommand = new RelayCommand(() => _owner.Remove(this));
    }

    public long ProductId { get; }
    public string Name { get; }
    public string Sku { get; }
    public decimal UnitPrice { get; }
    public byte[]? Image { get; }
    public int Available { get; }

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }

    public int Quantity
    {
        get => _quantity;
        set
        {
            value = Math.Max(1, value);
            if (Set(ref _quantity, value))
            {
                _quantityText = value.ToString();
                OnPropertyChanged(nameof(QuantityText));
                OnPropertyChanged(nameof(Total));
                OnPropertyChanged(nameof(IsOverStock));
                _owner.NotifyTotals();
            }
        }
    }

    /// <summary>Texto do campo de quantidade (permite digitar).</summary>
    public string QuantityText
    {
        get => _quantityText;
        set
        {
            _quantityText = value;
            if (Parsing.TryCount(value, out var q) && q > 0) Quantity = q;
        }
    }

    public string Details => $"{Sku} · {UnitPrice:C}/un.";
    public string StockWarning => $"Só há {Available} un. em estoque";
    public bool IsOverStock => Quantity > Available;
    public decimal Total => Quantity * UnitPrice;
}
