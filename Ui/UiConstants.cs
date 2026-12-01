namespace HiLandr.Ui;

/// <summary>
/// Shared layout values used by the GTK widgets.
/// </summary>
public static class UiConstants
{
    /// <summary>
    /// Height used by compact windows and by the main window when showing the select page.
    /// </summary>
    public const int CompactWindowHeight = 160;

    /// <summary>
    /// Default width of the main window.
    /// </summary>
    public const int MainWindowWidth = 680;

    /// <summary>
    /// Spacing between the folder entry and the buttons on the select page.
    /// </summary>
    public const int SelectRowSpacing = 8;

    /// <summary>
    /// Height used by the main window when showing duplicate results.
    /// </summary>
    public const int ResultsWindowHeight = 720;

    /// <summary>
    /// Default width of the keep-file dialog.
    /// </summary>
    public const int KeepDialogWidth = 620;

    /// <summary>
    /// Default height of the keep-file dialog.
    /// </summary>
    public const int KeepDialogHeight = 480;

    /// <summary>
    /// Spacing between the buttons in the keep-file dialog action bar.
    /// </summary>
    public const int ActionBarSpacing = 10;

    /// <summary>
    /// Trailing margin of the confirm button in the keep-file dialog.
    /// </summary>
    public const int ConfirmButtonMarginEnd = 6;

    /// <summary>
    /// Margin around the content of a full page, such as the scan progress view.
    /// </summary>
    public const int PageMargin = 24;

    /// <summary>
    /// Margin around the root box of a modal dialog.
    /// </summary>
    public const int DialogMargin = 20;

    /// <summary>
    /// Vertical margin applied to each duplicate group row.
    /// </summary>
    public const int RowVerticalMargin = 8;

    /// <summary>
    /// Horizontal margin applied to each duplicate group row.
    /// </summary>
    public const int RowHorizontalMargin = 12;

    /// <summary>
    /// Spacing between child widgets inside a vertical or horizontal box.
    /// </summary>
    public const int ContentSpacing = 12;

    /// <summary>
    /// Spacing between the file name and its caption in a duplicate group row.
    /// </summary>
    public const int TitleCaptionSpacing = 6;
}
