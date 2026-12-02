using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace MultiRejestrator.App.Controls;

/// <summary>
/// Pole tekstowe o stałej długości edytowane w trybie nadpisywania (uwaga 2 do v0.2.0):
/// wpisany znak zastępuje znak przy kursorze, Backspace i Delete nie skracają tekstu.
/// </summary>
public class OverwriteTextBox : TextBox
{
    public OverwriteTextBox()
    {
        PastingFromClipboard += OnPasting;
        CuttingToClipboard += (_, e) => e.Handled = true;
    }

    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (IsReadOnly || string.IsNullOrEmpty(e.Text))
        {
            base.OnTextInput(e);
            return;
        }

        Overwrite(e.Text);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Back:
                // Cofnięcie kursora bez usuwania znaku – długość pozostaje stała.
                ClearSelection();
                CaretIndex = Math.Max(0, CaretIndex - 1);
                e.Handled = true;
                return;
            case Key.Delete:
                ClearSelection();
                e.Handled = true;
                return;
        }

        base.OnKeyDown(e);
    }

    private async void OnPasting(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard && await clipboard.TryGetTextAsync() is { Length: > 0 } text)
        {
            Overwrite(text);
        }
    }

    private void Overwrite(string input)
    {
        var current = (Text ?? string.Empty).ToCharArray();
        var caret = SelectionStart != SelectionEnd ? Math.Min(SelectionStart, SelectionEnd) : CaretIndex;
        foreach (var c in input)
        {
            if (char.IsControl(c))
            {
                continue;
            }

            if (caret < current.Length)
            {
                current[caret] = c;
            }
            else if (current.Length < MaxLength || MaxLength == 0)
            {
                Array.Resize(ref current, current.Length + 1);
                current[caret] = c;
            }
            else
            {
                break;
            }

            caret++;
        }

        ClearSelection();
        Text = new string(current);
        CaretIndex = Math.Min(caret, current.Length);
    }
}
