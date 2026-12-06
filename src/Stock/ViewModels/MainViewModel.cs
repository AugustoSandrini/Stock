using System.Windows.Input;
using System.Windows.Threading;
using Stock.Data;

namespace Stock.ViewModels;

/// <summary>Uma tela do app. Section aparece na barra superior; Back define para onde "Voltar" leva.</summary>
public abstract class PageViewModel : ObservableObject
{
    protected PageViewModel(MainViewModel main) => Main = main;

    protected MainViewModel Main { get; }

    public abstract string? Section { get; }

    /// <summary>null = tela inicial (sem botão Voltar).</summary>
    public abstract Action? Back { get; }
}

public class MainViewModel : ObservableObject
{
    private PageViewModel _currentPage = null!;
    private ConfirmDialogViewModel? _dialog;
    private string? _toast;
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.8) };

    public ProductRepository Products { get; } = new();
    public OrderRepository Orders { get; } = new();

    public MainViewModel()
    {
        BackCommand = new RelayCommand(() => CurrentPage.Back?.Invoke(), () => CurrentPage?.Back is not null && Dialog is null);
        GoHomeCommand = new RelayCommand(GoHome, () => Dialog is null);
        EscapeCommand = new RelayCommand(() =>
        {
            if (Dialog is not null) Dialog.CancelCommand.Execute(null);
            else CurrentPage.Back?.Invoke();
        });
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); Toast = null; };
        GoHome();
    }

    public ICommand BackCommand { get; }
    public ICommand GoHomeCommand { get; }
    public ICommand EscapeCommand { get; }

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (Set(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(Section));
                OnPropertyChanged(nameof(CanGoBack));
            }
        }
    }

    public string? Section => CurrentPage?.Section;
    public bool CanGoBack => CurrentPage?.Back is not null;

    public ConfirmDialogViewModel? Dialog
    {
        get => _dialog;
        private set
        {
            if (Set(ref _dialog, value)) OnPropertyChanged(nameof(HasNoDialog));
        }
    }

    public bool HasNoDialog => Dialog is null;

    public string? Toast
    {
        get => _toast;
        private set => Set(ref _toast, value);
    }

    // ---------- Navegação ----------
    public void GoHome() => CurrentPage = new HomeViewModel(this);
    public void GoProducts() => CurrentPage = new ProductsViewModel(this);
    public void GoOrders() => CurrentPage = new OrdersViewModel(this);
    public void EditProduct(long? productId) => CurrentPage = new ProductFormViewModel(this, productId);
    public void EditOrder(long? orderId) => CurrentPage = new OrderFormViewModel(this, orderId);

    // ---------- Feedback ----------
    public void ShowToast(string message)
    {
        Toast = message;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Excluir", bool danger = true)
    {
        var tcs = new TaskCompletionSource<bool>();
        Dialog = new ConfirmDialogViewModel(title, message, confirmText, danger, result =>
        {
            Dialog = null;
            tcs.TrySetResult(result);
        });
        return tcs.Task;
    }

    public void ShowMessage(string title, string message) =>
        _ = ConfirmAsync(title, message, "Entendi", danger: false);
}

public class ConfirmDialogViewModel
{
    public ConfirmDialogViewModel(string title, string message, string confirmText, bool danger, Action<bool> close)
    {
        Title = title;
        Message = message;
        ConfirmText = confirmText;
        IsDanger = danger;
        ShowCancel = danger;
        ConfirmCommand = new RelayCommand(() => close(true));
        CancelCommand = new RelayCommand(() => close(false));
    }

    public string Title { get; }
    public string Message { get; }
    public string ConfirmText { get; }
    public bool IsDanger { get; }
    public bool ShowCancel { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }
}
