using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Stock.ViewModels;

namespace Stock.Views;

public partial class OrderFormView : UserControl
{
    public OrderFormView() => InitializeComponent();

    private OrderFormViewModel? Vm => DataContext as OrderFormViewModel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Vm?.IsNew == true) CustomerBox.Focus();
    }

    private void OnSearchFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Vm is not null) Vm.IsSuggestionsOpen = true;
    }

    /// <summary>Enter adiciona o primeiro produto da lista; Esc só fecha a lista (não sai da tela).</summary>
    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (Vm is null) return;
        if (e.Key == Key.Enter)
        {
            Vm.AddProductCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && Vm.IsSuggestionsOpen)
        {
            Vm.IsSuggestionsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            Vm.IsSuggestionsOpen = true;
        }
    }
}
