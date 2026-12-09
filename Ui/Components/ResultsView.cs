using Gtk;
using HiLandr.Core;
using HiLandr.Core.Services;
using HiLandr.Ui.Dialogs;

namespace HiLandr.Ui.Components;

/// <summary>
/// Results page: shows duplicate groups and actions to resolve them.
/// </summary>
public sealed class ResultsView : Box
{
    private readonly Window _parent;
    private readonly Label _resultStatsLabel;
    private readonly ListBox _resultsListBox;
    private readonly TotalsService _totalsService = new();

    public event Action? BackRequested;

    public ResultsView(Window parent)
    {
        _parent = parent;

        SetOrientation(Orientation.Vertical);
        Spacing = UiConstants.ContentSpacing;
        Valign = Align.Fill;
        MarginTop = UiConstants.PageMargin;
        MarginBottom = UiConstants.PageMargin;
        MarginStart = UiConstants.PageMargin;
        MarginEnd = UiConstants.PageMargin;

        _resultStatsLabel = Label.New(FormatTotals());
        _resultsListBox = new ListBox
        {
            SelectionMode = SelectionMode.Single
        };
        _resultsListBox.OnRowActivated += (_, args) =>
        {
            if (args.Row is DuplicateGroupRow row)
                OpenKeepFileDialog(row.Group, row);
        };

        var topBar = Box.New(Orientation.Horizontal, UiConstants.ContentSpacing);
        var backButton = Button.NewWithLabel("   ←    "); //← Back
        backButton.OnClicked += (_, _) => BackRequested?.Invoke();

        var killemAllButton = Button.NewWithLabel("  Kill'em All  ");
        killemAllButton.OnClicked += KillemAllButtonOnClicked;

        var header = new Label
        {
            Label_ = " \t\t <b>Duplicate files found</b> (click to delete duplicates)",
            UseMarkup = true,
            Xalign = 0,
            Hexpand = true
        };

        topBar.Append(backButton);
        topBar.Append(header);
        topBar.Append(killemAllButton);

        var resultsScroll = new ScrolledWindow
        {
            Vexpand = true,
            Hexpand = true,
            VscrollbarPolicy = PolicyType.Automatic,
            HscrollbarPolicy = PolicyType.Never,
            Child = _resultsListBox
        };

        Append(topBar);
        Append(_resultStatsLabel);
        Append(resultsScroll);
    }

    public void SetResults(IReadOnlyList<DuplicateGroup> results)
    {
        Clear();

        foreach (var item in results)
            _resultsListBox.Append(new DuplicateGroupRow(item));

        SelectFirstResult();
    }

    private void Clear()
    {
        while (_resultsListBox.GetFirstChild() is { } child)
            _resultsListBox.Remove(child);
    }

    private void OpenKeepFileDialog(DuplicateGroup group, DuplicateGroupRow row)
    {
        var dialog = new KeepFileDialog(_parent, group);
        dialog.Resolved += result =>
        {
            if (result.Failed > 0)
            {
                MessageBox.Alert(
                    _parent,
                    "Delete failed",
                    $"{result.Failed} file(s) could not be deleted");
            }

            if (result.Deleted <= 0)
                return;

            _totalsService.Add(result, group.SizeBytes);
            UpdateTotalsLabel();

            if (result.Failed != 0)
                return;

            _resultsListBox.Remove(row);
            SelectFirstResult();
        };

        dialog.Present();
    }

    private void UpdateTotalsLabel()
    {
        _resultStatsLabel.TooltipText = FileUtils.FormatSizeInBytes(_totalsService.SavedBytes);
        _resultStatsLabel.SetText(FormatTotals());
    }

    private string FormatTotals()
    {
        return $"{_totalsService.DeletedFiles} dups deleted \t\t {FileUtils.FormatSize(_totalsService.SavedBytes)} saved!";
    }

    private void SelectFirstResult()
    {
        var row1 = _resultsListBox.GetRowAtIndex(0);
        if (row1 == null)
            return;
        _resultsListBox.SelectRow(row1);
        row1.GrabFocus();
    }

    private async void KillemAllButtonOnClicked(Button sender, EventArgs args)
    {
        try
        {
            if (!await MessageBox.Confirm(_parent, "Confirm",
                    "Do you really want to kill all duplicates? \n\n One copy of each file will be kept"))
                return;

            var groups = GetAllRows().Select(row => row.Group).ToList();
            if (groups.Count == 0)
                return;

            var dialog = new KillAllDialog(_parent, groups);
            dialog.Completed += ApplyKillAllResults;
            dialog.Present();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    private void ApplyKillAllResults(IReadOnlyList<KillAllResult> results)
    {
        var resolvedGroups = new HashSet<DuplicateGroup>();

        foreach (var (group, result, completedFully) in results)
        {
            if (result.Deleted > 0)
                _totalsService.Add(result, group.SizeBytes);
            if (result.Deleted > 0 && result.Failed == 0 && completedFully)
                resolvedGroups.Add(group);
        }

        if (resolvedGroups.Count > 0)
            RemoveResolvedRows(resolvedGroups);

        UpdateTotalsLabel();
        SelectFirstResult();
    }

    private void RemoveResolvedRows(HashSet<DuplicateGroup> resolvedGroups)
    {
        var i = 0;
        while (_resultsListBox.GetRowAtIndex(i) is { } row)
        {
            if (row is DuplicateGroupRow groupRow && resolvedGroups.Contains(groupRow.Group))
            {
                _resultsListBox.Remove(row);
                continue;
            }
            i++;
        }
    }

    private List<DuplicateGroupRow> GetAllRows()
    {
        var rows = new List<DuplicateGroupRow>();
        for (var i = 0; _resultsListBox.GetRowAtIndex(i) is DuplicateGroupRow row; i++)
            rows.Add(row);

        return rows;
    }
}
