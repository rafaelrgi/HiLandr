using Gtk;
using HiLandr.Core;

namespace HiLandr.Ui.Components;

/// <summary>
/// A list box row representing one duplicate group: its first file name,
/// a "duplicates" caption and the size shared by every file in the group.
/// </summary>
public sealed class DuplicateGroupRow : ListBoxRow
{
    /// <summary>
    /// The group represented by this row, exposed so callers can act on it
    /// when the row is activated.
    /// </summary>
    public DuplicateGroup Group { get; }

    /// <summary>
    /// Creates a row for the given duplicate group.
    /// </summary>
    /// <param name="group">The duplicate group to display.</param>
    public DuplicateGroupRow(DuplicateGroup group)
    {
        Group = group;

        var firstPath = group.Files[0];

        var rowBox = CreateRootBox();
        var titleBox = CreateTitleBox(firstPath);
        var badgeLabel = CreateBadgeLabel(group.SizeBytes);

        rowBox.Append(titleBox);
        rowBox.Append(badgeLabel);
        SetChild(rowBox);
    }

    private static Label CreateBadgeLabel(long bytes)
    {
        var sizeLabel = FileUtils.FormatSize(bytes);
        var badgeLabel = Label.New($"[{sizeLabel}]");
        badgeLabel.Xalign = 1;
        badgeLabel.TooltipText = FileUtils.FormatSizeInBytes(bytes);
        return badgeLabel;
    }

    private Box CreateTitleBox(string path)
    {
        var fileName = Path.GetFileName(path);

        var titleBox = Box.New(Orientation.Horizontal, UiConstants.TitleCaptionSpacing);
        titleBox.Hexpand = true;

        var nameLabel = Label.New($"<b>{GLib.Functions.MarkupEscapeText(fileName, -1)}</b>");
        nameLabel.UseMarkup = true;
        nameLabel.Xalign = 0;
        nameLabel.Hexpand = true;
        nameLabel.Ellipsize = Pango.EllipsizeMode.Middle;
        nameLabel.TooltipText = path;

        var captionLabel = Label.New($"{Group.Files.Count-1} duplicates");
        captionLabel.AddCssClass("dim-label");
        titleBox.Append(nameLabel);
        titleBox.Append(captionLabel);
        return titleBox;
    }

    private static Box CreateRootBox()
    {
        var rowBox = Box.New(Orientation.Horizontal, UiConstants.ContentSpacing);
        rowBox.MarginTop = UiConstants.RowVerticalMargin;
        rowBox.MarginBottom = UiConstants.RowVerticalMargin;
        rowBox.MarginStart = UiConstants.RowHorizontalMargin;
        rowBox.MarginEnd = UiConstants.RowHorizontalMargin;
        return rowBox;
    }
}
