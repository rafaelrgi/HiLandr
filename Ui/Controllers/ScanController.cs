using HiLandr.Core;
using HiLandr.Core.Services;

namespace HiLandr.Ui.Controllers;

/// <summary>
/// Coordinates duplicate scans: cancellation, background execution and progress reporting.
/// Callbacks are dispatched to the UI thread.
/// </summary>
public sealed class ScanController
{
    private readonly Action<Action> _dispatchToUi;
    private CancellationTokenSource? _scanCancelToken;

    public ScanController(Action<Action> dispatchToUi)
    {
        _dispatchToUi = dispatchToUi;
    }

    /// <summary>Raised on the UI thread when scan progress changes.</summary>
    public event Action<ScanProgress>? ProgressChanged;

    /// <summary>Raised on the UI thread when a scan completes successfully.</summary>
    public event Action<IReadOnlyList<DuplicateGroup>>? Completed;

    /// <summary>Raised on the UI thread when a scan fails.</summary>
    public event Action<string>? Failed;

    /// <summary>Raised on the UI thread when the current scan was canceled by request.</summary>
    public event Action? Canceled;

    /// <summary>Raised on the UI thread when the current scan run ends (success, failure or cancellation).</summary>
    public event Action? Finished;

    public void Start(string folder)
    {
        _scanCancelToken?.Cancel();

        var cts = new CancellationTokenSource();
        _scanCancelToken = cts;

        _ = Task.Run(() => RunScan(folder, cts), cts.Token);
    }

    public void Cancel()
    {
        var cts = _scanCancelToken;
        if (cts is null)
            return;

        _dispatchToUi(() =>
        {
            if (!IsCurrentScan(cts))
                return;

            Canceled?.Invoke();
        });

        cts.Cancel();
    }

    private void RunScan(string folder, CancellationTokenSource cts)
    {
        var reporter = CreateScanProgressReporter(cts);

        try
        {
            var scanResult = DuplicateScannerService.Scan(folder, reporter, cts.Token);
            if (cts.IsCancellationRequested || !IsCurrentScan(cts))
                return;

            _dispatchToUi(() =>
            {
                if (!IsCurrentScan(cts))
                    return;

                if (!scanResult.Success)
                {
                    Failed?.Invoke(scanResult.ErrorMessage ?? "Unknown error");
                    return;
                }

                Completed?.Invoke(scanResult.Value!);
            });
        }
        catch (OperationCanceledException)
        {
            // The scan was cancelled
        }
        finally
        {
            _dispatchToUi(() =>
            {
                if (!IsCurrentScan(cts))
                    return;

                _scanCancelToken = null;
                Finished?.Invoke();
                cts.Dispose();
            });
        }
    }

    private Progress<ScanProgress> CreateScanProgressReporter(CancellationTokenSource cts)
    {
        return new Progress<ScanProgress>(p =>
        {
            if (cts.IsCancellationRequested)
                return;

            _dispatchToUi(() =>
            {
                if (!IsCurrentScan(cts) || cts.IsCancellationRequested)
                    return;

                ProgressChanged?.Invoke(p);
            });
        });
    }

    private bool IsCurrentScan(CancellationTokenSource cts) => ReferenceEquals(_scanCancelToken, cts);
}
