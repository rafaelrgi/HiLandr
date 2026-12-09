using Gtk;
using HiLandr.Ui.Components;

namespace HiLandr.Ui.Dialogs;

/// <summary>
/// Base for modal dialogs that run a cancellable operation with a <see cref="ProgressBox"/>.
/// Subclasses own the layout and the operation; this type handles busy state, cancellation and close guard.
/// </summary>
public abstract class ProgressDialog : Window
{
    protected readonly ProgressBox ProgressBox;
    protected bool Busy { get; private set; }
    private CancellationTokenSource? Cts { get; set; }

    protected ProgressDialog(Window parent, string title, string header, string footer, bool registerEscShortcut = false)
    {
        TransientFor = parent;
        Modal = true;
        Title = title;

        ProgressBox = new ProgressBox(this, header, footer, registerEscShortcut);
        ProgressBox.CancelRequested += CancelOperation;

        OnCloseRequest += (_, _) =>
        {
            if (!Busy)
                return false;

            CancelOperation();
            return true; // keep the window alive; the operation will close it
        };
    }

    protected void CancelOperation()
    {
        Cts?.Cancel();
    }

    protected CancellationToken BeginOperation()
    {
        Busy = true;
        Cts = new CancellationTokenSource();
        return Cts.Token;
    }

    protected void EndOperation()
    {
        ProgressBox.Finish();
        Cts?.Dispose();
        Cts = null;
        Busy = false;
    }
}
