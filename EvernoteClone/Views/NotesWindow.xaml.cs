using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using EvernoteClone.ViewModels;

namespace EvernoteClone.Views;

/// <summary>
/// Interaction logic for NotesWindow.xaml
/// </summary>
public partial class NotesWindow : Window
{
    private const double MaxFontSize = 1000;

    private readonly NotesVm _viewModel;
    private bool _isUpdatingToolBar;

    public NotesWindow(NotesVm viewModel)
    {
        InitializeComponent();

        FontFamilyComboBox.ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList();
        FontSizeComboBox.ItemsSource = new double[] { 8, 9, 10, 11, 12, 14, 16, 28, 48 };

        _viewModel = viewModel;
        _viewModel.ContentChanged += ViewModel_ContentChanged;
        DataContext = viewModel;
    }

    private void ViewModel_ContentChanged(object? sender, EventArgs e)
    {
        ContentRichTextBox.Document.Blocks.Clear();

        if (_viewModel.Content is not { Length: > 0 } content) return;

        using var stream = new MemoryStream(content);
        GetDocumentRange().Load(stream, DataFormats.Rtf);
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void NotebookNameTextBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not TextBox { IsVisible: true } textBox) return;

        // Sin el foco, el cuadro no podría perderlo y la edición no terminaría al pulsar fuera.
        Dispatcher.BeginInvoke(() =>
        {
            textBox.Focus();
            textBox.SelectAll();
        });
    }

    private async void SpeechButton_Click(object sender, RoutedEventArgs e)
    {
        var note = _viewModel.SelectedNote;

        SpeechButton.IsEnabled = false;
        var text = await _viewModel.DictateAsync();
        SpeechButton.IsEnabled = true;

        // El dictado pertenece a la nota que estaba abierta al empezar.
        if (string.IsNullOrEmpty(text) || _viewModel.SelectedNote != note) return;

        ContentRichTextBox.Document.Blocks.Add(new Paragraph(new Run(text)));
    }

    private void BoldButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelection(TextElement.FontWeightProperty,
            BoldButton.IsChecked == true ? FontWeights.Bold : FontWeights.Normal);
    }

    private void ItalicButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelection(TextElement.FontStyleProperty,
            ItalicButton.IsChecked == true ? FontStyles.Italic : FontStyles.Normal);
    }

    private void UnderlineButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelection(Inline.TextDecorationsProperty,
            UnderlineButton.IsChecked == true ? TextDecorations.Underline : GetDecorationsWithoutUnderline());
    }

    private void FontFamilyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingToolBar || FontFamilyComboBox.SelectedItem is not FontFamily fontFamily) return;

        ApplyToSelection(TextElement.FontFamilyProperty, fontFamily);
    }

    private void FontSizeComboBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Mientras se escribe, el texto puede estar vacío o no ser un tamaño válido.
        if (_isUpdatingToolBar || !TryGetFontSize(out var fontSize)) return;

        ApplyToSelection(TextElement.FontSizeProperty, fontSize);
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var content = GetRtfContent();

        SaveButton.IsEnabled = false;
        await _viewModel.SaveContentAsync(content);
        SaveButton.IsEnabled = true;
    }

    private void ContentRichTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        StatusTextBlock.Text = $"Document length: {GetDocumentRange().Text.Length} characters";
    }

    private void ContentRichTextBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        // Actualizar la barra dispara sus eventos, que no deben volver a aplicar el formato al texto.
        _isUpdatingToolBar = true;
        ShowSelectionFormat(ContentRichTextBox.Selection);
        _isUpdatingToolBar = false;
    }

    private TextRange GetDocumentRange()
    {
        return new TextRange(ContentRichTextBox.Document.ContentStart, ContentRichTextBox.Document.ContentEnd);
    }

    private void ApplyToSelection(DependencyProperty property, object value)
    {
        ContentRichTextBox.Selection.ApplyPropertyValue(property, value);
    }

    private TextDecorationCollection GetDecorationsWithoutUnderline()
    {
        return new TextDecorationCollection(GetSelectedDecorations().Where(d => !IsUnderline(d)));
    }

    private TextDecorationCollection GetSelectedDecorations()
    {
        return ContentRichTextBox.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection
               ?? [];
    }

    private static bool IsUnderline(TextDecoration decoration)
    {
        return decoration.Location == TextDecorationLocation.Underline;
    }

    private bool TryGetFontSize(out double fontSize)
    {
        return double.TryParse(FontSizeComboBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out fontSize)
               && fontSize is > 0 and <= MaxFontSize;
    }

    private byte[] GetRtfContent()
    {
        using var stream = new MemoryStream();
        GetDocumentRange().Save(stream, DataFormats.Rtf);

        return stream.ToArray();
    }

    private void ShowSelectionFormat(TextSelection selection)
    {
        // GetPropertyValue devuelve UnsetValue cuando la selección mezcla formatos.
        BoldButton.IsChecked = selection.GetPropertyValue(TextElement.FontWeightProperty).Equals(FontWeights.Bold);
        ItalicButton.IsChecked = selection.GetPropertyValue(TextElement.FontStyleProperty).Equals(FontStyles.Italic);
        UnderlineButton.IsChecked = GetSelectedDecorations().Any(IsUnderline);
        FontFamilyComboBox.SelectedItem = selection.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
        FontSizeComboBox.Text = selection.GetPropertyValue(TextElement.FontSizeProperty) is double fontSize
            ? fontSize.ToString(CultureInfo.CurrentCulture)
            : string.Empty;
    }
}
