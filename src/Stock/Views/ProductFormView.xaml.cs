using System.Windows;
using System.Windows.Controls;

namespace Stock.Views;

public partial class ProductFormView : UserControl
{
    public ProductFormView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e) => NameBox.Focus();
}
