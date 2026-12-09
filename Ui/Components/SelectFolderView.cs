using Gtk;
using HiLandr.Core;
using HiLandr.Ui.Dialogs;

namespace HiLandr.Ui.Components;

/// <summary>
/// First page: lets the user pick a folder and start a scan.
/// </summary>
public sealed class SelectFolderView : Box
{
    private readonly Window _parent;
    private readonly Entry _folderEntry;
    private readonly Button _goButton;

    public event Action<string>? ScanRequested;
    public Button BrowseButton { get; }

    public SelectFolderView(Window parent)
    {
        _parent = parent;

        SetOrientation(Orientation.Vertical);
        Spacing = UiConstants.ContentSpacing;
        Valign = Align.Center;
        MarginTop = UiConstants.PageMargin;
        MarginBottom = UiConstants.PageMargin;
        MarginStart = UiConstants.PageMargin;
        MarginEnd = UiConstants.PageMargin;

        var title = new Label
        {
            Label_ = "<b>Select a directory to scan</b>",
            UseMarkup = true,
            Xalign = 0
        };

        _folderEntry = new Entry { Hexpand = true, PlaceholderText = "Select a folder" };

        BrowseButton = Button.NewWithLabel("...");
        BrowseButton.OnClicked += BrowseButtonOnClicked;

        _goButton = Button.NewWithLabel("GO");
        _goButton.OnClicked += GoButtonOnClicked;

        var row = Box.New(Orientation.Horizontal, UiConstants.SelectRowSpacing);
        row.Append(_folderEntry);
        row.Append(BrowseButton);
        row.Append(_goButton);

        Append(title);
        Append(row);
    }

    public void FocusBrowse()
    {
        BrowseButton.GrabFocus();
    }

    public void SetBusy(bool busy)
    {
        BrowseButton.Sensitive = !busy;
        _goButton.Sensitive = !busy;
    }

    private void GoButtonOnClicked(Button button, EventArgs eventArgs)
    {
        var folder = _folderEntry.GetText().Trim();
        ScanRequested?.Invoke(folder);
    }

    private async void BrowseButtonOnClicked(Button button, EventArgs eventArgs)
    {
        try
        {
            var result = await PickFolderAsync();
            if (!result.Success)
                return; // The user cancelled or closed the folder dialog.

            _folderEntry.SetText(result.Value!);
            _goButton.GrabFocus();
        }
        catch (Exception e)
        {
            await MessageBox.AlertAsync(_parent, "Error", e.Message);
        }
    }

    private async Task<Result<string>> PickFolderAsync()
    {
        try
        {
            var dialog = FileDialog.New();
            dialog.Title = "Select a directory to scan";

            var folder = await dialog.SelectFolderAsync(_parent);
            var path = folder?.GetPath();

            return string.IsNullOrWhiteSpace(path)
                ? Result<string>.Fail("No folder was selected")
                : Result<string>.Ok(path);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(string.IsNullOrWhiteSpace(ex.Message) ? "Could not select a folder" : ex.Message);
        }
    }
}
