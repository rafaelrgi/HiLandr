using System.Diagnostics;
using Gtk;

namespace HiLandr.Ui;

/// <summary>
/// Shared helpers for building GTK widgets.
/// </summary>
public static class UiUtils
{
    /// <summary>
    /// Registers an <c>Escape</c> shortcut in the window to activate the specified button
    /// </summary>
    /// <remarks>
    /// Should be called only once per window; repeated calls add another shortcut controller.
    /// </remarks>
    /// <param name="parent">Window where the shortcut will be registered</param>
    /// <param name="button">Button that will be activated when Esc key is pressed</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="parent"/> or <paramref name="button"/> is <c>null</c>
    /// </exception>
    public static void AddEscShortcut(Window parent, Button button)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(button);

        var esc = Shortcut.New
        (
            ShortcutTrigger.ParseString("Escape"),
            CallbackAction.New((_, _) =>
            {
                button.Activate();
                return true;
            })
        );
        var shortcutController = ShortcutController.New();
        shortcutController.Scope = ShortcutScope.Local;
        shortcutController.AddShortcut(esc);
        parent.AddController(shortcutController);
    }

    /// <summary>
    /// Creates a standard Cancel button, optionally with an <c>Escape</c> shortcut on the given window.
    /// </summary>
    /// <param name="parent">Window that owns the shortcut.</param>
    /// <param name="cancelButtonOnClicked">Handler invoked when the button is clicked or <c>Escape</c> is pressed.</param>
    /// <param name="registerEscShortcut">Whether to register the <c>Escape</c> shortcut on <paramref name="parent"/>.</param>
    /// <returns>A configured <see cref="Button"/> ready to be appended to a container.</returns>
    public static Button CreateCancelButton(
        Window parent,
        GObject.SignalHandler<Gtk.Button> cancelButtonOnClicked,
        bool registerEscShortcut = true)
    {
        var button = Button.NewWithLabel("    Cancel    ");
        if (registerEscShortcut)
            AddEscShortcut(parent, button);
        button.OnClicked += cancelButtonOnClicked;
        return button;
    }

    [Conditional("_DELAY_")]
    public static void Delay(int ms)
    {
        Thread.Sleep(ms);
    }

    /// <summary>
    /// Silences the GTK warning about a scrollbar slider reporting a negative minimum size.
    /// </summary>
    /// <remarks>
    /// Some themes (Breeze, for example) give the scrollbar slider negative margins larger than its minimum size, so GTK logs
    /// <c>GtkGizmo (slider) reported min width -2, but sizes must be >= 0</c> when a scrollbar is first measured.
    /// Must be called after GTK is initialized (e.g. from <c>Application.OnActivate</c>).
    /// </remarks>
    public static void InstallScrollbarSliderWorkaround()
    {
        var provider = CssProvider.New();
        provider.LoadFromString(
            """
            scrollbar.vertical slider { min-width: 8px; }
            scrollbar.horizontal slider { min-height: 8px; }
            """);

        // 600 is GTK_STYLE_PROVIDER_PRIORITY_APPLICATION: overrides the theme, keeps user CSS on top.
        StyleContext.AddProviderForDisplay(Gdk.Display.GetDefault()!, provider, 600);
    }
}
