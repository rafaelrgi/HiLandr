using Gtk;

namespace HiLandr.Ui.Dialogs;

/// <summary>
/// Modal message dialogs (alert and confirmation). Open instances are held by this class
/// so they are not collected after being presented.
/// </summary>
public sealed class MessageBox : Window
{
    private static readonly HashSet<MessageBox> ActiveAlerts = [];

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
        var alert = new MessageBox(parent, title, message, null);
        ActiveAlerts.Add(alert);
        alert.Present();
    }

    /// <summary>
    /// Shows a modal Yes/No confirmation dialog and returns the user's choice.
    /// Await the returned task to get the answer; closing the dialog (X/Esc/No) returns <c>false</c>.
    /// </summary>
    /// <param name="parent">Window that owns the dialog.</param>
    /// <param name="title">Text shown in the title bar.</param>
    /// <param name="message">Plain-text question displayed in the dialog.</param>
    /// <returns><c>true</c> if the user chose Yes; otherwise <c>false</c>.</returns>
    public static Task<bool> Confirm(Window parent, string title, string message)
    {
        var result = new TaskCompletionSource<bool>();
        var dialog = new MessageBox(parent, title, message, result);
        ActiveAlerts.Add(dialog);
        dialog.Present();
        return result.Task;
    }

    private MessageBox(Window parent, string title, string message, TaskCompletionSource<bool>? task)
    {
        TransientFor = parent;
        Modal = true;
        Resizable = true;
        Title = title;
        SetDefaultSize(420, UiConstants.CompactWindowHeight);

        OnCloseRequest += (_, _) =>
        {
            ActiveAlerts.Remove(this);
            task?.TrySetResult(false);
            return false;
        };

        var root = CreateRootBox();
        var label = CreateLabel(message);

        root.Append(label);

        if (task is null)
        {
            var okButton = CreateOkButton(this);
            root.Append(okButton);
        }
        else
        {
            var yesNoButtons = CreateYesNoButtons(this, task);
            root.Append(yesNoButtons);
        }

        SetChild(root);
    }

    private static void CloseDlg(Window dlg, TaskCompletionSource<bool>? task=null, bool result=false)
    {
        task?.TrySetResult(result);
        dlg.Close();
    }

    private static Box CreateYesNoButtons(Window dlg, TaskCompletionSource<bool>? task)
    {
        var buttonBar = Box.New(Orientation.Horizontal, UiConstants.ContentSpacing);
        buttonBar.Halign = Align.End;

        var yesButton = Button.NewWithLabel("    Yes    ");
        yesButton.MarginStart = UiConstants.DialogMargin;
        dlg.SetDefaultWidget(yesButton);

        var noButton = Button.NewWithLabel("    No     ");
        UiUtils.AddEscShortcut(dlg, noButton);

        yesButton.OnClicked += (_, _) => CloseDlg(dlg, task, true);
        noButton.OnClicked += (_, _) => CloseDlg(dlg, task, false);

        buttonBar.Append(noButton);
        buttonBar.Append(yesButton);

        return buttonBar;
    }

    private static Button CreateOkButton(Window dlg)
    {
        var okButton = Button.NewWithLabel("      OK      ");
        okButton.OnClicked += (_, _) => CloseDlg(dlg);
        okButton.Halign = Align.End;
        dlg.SetDefaultWidget(okButton);
        UiUtils.AddEscShortcut(dlg, okButton);
        return okButton;
    }

    private static Label CreateLabel(string message)
    {
        var label = new Label
        {
            Label_ = message,
            Wrap = true,
            Xalign = 0,
            Vexpand = true
        };
        return label;
    }

    private static Box CreateRootBox()
    {
        var root = Box.New(Orientation.Vertical, UiConstants.ContentSpacing);
        root.MarginTop = UiConstants.DialogMargin;
        root.MarginBottom = UiConstants.DialogMargin;
        root.MarginStart = UiConstants.DialogMargin;
        root.MarginEnd = UiConstants.DialogMargin;
        return root;
    }
}
