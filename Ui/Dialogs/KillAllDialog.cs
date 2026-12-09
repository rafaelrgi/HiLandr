using Gtk;
using HiLandr.Core;
using HiLandr.Core.Services;
using HiLandr.Ui.Components;

namespace HiLandr.Ui.Dialogs;

public sealed record KillAllResult(DuplicateGroup Group, KeepResult Result, bool CompletedFully);

/// <summary>
/// Modal dialog that deletes all duplicates across groups, keeping one copy per group.
/// </summary>
public sealed class KillAllDialog : ProgressDialog
{
    public event Action<IReadOnlyList<KillAllResult>>? Completed;

    private readonly IReadOnlyList<DuplicateGroup> _groups;

    public KillAllDialog(Window parent, IReadOnlyList<DuplicateGroup> groups)
        : base(parent, "Killing duplicates...", "Killing duplicates...", $"0/{CountTargets(groups)} files",
            registerEscShortcut: false)
    {
        _groups = groups;
        SetDefaultSize(520, 180);
        SetChild(ProgressBox);
        OnShow += (_, _) => _ = RunAsync();
    }

    private async Task RunAsync()
    {
        var totalTargets = CountTargets(_groups);
        if (totalTargets == 0)
        {
            Close();
            return;
        }

        var ct = BeginOperation();
        ProgressBox.Reset("Killing duplicates...", $"0/{totalTargets} files");

        var progress = new Progress<(int Step, int Total, string FileName, int Deleted, int Failed)>(p =>
        {
            var fraction = p.Total > 0 ? (double)p.Step / p.Total : 0;
            ProgressBox.Update(
                fraction,
                $"Killing duplicates... [Step {p.Step}/{p.Total}]",
                $"{p.FileName}\nDeleted: {p.Deleted} \t Failed: {p.Failed}");
        });

        IReadOnlyList<KillAllResult> results = [];
        try
        {
            results = await Task.Run(() => RunDeleteAll(_groups, totalTargets, ct, progress), ct);
        }
        catch (OperationCanceledException)
        {
            // Cancellation before Task.Run started; no partial results to report.
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error in KillAllDialog: {ex}");
        }
        finally
        {
            EndOperation();

            try
            {
                if (results.Count > 0)
                    Completed?.Invoke(results);
            }
            catch (Exception ex)
            {
                _ = Console.Error.WriteLineAsync($"Error in KillAllDialog.Completed handler: {ex}");
            }

            Close();
        }
    }

    private static List<KillAllResult> RunDeleteAll(
        IReadOnlyList<DuplicateGroup> groups,
        int totalTargets,
        CancellationToken cancellationToken,
        IProgress<(int Step, int Total, string FileName, int Deleted, int Failed)> progress)
    {
        var results = new List<KillAllResult>(groups.Count);
        var step = 0;
        var deletedOverall = 0;
        var failedOverall = 0;

        foreach (var group in groups)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var keepPath = group.Files[0];
            var targets = Math.Max(0, group.Files.Count - 1);
            var baseStep = step;
            var baseDeleted = deletedOverall;
            var baseFailed = failedOverall;

            var groupProgress = new InlineProgress<DeleteProgress>(p =>
                progress.Report((baseStep + p.Step, totalTargets, p.FileName, baseDeleted + p.Deleted, baseFailed + p.Failed)));

            var result = DuplicateResolutionService.DeleteOthers(group.Files, keepPath, groupProgress, cancellationToken);

            step += targets;
            deletedOverall += result.Deleted;
            failedOverall += result.Failed;
            results.Add(new KillAllResult(group, result, CompletedFully: !cancellationToken.IsCancellationRequested));
        }

        return results;
    }

    private static int CountTargets(IReadOnlyList<DuplicateGroup> groups)
    {
        return groups.Sum(g => Math.Max(0, g.Files.Count - 1));
    }

    private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
