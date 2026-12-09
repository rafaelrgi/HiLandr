using Gtk;

namespace HiLandr.Ui.Dialogs;

/// <summary>
/// Modal message dialogs (alert and confirmation).
/// </summary>
public static class MessageBox
{
    private static bool _cssApplied;

    /// <summary>
    /// Shows a simple modal alert with a single OK button.
    /// Fire-and-forget: this method is not async and does not block or await the user's
    /// response — execution continues immediately after the dialog is presented.
    /// Do not stack it with another modal dialog.
    /// </summary>
    /// <param name="parent">Window that owns the alert.</param>
    /// <param name="title">Text shown in the title bar.</param>
    /// <param name="message">Plain-text message displayed in the alert.</param>
    public static void Alert(Window parent, string title, string message)
    {
        ApplyCss();

        var dialog = new AlertDialog();
        dialog.Message = title;
        dialog.SetDetail(message);
        dialog.SetButtons(["OK"]);
        dialog.Modal = true;
        dialog.Show(parent);
    }

    /// <summary>
    /// Shows a simple async modal alert with a single OK button.
    /// </summary>
    /// <param name="parent">Window that owns the alert.</param>
    /// <param name="title">Text shown in the title bar.</param>
    /// <param name="message">Plain-text message displayed in the alert.</param>
    public static async Task AlertAsync(Window parent, string title, string message)
    {
        try
        {
            ApplyCss();

            var dialog = new AlertDialog();
            dialog.Message = title;
            dialog.SetDetail(message);
            dialog.SetButtons(["OK"]);
            dialog.Modal = true;
            await dialog.ChooseAsync(parent);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    /// <summary>
    /// Shows a modal Yes/No confirmation dialog and returns the user's choice.
    /// Await the returned task to get the answer; closing the dialog (X/Esc/No) returns <c>false</c>.
    /// </summary>
    /// <param name="parent">Window that owns the dialog.</param>
    /// <param name="title">Text shown in the title bar.</param>
    /// <param name="message">Plain-text question displayed in the dialog.</param>
    /// <returns><c>true</c> if the user chose Yes; otherwise <c>false</c>.</returns>
    public static async Task<bool> Confirm(Window parent, string title, string message)
    {
        ApplyCss();

        var dialog = new AlertDialog();
        dialog.Message = title;
        dialog.SetDetail(message);
        dialog.SetButtons(["  No   ", "  Yes  "]);
        dialog.CancelButton = 0;
        dialog.DefaultButton = 1;

        try
        {
            var result = await dialog.ChooseAsync(parent);
            return result == 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return false;
        }
    }

    private static void ApplyCss()
    {
        if (_cssApplied)
            return;

        var cssProvider = Gtk.CssProvider.New();
        cssProvider.LoadFromString("""
                                       window.dialog button {
                                           margin: 12px;
                                           border-radius: 6px;
                                       }
                                   """);

        Gtk.StyleContext.AddProviderForDisplay
        (
            Gdk.Display.GetDefault()!,
            cssProvider,
            Gtk.Constants.STYLE_PROVIDER_PRIORITY_APPLICATION
        );

        _cssApplied = true;
    }
}
