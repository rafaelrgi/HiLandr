using Gtk;

using ApplicationFlags = Gio.ApplicationFlags;

var app = Application.New("org.rgi.hilandr", ApplicationFlags.FlagsNone);

app.OnActivate += (sender, args) =>
{
    var window = ApplicationWindow.New((Application)sender);
    window.Title = "HiLandr - There can be only one";
    window.SetDefaultSize(420, 220);

    var box = Box.New(Orientation.Vertical, 12);
    box.MarginTop = 24;
    box.MarginBottom = 24;
    box.MarginStart = 24;
    box.MarginEnd = 24;

    var label = Label.New("HiLandr - There can be only one");
    var button = Button.NewWithLabel("Click the button!");

    var count = 0;
    button.OnClicked += (_, _) =>
    {
        count++;
        label.SetText($"Counting {count} ...");
    };

    box.Append(label);
    box.Append(button);

    window.SetChild(box);
    window.Present();
};

return app.RunWithSynchronizationContext(args);
