using System.Windows;

namespace Stock.Controls;

/// <summary>
/// Propriedade anexada para mostrar erro de validação num campo:
/// c:Field.Error="{Binding NameError}" deixa a borda vermelha quando há mensagem.
/// </summary>
public static class Field
{
    public static readonly DependencyProperty ErrorProperty = DependencyProperty.RegisterAttached(
        "Error", typeof(string), typeof(Field), new PropertyMetadata(null, OnErrorChanged));

    public static readonly DependencyProperty HasErrorProperty = DependencyProperty.RegisterAttached(
        "HasError", typeof(bool), typeof(Field), new PropertyMetadata(false));

    public static string? GetError(DependencyObject o) => (string?)o.GetValue(ErrorProperty);
    public static void SetError(DependencyObject o, string? value) => o.SetValue(ErrorProperty, value);

    public static bool GetHasError(DependencyObject o) => (bool)o.GetValue(HasErrorProperty);
    public static void SetHasError(DependencyObject o, bool value) => o.SetValue(HasErrorProperty, value);

    private static void OnErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        SetHasError(d, !string.IsNullOrEmpty(e.NewValue as string));
}
