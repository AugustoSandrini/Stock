using System.Windows;
using System.Windows.Threading;

namespace Stock;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>Ao abrir o modal, coloca o foco no botão principal (Enter confirma, Esc cancela).</summary>
    private void OnDialogVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ConfirmButton.Focus());
    }
}
