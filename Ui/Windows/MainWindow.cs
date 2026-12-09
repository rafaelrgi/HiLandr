using Gtk;
using HiLandr.Core;
using HiLandr.Core.Services;
using HiLandr.Ui.Components;
using HiLandr.Ui.Controllers;
using HiLandr.Ui.Dialogs;

namespace HiLandr.Ui.Windows;

/// <summary>
/// Main application window: wires selection, scanning and results pages.
/// </summary>
public sealed class MainWindow : ApplicationWindow
{
    private readonly Stack _stack;
    private readonly SelectFolderView _selectFolderView;
    private readonly ProgressBox _progressBox;
    private readonly ResultsView _resultsView;
    private readonly ScanController _scanController;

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

        _scanController = new ScanController(RunOnUiThread);
        _scanController.ProgressChanged += OnScanProgressChanged;
        _scanController.Completed += OnScanCompleted;
        _scanController.Failed += OnScanFailed;
        _scanController.Canceled += OnScanCanceled;
        _scanController.Finished += OnScanFinished;

        _selectFolderView = new SelectFolderView(this);
        _selectFolderView.ScanRequested += StartScan;

        _progressBox = new ProgressBox(this, "Scanning...", "0 files scanned\n0 dups found");
        _progressBox.CancelRequested += () => _scanController.Cancel();

        _resultsView = new ResultsView(this);
        _resultsView.BackRequested += ShowSelectPage;

        _stack.AddNamed(_selectFolderView, PageSelect);
        _stack.AddNamed(_progressBox, PageScanning);
        _stack.AddNamed(_resultsView, PageResults);

        OnShow += (_, _) => { _selectFolderView.FocusBrowse(); };

        _stack.VisibleChildName = PageSelect;
        SetChild(_stack);
    }

    private void StartScan(string folder)
    {
        _selectFolderView.SetBusy(true);
        _progressBox.Reset($"Scanning folder {folder}...", "0 files scanned\n0 dups found");
        _stack.VisibleChildName = PageScanning;

        _scanController.Start(folder);
    }

    private void OnScanProgressChanged(ScanProgress progress)
    {
        var stepFraction = progress.TotalFiles > 0 ? (double)progress.ProcessedFiles / progress.TotalFiles : 1.0;
        var fraction = (progress.Step - 1 + stepFraction) / 2.0;
        var phase = progress.Step == 1 ? "Scanning" : "Comparing";
        var header = $"{phase} {progress.CurrentFolder} \t\t [Step {progress.Step}/2]...";
        var footer = $"\nFiles \t {phase}: {progress.ProcessedFiles}/{progress.TotalFiles} \t\t Duplicates: {progress.DupsFound}";
        _progressBox.Update(fraction, header, footer);
    }

    private void OnScanCompleted(IReadOnlyList<DuplicateGroup> results)
    {
        _progressBox.Finish();
        ShowResults(results);
    }

    private void OnScanFailed(string errorMessage)
    {
        _stack.VisibleChildName = PageSelect;
        MessageBox.Alert(this, "Scan failed", errorMessage);
    }

    private void OnScanCanceled()
    {
        _progressBox.Finish();
        _stack.VisibleChildName = PageSelect;
    }

    private void OnScanFinished()
    {
        _selectFolderView.SetBusy(false);
    }

    private void ShowResults(IReadOnlyList<DuplicateGroup> results)
    {
        HeightRequest = UiConstants.ResultsWindowHeight;
        _resultsView.SetResults(results);
        _stack.VisibleChildName = PageResults;
    }

    private void ShowSelectPage()
    {
        HeightRequest = UiConstants.CompactWindowHeight;
        GetDefaultSize(out var w, out var _);
        SetDefaultSize(w, UiConstants.CompactWindowHeight);
        _stack.VisibleChildName = PageSelect;
        SetDefaultWidget(_selectFolderView.BrowseButton);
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
}
