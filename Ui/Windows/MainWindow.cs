using Gtk;
using HiLandr.Core;
using HiLandr.Core.Services;
using HiLandr.Ui.Components;
using HiLandr.Ui.Dialogs;

namespace HiLandr.Ui.Windows;

/// <summary>
/// Main application window: folder selection, scan progress and duplicate results.
/// </summary>
public sealed class MainWindow : ApplicationWindow
{
    private readonly Stack _stack;
    private readonly Entry _folderEntry;
    private readonly ProgressBox _progressBox;
    private readonly Label _resultStatsLabel;
    private readonly ListBox _resultsListBox;
    private readonly TotalsService _totalsService = new();
    private Button? _browseButton;
    private Button? _goButton;
    private CancellationTokenSource? _scanCancelToken;

    private const string PageSelect = "select";
    private const string PageScanning = "scanning";
    private const string PageResults = "results";

    public MainWindow(Application app)
    {
        Application = app;
        Title = "HiLandr — There can be only one";
        SetDefaultSize(UiConstants.MainWindowWidth, UiConstants.CompactWindowHeight);

        _stack = new Stack
        {
            TransitionType = StackTransitionType.Crossfade,
            TransitionDuration = 150
        };

        // Build the three pages
        _folderEntry = new Entry { Hexpand = true, PlaceholderText = "Select a folder" };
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

        _progressBox = new ProgressBox(this, "Scanning...", "0 files scanned\n0 dups found");
        _progressBox.CancelRequested += CancelScan;

        _stack.AddNamed(BuildSelectPage(), PageSelect);
        _stack.AddNamed(_progressBox, PageScanning);
        _stack.AddNamed(BuildResultsPage(), PageResults);

        OnShow += (_, _) => { _browseButton?.GrabFocus(); };

        _stack.VisibleChildName = PageSelect;
        SetChild(_stack);
    }

    private void OpenKeepFileDialog(DuplicateGroup group, DuplicateGroupRow row)
    {
        var dialog = new KeepFileDialog(this, group);
        dialog.Resolved += result =>
        {
            if (result.Failed > 0)
            {
                MessageBox.Alert(
                    this,
                    "Delete failed",
                    $"{result.Failed} file(s) could not be deleted");
            }

            if (result.Deleted <= 0)
                return;

            _totalsService.Add(result, group.SizeBytes);
            UpdateTotalsLabel();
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

    private string FormatTotals() =>
        $"{_totalsService.DeletedFiles} dups deleted \t\t {FileUtils.FormatSize(_totalsService.SavedBytes)} saved!";

    private void SelectFirstResult()
    {
        var row1 = _resultsListBox.GetRowAtIndex(0);
        if (row1 == null)
            return;
        _resultsListBox.SelectRow(row1);
        row1.GrabFocus();
    }

    private Box BuildSelectPage()
    {
        var root = CreatePageContainer();

        var title = new Label
        {
            Label_ = "<b>Select a directory to scan</b>",
            UseMarkup = true,
            Xalign = 0
        };

        _browseButton = Button.NewWithLabel("...");
        _browseButton.OnClicked += BrowseButtonOnClicked;

        _goButton = Button.NewWithLabel("GO");
        _goButton.OnClicked += GoButtonOnClicked;

        var row = Box.New(Orientation.Horizontal, UiConstants.SelectRowSpacing);
        row.Append(_folderEntry);
        row.Append(_browseButton);
        row.Append(_goButton);

        root.Append(title);
        root.Append(row);
        return root;
    }

    private static void RunOnUiThread(Action action)
    {
        GLib.Functions.IdleAdd(0, () =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _ = Console.Error.WriteLineAsync($"Error in UI callback: {ex}");
            }

            return false;
        });
    }

    private void GoButtonOnClicked(Button button, EventArgs eventArgs)
    {
        var folder = _folderEntry.GetText().Trim();
        StartScan(folder);
    }

    private void StartScan(string folder)
    {
        _scanCancelToken?.Cancel();

        var cts = new CancellationTokenSource();
        _scanCancelToken = cts;
        _goButton!.Sensitive = false;
        StartScanUi(folder);

        _ = Task.Run(() => RunScan(folder, cts), cts.Token);
    }

    private void RunScan(string folder, CancellationTokenSource cts)
    {
        var reporter = CreateScanProgressReporter(cts);

        try
        {
            var scanResult = DuplicateScannerService.Scan(folder, reporter, cts.Token);
            if (cts.IsCancellationRequested || !IsCurrentScan(cts))
                return;

            RunOnUiThread(() =>
            {
                if (!IsCurrentScan(cts))
                    return;

                _progressBox.Finish();

                if (!scanResult.Success)
                {
                    _stack.VisibleChildName = PageSelect;
                    MessageBox.Alert(this, "Scan failed", scanResult.ErrorMessage ?? "Unknown error");
                    return;
                }

                ShowResults(scanResult.Value!);
            });
        }
        catch (OperationCanceledException)
        {
            // The scan was cancelled.
        }
        finally
        {
            RunOnUiThread(() =>
            {
                if (IsCurrentScan(cts))
                {
                    _scanCancelToken = null;
                    if (_goButton is not null)
                        _goButton.Sensitive = true;
                }

                cts.Dispose();
            });
        }
    }

    private Progress<ScanProgress> CreateScanProgressReporter(CancellationTokenSource cts) =>
        new(p =>
        {
            if (cts.IsCancellationRequested)
                return;

            RunOnUiThread(() =>
            {
                if (!IsCurrentScan(cts) || cts.IsCancellationRequested)
                    return;

                UpdateScanProgress(p.CurrentFolder, p.Step, p.ScannedFiles, p.DupsFound, p.TotalFilesEstimate);
            });
        });

    private bool IsCurrentScan(CancellationTokenSource cts) => ReferenceEquals(_scanCancelToken, cts);

    private async void BrowseButtonOnClicked(Button button, EventArgs eventArgs)
    {
        try
        {
            var result = await PickFolderAsync();
            if (!result.Success)
                return; // The user cancelled or closed the folder dialog.

            _folderEntry.SetText(result.Value!);
            _goButton?.GrabFocus();
        }
        catch (Exception e)
        {
            MessageBox.Alert(this, "Error", e.Message);
        }
    }

    private async Task<Result<string>> PickFolderAsync()
    {
        try
        {
            var dialog = FileDialog.New();
            dialog.Title = "Select a directory to scan";

            var folder = await dialog.SelectFolderAsync(this);
            var path = folder?.GetPath();

            return string.IsNullOrWhiteSpace(path)
                ? Result<string>.Fail("No folder was selected")
                : Result<string>.Ok(path);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(
                string.IsNullOrWhiteSpace(ex.Message) ? "Could not select a folder" : ex.Message);
        }
    }

    private Box BuildResultsPage()
    {
        var root = CreatePageContainer(Align.Fill);

        var topBar = Box.New(Orientation.Horizontal, UiConstants.ContentSpacing);
        var backButton = Button.NewWithLabel("   ←    "); //← Back
        backButton.OnClicked += (_, _) =>
        {
            HeightRequest = UiConstants.CompactWindowHeight;
            GetDefaultSize(out var w, out var _);
            SetDefaultSize(w, UiConstants.CompactWindowHeight);
            _stack.VisibleChildName = PageSelect;
            SetDefaultWidget(_browseButton);
        };

        var header = new Label
        {
            Label_ = " \t\t <b>Duplicate files found</b> (click to delete duplicates)",
            UseMarkup = true,
            Xalign = 0,
            Hexpand = true
        };

        topBar.Append(backButton);
        topBar.Append(header);

        var resultsScroll = new ScrolledWindow
        {
            Vexpand = true,
            Hexpand = true,
            VscrollbarPolicy = PolicyType.Automatic,
            HscrollbarPolicy = PolicyType.Never,
            Child = _resultsListBox
        };

        root.Append(topBar);
        root.Append(_resultStatsLabel);
        root.Append(resultsScroll);
        return root;
    }

    private void CancelScan()
    {
        var cts = _scanCancelToken;
        if (cts is null)
            return;

        RunOnUiThread(() =>
        {
            if (!IsCurrentScan(cts))
                return;

            _progressBox.Finish();
            _stack.VisibleChildName = PageSelect;
        });

        cts.Cancel();
    }

    private void StartScanUi(string folder)
    {
        _progressBox.Reset($"Scanning folder {folder}...", "0 files scanned\n0 dups found");
        _stack.VisibleChildName = PageScanning;
    }

    private void UpdateScanProgress(string currentFolder, int step, int scanned, int dupsFound, int total)
    {
        var fraction = total > 0 ? (double)scanned / total: 0;
        var header = $"Scanning {currentFolder} \t\t [Step {step}/2]...";
        var footer = $"\nFiles \t Scanned: {scanned} \t\t Duplicates: {dupsFound} \t\t Total:{total}";
        _progressBox.Update(fraction, header, footer);
    }

    private void ShowResults(IReadOnlyList<DuplicateGroup> results)
    {
        HeightRequest = UiConstants.ResultsWindowHeight;
        // Clear previous items
        while (_resultsListBox.GetFirstChild() is { } child)
            _resultsListBox.Remove(child);

        foreach (var item in results)
            _resultsListBox.Append(new DuplicateGroupRow(item));

        _stack.VisibleChildName = PageResults;
        SelectFirstResult();
    }

    private static Box CreatePageContainer(Align valign = Align.Center)
    {
        var box = Box.New(Orientation.Vertical, UiConstants.ContentSpacing);
        box.Valign = valign;
        box.MarginTop = UiConstants.PageMargin;
        box.MarginBottom = UiConstants.PageMargin;
        box.MarginStart = UiConstants.PageMargin;
        box.MarginEnd = UiConstants.PageMargin;
        return box;
    }
}
