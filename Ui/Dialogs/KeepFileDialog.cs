using Gtk;
using HiLandr.Core;
using HiLandr.Core.Services;
using HiLandr.Ui.Components;

namespace HiLandr.Ui.Dialogs;

/// <summary>
/// Modal dialog that lets the user choose which duplicate copy to keep and trashes the others.
/// </summary>
public sealed class KeepFileDialog : Window
{
    public sealed record KeepResult(
        int Deleted,
        int Failed
    );

    private sealed record DeleteProgress(
        int Step,
        int Total,
        string FileName,
        int Deleted,
        int Failed
    );

    public event Action<KeepResult>? Resolved;

    private const string PageSelect = "select";
    private const string PageDeleting = "deleting";

    private readonly Stack _stack;
    private readonly ProgressBox _progressBox;
    private readonly List<(string Path, CheckButton Option)> _checks = [];
    private CancellationTokenSource? _deleteCts;
    private bool _busy;

    public KeepFileDialog(Window parent, DuplicateGroup group)
    {
        TransientFor = parent;
        Modal = true;
        Title = "Select a file to keep";
        SetDefaultSize(UiConstants.KeepDialogWidth, UiConstants.KeepDialogHeight);

        var root = CreateRootBox();
        root.Append(CreateHeader(group));
        root.Append(CreateOptionsList(group));
        root.Append(CreateFooter());
        root.Append(CreateActionsBar());

        _progressBox = new ProgressBox(this, "Deleting duplicates...", "0 files deleted", registerEscShortcut: false);
        _progressBox.CancelRequested += CancelDelete;

        _stack = new Stack
        {
            TransitionType = StackTransitionType.Crossfade,
            TransitionDuration = 150
        };
        _stack.AddNamed(root, PageSelect);
        _stack.AddNamed(_progressBox, PageDeleting);
        _stack.VisibleChildName = PageSelect;
        SetChild(_stack);

        // Treat the window close button like Cancel while deleting.
        OnCloseRequest += (_, _) =>
        {
            if (!_busy)
                return false;

            CancelDelete();
            return true; // keep the window alive; the deletion callback will close it
        };
    }

    private Box CreateActionsBar()
    {
        var actions = Box.New(Orientation.Horizontal, UiConstants.ActionBarSpacing);
        actions.Halign = Align.End;

        var openBtn = Button.NewWithLabel(" Open selected ");
        openBtn.MarginEnd = 64;
        openBtn.OnClicked += OpenFileButtonOnClicked;

        var cancelBtn = UiUtils.CreateCancelButton(this, CancelButtonOnClicked);
        SetDefaultWidget(cancelBtn);

        var confirmBtn = Button.NewWithLabel(" Kill duplicates ");
        confirmBtn.MarginEnd = UiConstants.ConfirmButtonMarginEnd;
        confirmBtn.OnClicked += ConfirmButtonOnClicked;

        actions.Append(openBtn);
        actions.Append(cancelBtn);
        actions.Append(confirmBtn);
        OnShow += (_, _) => cancelBtn.GrabFocus();
        return actions;
    }

    // Fire-and-forget: OnConfirm handles its own exceptions.
    private void ConfirmButtonOnClicked(Button sender, EventArgs args) => _ = OnConfirm(sender);

    private void CancelButtonOnClicked(Button sender, EventArgs args)
    {
        if (_busy)
        {
            CancelDelete();
            return;
        }

        Close();
    }

    private void OpenFileButtonOnClicked(Button sender, EventArgs args)
    {
        var selected = _checks.Find(c => c.Option.Active);
        if (string.IsNullOrWhiteSpace(selected.Path))
            return;

        var uri = Gio.Functions.FileNewForPath(selected.Path).GetUri();
        var context = Gdk.Display.GetDefault()?.GetAppLaunchContext();
        Gio.Functions.AppInfoLaunchDefaultForUri(uri, context!);
    }

    private void CancelDelete() => _deleteCts?.Cancel();

    private Result<string> ValidateKeepSelection()
    {
        if (_checks.Count < 2)
            return Result<string>.Fail("At least two files are required.");

        var keepPath = _checks.Find(c => c.Option.Active).Path;
        if (string.IsNullOrWhiteSpace(keepPath))
            return Result<string>.Fail("Select the file you want to keep.");

        return File.Exists(keepPath)
            ? Result<string>.Ok(keepPath)
            : Result<string>.Fail($"The selected file no longer exists: '{keepPath}'");
    }

    private async Task OnConfirm(Button confirmBtn)
    {
        var deletionStarted = false;

        try
        {
            var keepSelection = ValidateKeepSelection();
            if (!keepSelection.Success)
            {
                MessageBox.Alert(this, "Invalid selection", keepSelection.ErrorMessage ?? "Invalid selection.");
                return;
            }

            var keepPath = keepSelection.Value!;

            _busy = true;
            deletionStarted = true;
            confirmBtn.Sensitive = false;

            var paths = _checks
                .Select(c => c.Path)
                .Where(p => p != keepPath)
                .ToArray();

            _deleteCts = new CancellationTokenSource();
            var cts = _deleteCts;

            _progressBox.Reset("Deleting duplicates...", "0 files deleted");
            _stack.VisibleChildName = PageDeleting;

            var reporter = new Progress<DeleteProgress>(p =>
            {
                _progressBox.Update(
                    p.Total > 0 ? (double)p.Step / p.Total : 0,
                    $"Deleting duplicates... [Step {p.Step}/{p.Total}]",
                    $"{p.FileName}\nDeleted: {p.Deleted} \t Failed: {p.Failed}");
            });

            var result = await Task.Run(() => KillDuplicates(paths, reporter, cts.Token), cts.Token);

            try
            {
                Resolved?.Invoke(result);
            }
            catch (Exception ex)
            {
                _ = Console.Error.WriteLineAsync($"Error in Resolved handler: {ex}");
            }
        }
        catch (OperationCanceledException)
        {
            // The deletion was cancelled; no result is reported.
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error in OnConfirm: {ex}");
        }
        finally
        {
            if (deletionStarted)
            {
                _progressBox.Finish();
                _deleteCts?.Dispose();
                _deleteCts = null;
                _busy = false;
                confirmBtn.Sensitive = true;
                _stack.VisibleChildName = PageSelect;
                Close();
            }
        }
    }

    private static KeepResult KillDuplicates(
        string[] paths,
        IProgress<DeleteProgress> progress,
        CancellationToken token)
    {
        var deleted = 0;
        var failed = 0;

        for (var i = 0; i < paths.Length; i++)
        {
            if (token.IsCancellationRequested)
                return new KeepResult(deleted, failed);

            var path = paths[i];
            if (!File.Exists(path))
                continue;

            var result = TrashService.MoveToTrash(path);
            if (result.Success)
                deleted++;
            else
            {
                failed++;
                _ = Console.Error.WriteLineAsync($"Error deleting '{path}': {result.ErrorMessage}");
            }

            progress.Report(new DeleteProgress(i + 1, paths.Length, Path.GetFileName(path), deleted, failed));

            UiUtils.Delay(512);
        }

        return new KeepResult(deleted, failed);
    }

    private ScrolledWindow CreateOptionsList(DuplicateGroup group)
    {
        CheckButton? groupLeader = null;
        var listBox = Box.New(Orientation.Vertical, 6);
        listBox.MarginStart = UiConstants.ContentSpacing;

        for (var i = 0; i < group.Files.Count; i++)
        {
            var path = group.Files[i];
            var radio = CheckButton.New();
            radio.Child = CreateOptionLabel(path);
            radio.TooltipText = path;

            if (groupLeader is null)
                groupLeader = radio;
            else
                radio.SetGroup(groupLeader);

            if (i == 0)
                radio.Active = true;

            _checks.Add((path, radio));
            listBox.Append(radio);
        }

        var scroll = new ScrolledWindow
        {
            Vexpand = true,
            Hexpand = true,
            Child = listBox
        };
        return scroll;
    }

    private static Label CreateOptionLabel(string path)
    {
        var fileName = GLib.Functions.MarkupEscapeText(Path.GetFileName(path), -1);
        var directory = GLib.Functions.MarkupEscapeText(Path.GetDirectoryName(path) ?? string.Empty, -1);

        var label = Label.New($"<b>{fileName}</b>\n<span foreground=\"#888\">{directory}</span>");
        label.UseMarkup = true;
        label.Xalign = 0;
        label.Ellipsize = Pango.EllipsizeMode.Middle;
        return label;
    }

    private static Label CreateFooter()
    {
        var label = new Label
        {
            Label_ = "*The killed duplicates will be sent to the system Trash",
            Wrap = true,
            Xalign = 0,
            Vexpand = false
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

    private static Label CreateHeader(DuplicateGroup group)
    {
        var size = FileUtils.FormatSize(group.SizeBytes);
        var header = Label.New(
            $"<b>Which copy do you want to keep?</b> " +
            $"<span foreground=\"#888\">({size} each — others will be killed*)</span>");
        header.UseMarkup = true;
        header.Xalign = 0;
        header.Wrap = true;
        header.TooltipText = FileUtils.FormatSizeInBytes(group.SizeBytes);
        return header;
    }
}
