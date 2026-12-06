using System.IO;
using System.Windows.Input;
using Microsoft.Win32;
using Stock.Helpers;
using Stock.Models;

namespace Stock.ViewModels;

public class ProductFormViewModel : PageViewModel
{
    private readonly Product _product;
    private string _name = "", _sku = "", _price = "", _cost = "", _quantity = "", _minQuantity = "";
    private byte[]? _image;
    private string? _nameError, _skuError, _priceError, _costError, _quantityError, _minQuantityError;

    public ProductFormViewModel(MainViewModel main, long? productId) : base(main)
    {
        _product = productId is long id
            ? main.Products.GetById(id) ?? throw new InvalidOperationException("Produto não encontrado.")
            : new Product { Sku = main.Products.NextSku() };

        IsNew = _product.Id == 0;
        _name = _product.Name;
        _sku = _product.Sku;
        _image = _product.Image;
        _minQuantity = _product.MinQuantity.ToString();
        if (!IsNew)
        {
            _price = Parsing.Money(_product.Price);
            _cost = Parsing.Money(_product.Cost);
            _quantity = _product.Quantity.ToString();
        }

        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(Main.GoProducts);
        PickImageCommand = new RelayCommand(PickImage);
        RemoveImageCommand = new RelayCommand(() => Image = null, () => Image is not null);
    }

    public override string? Section => IsNew ? "Estoque / Novo produto" : "Estoque / Editar produto";
    public override Action? Back => Main.GoProducts;

    public bool IsNew { get; }
    public string Title => IsNew ? "Novo produto" : "Editar produto";
    public string Subtitle => IsNew
        ? "Preencha as informações para cadastrar um item no estoque"
        : "Atualize as informações do item no estoque";
    public string SaveText => IsNew ? "Salvar produto" : "Salvar alterações";

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand PickImageCommand { get; }
    public ICommand RemoveImageCommand { get; }

    // ---------- Campos ----------
    public string Name { get => _name; set { if (Set(ref _name, value)) NameError = null; } }
    public string Sku { get => _sku; set { if (Set(ref _sku, value)) SkuError = null; } }
    public string Price { get => _price; set { if (Set(ref _price, value)) { PriceError = null; NotifyPreview(); } } }
    public string Cost { get => _cost; set { if (Set(ref _cost, value)) { CostError = null; NotifyPreview(); } } }
    public string Quantity { get => _quantity; set { if (Set(ref _quantity, value)) { QuantityError = null; NotifyPreview(); } } }
    public string MinQuantity { get => _minQuantity; set { if (Set(ref _minQuantity, value)) { MinQuantityError = null; NotifyPreview(); } } }

    public byte[]? Image
    {
        get => _image;
        set { if (Set(ref _image, value)) OnPropertyChanged(nameof(HasImage)); }
    }
    public bool HasImage => _image is not null;

    // ---------- Erros ----------
    public string? NameError { get => _nameError; set => Set(ref _nameError, value); }
    public string? SkuError { get => _skuError; set => Set(ref _skuError, value); }
    public string? PriceError { get => _priceError; set => Set(ref _priceError, value); }
    public string? CostError { get => _costError; set => Set(ref _costError, value); }
    public string? QuantityError { get => _quantityError; set => Set(ref _quantityError, value); }
    public string? MinQuantityError { get => _minQuantityError; set => Set(ref _minQuantityError, value); }

    // ---------- Resumo em tempo real ----------
    private decimal PriceValue => Parsing.TryMoney(_price, out var v) ? v : 0;
    private decimal CostValue => Parsing.TryMoney(_cost, out var v) ? v : 0;
    private int QuantityValue => Parsing.TryCount(_quantity, out var v) ? v : 0;
    private int MinValue => Parsing.TryCount(_minQuantity, out var v) ? v : 0;

    public string MarginText => PriceValue > 0 ? $"{(PriceValue - CostValue) / PriceValue:P0}" : "—";
    public string ProfitText => $"{PriceValue - CostValue:C}";
    public string StockValueText => $"{QuantityValue * PriceValue:C}";
    public StockStatus PreviewStatus => new Product { Quantity = QuantityValue, MinQuantity = MinValue }.Status;

    private void NotifyPreview()
    {
        OnPropertyChanged(nameof(MarginText));
        OnPropertyChanged(nameof(ProfitText));
        OnPropertyChanged(nameof(StockValueText));
        OnPropertyChanged(nameof(PreviewStatus));
    }

    // ---------- Ações ----------
    private void PickImage()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Escolher imagem do produto",
            Filter = "Imagens (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dlg.ShowDialog() != true) return;

        var info = new FileInfo(dlg.FileName);
        if (info.Length > 5 * 1024 * 1024)
        {
            Main.ShowMessage("Imagem muito grande", "Escolha uma imagem PNG ou JPG de até 5 MB.");
            return;
        }

        try
        {
            Image = ImageHelper.LoadThumbnail(dlg.FileName, 480);
        }
        catch (Exception)
        {
            Main.ShowMessage("Não foi possível abrir a imagem", "O arquivo escolhido não é uma imagem válida.");
        }
    }

    private bool Validate()
    {
        bool ok = true;

        if (string.IsNullOrWhiteSpace(Name)) { NameError = "Informe o nome do produto."; ok = false; }

        if (string.IsNullOrWhiteSpace(Sku)) { SkuError = "Informe o código (SKU)."; ok = false; }
        else if (Main.Products.SkuExists(Sku, _product.Id)) { SkuError = "Já existe um produto com esse SKU."; ok = false; }

        if (!Parsing.TryMoney(Price, out _)) { PriceError = "Informe um preço válido. Ex.: 39,90"; ok = false; }
        if (string.IsNullOrWhiteSpace(Cost)) Cost = "0,00";
        if (!Parsing.TryMoney(Cost, out _)) { CostError = "Informe um custo válido. Ex.: 18,00"; ok = false; }
        if (!Parsing.TryCount(Quantity, out _)) { QuantityError = "Informe a quantidade (número inteiro)."; ok = false; }
        if (!Parsing.TryCount(MinQuantity, out _)) { MinQuantityError = "Informe o estoque mínimo (número inteiro)."; ok = false; }

        return ok;
    }

    private void Save()
    {
        if (!Validate()) return;

        _product.Name = Name.Trim();
        _product.Sku = Sku.Trim().ToUpperInvariant();
        _product.Price = PriceValue;
        _product.Cost = CostValue;
        _product.Quantity = QuantityValue;
        _product.MinQuantity = MinValue;
        _product.Image = Image;

        Main.Products.Save(_product);
        Main.GoProducts();
        Main.ShowToast(IsNew ? "Produto cadastrado." : "Alterações salvas.");
    }
}
