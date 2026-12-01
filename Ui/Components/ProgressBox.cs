using Gtk;
using HiLandr.Ui.Dialogs;

namespace HiLandr.Ui.Components;

/// <summary>
/// Reusable progress view with a header, a progress bar, a footer and a Cancel button.
/// The component only reports cancellation requests; the caller owns the operation and its token.
/// Text is displayed as plain text, so caller-provided values do not need markup escaping.
/// Call <see cref="Reset"/>, <see cref="Update"/> and <see cref="Finish"/> from the UI thread.
/// </summary>
public sealed class ProgressBox : Box
{
    private readonly Label _headerLabel;
    private readonly ProgressBar _progressBar;
    private readonly Label _footerLabel;
    private readonly Button _cancelButton;
    private Action? _cancelRequested;

    /// <summary>
    /// Raised when the user clicks Cancel or presses Escape, when registered.
    /// </summary>
    /// <remarks>
    /// The Cancel button stays hidden until the first handler is added and is hidden
    /// again when the last handler is removed.
    /// </remarks>
    public event Action? CancelRequested
    {
        add
        {
            _cancelRequested += value;
            if (_cancelRequested is not null)
                _cancelButton.Visible = true;
        }
        remove
        {
            _cancelRequested -= value;
            if (_cancelRequested is null)
                _cancelButton.Visible = false;
        }
    }

    /// <summary>
    /// Creates a progress view.
    /// </summary>
    /// <param name="parent">Window that owns the optional Escape shortcut.</param>
    /// <param name="header">Initial plain-text header.</param>
    /// <param name="footer">Initial plain-text footer.</param>
    /// <param name="registerEscShortcut">Whether to register an Escape shortcut on <paramref name="parent"/>.</param>
    public ProgressBox(Window parent, string header, string footer, bool registerEscShortcut = true)
    {
        SetOrientation(Orientation.Vertical);
        Spacing = UiConstants.ContentSpacing;
        Valign = Align.Center;
        MarginTop = UiConstants.PageMargin;
        MarginBottom = UiConstants.PageMargin;
        MarginStart = UiConstants.PageMargin;
        MarginEnd = UiConstants.PageMargin;

        _headerLabel = new Label { Xalign = 0, Ellipsize = Pango.EllipsizeMode.Middle };
        _progressBar = new ProgressBar();
        _footerLabel = new Label { Xalign = 0 };

        _cancelButton = UiUtils.CreateCancelButton(parent, CancelButtonOnClicked, registerEscShortcut);
        _cancelButton.Halign = Align.Center;
        _cancelButton.Visible = false;

        Append(_headerLabel);
        Append(_progressBar);
        Append(_footerLabel);
        Append(_cancelButton);

        Reset(header, footer);
    }

    private void CancelButtonOnClicked(Button sender, EventArgs args)
    {
        if (_cancelRequested is null)
            return;

        _cancelButton.Sensitive = false;
        _cancelRequested.Invoke();
    }

    /// <summary>
    /// Restarts the progress bar at zero and re-enables the Cancel button.
    /// </summary>
    /// <param name="header">New plain-text header, or <see langword="null"/> to keep the current one.</param>
    /// <param name="footer">New plain-text footer, or <see langword="null"/> to keep the current one.</param>
    /// <remarks>Should be called on the UI thread.</remarks>
    public void Reset(string? header = null, string? footer = null)
    {
        _cancelButton.Sensitive = true;
        Update(0, header, footer);
    }

    /// <summary>
    /// Disables the Cancel button, sets the progress bar to 100% and optionally updates the text.
    /// </summary>
    /// <param name="header">New plain-text header, or <see langword="null"/> to keep the current one.</param>
    /// <param name="footer">New plain-text footer, or <see langword="null"/> to keep the current one.</param>
    /// <remarks>Should be called on the UI thread.</remarks>
    public void Finish(string? header = null, string? footer = null)
    {
        _cancelButton.Sensitive = false;
        Update(1.0, header, footer);
    }

    /// <summary>
    /// Sets the progress fraction and optionally updates the header and footer.
    /// </summary>
    /// <param name="fraction">Progress from 0 to 1; values outside the range are clamped.</param>
    /// <param name="header">New plain-text header, or <see langword="null"/> to keep the current one.</param>
    /// <param name="footer">New plain-text footer, or <see langword="null"/> to keep the current one.</param>
    /// <remarks>
    /// Should be called on the UI thread. The caller invokes <see cref="Finish"/> when the operation completes.
    /// </remarks>
    public void Update(double fraction, string? header = null, string? footer = null)
    {
        _progressBar.Fraction = Math.Clamp(fraction, 0, 1);
        SetHeader(header);
        SetFooter(footer);
    }

    private void SetHeader(string? text)
    {
        if (!string.IsNullOrEmpty(text))
            _headerLabel.SetText(text);
    }

    private void SetFooter(string? text)
    {
        if (!string.IsNullOrEmpty(text))
            _footerLabel.SetText(text);
    }
}
