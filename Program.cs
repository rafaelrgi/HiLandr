using Gtk;
using HiLandr.Ui;
using HiLandr.Ui.Windows;
using ApplicationFlags = Gio.ApplicationFlags;

var app = Application.New("org.rgi.hilandr", ApplicationFlags.FlagsNone);
Gtk.Window.SetDefaultIconName("yast-kernel"); // TODO: set app icon

MainWindow? window = null;

app.OnActivate += (sender, _) =>
{
    if (sender is not Application gtkApp)
        return;

    UiUtils.InstallScrollbarSliderWorkaround();
    window ??= new MainWindow(gtkApp);
    window.Present();
};

return app.RunWithSynchronizationContext(args);
