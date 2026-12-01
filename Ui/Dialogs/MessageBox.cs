using Gtk;

namespace HiLandr.Ui.Dialogs;

/// <summary>
/// A simple modal alert with a single OK button. Open instances are held by this class
/// so they are not collected after being presented.
/// </summary>
public sealed class MessageBox : Window
{
    private static readonly HashSet<MessageBox> ActiveAlerts = [];

    /// <summary>
    /// Shows a simple modal alert. It is fire-and-forget: no result is returned and
    /// the only available action is dismissing the message.
    /// </summary>
    /// <param name="parent">Window that owns the alert.</param>
    /// <param name="title">Text shown in the title bar.</param>
    /// <param name="message">Plain-text message displayed in the alert.</param>
    public static void Alert(Window parent, string title, string message)
    {
        var alert = new MessageBox(parent, title, message);
        ActiveAlerts.Add(alert);
        alert.Present();
    }

    private MessageBox(Window parent, string title, string message)
    {
        TransientFor = parent;
        Modal = true;
        Resizable = true;
        Title = title;
        SetDefaultSize(420, UiConstants.CompactWindowHeight);

        OnCloseRequest += (_, _) =>
        {
            ActiveAlerts.Remove(this);
            return false;
        };

        var root = CreateRootBox();
        var label = CreateLabel(message);
        var okButton = CreateOkButton(this);
        UiUtils.AddEscShortcut(this, okButton);

        root.Append(label);
        root.Append(okButton);
        SetChild(root);
    }

    private static Button CreateOkButton(Window parent)
    {
        var okButton = Button.NewWithLabel("      OK      ");
        okButton.Halign = Align.End;
        okButton.OnClicked += (_, _) => parent.Close();
        parent.SetDefaultWidget(okButton);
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
