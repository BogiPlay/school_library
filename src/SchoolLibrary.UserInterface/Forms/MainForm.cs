using System.Reflection;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.UserInterface.Views;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>
/// Главен прозорец: лява навигация и област за съдържание – същата
/// подредба като в прототипа (prototype/index.html, docs/06_interface_prototype.md).
/// </summary>
public class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(24) };
    private readonly List<Button> _navigationButtons = new();

    public MainForm(LibraryApp app, bool demoMode = false)
    {
        Text = demoMode
            ? $"Училищна библиотека {AppVersion} – ДЕМОНСТРАЦИЯ (примерни данни)"
            : $"Училищна библиотека {AppVersion}";
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;

        var sections = new (string Title, Func<Control> CreateView)[]
        {
            ("Начало", () => new HomeView(app.Library)),
            ("Каталог", () => new CatalogView(app.Catalog)),
            ("Читатели", () => new ReadersView(app.Readers, app.Library)),
            ("Заемания", () => new LoansView(app.Library, app.Catalog, app.Readers)),
            ("Справки", () => Placeholder("Справки", "Подробни списъци и експорт на справки (PB-11, PB-19).")),
        };

        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 180,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(8),
            BackColor = SystemColors.ControlLight,
        };

        foreach (var (title, createView) in sections)
        {
            var button = new Button { Text = title, Width = 160, Height = 40, FlatStyle = FlatStyle.Flat };
            button.Click += (_, _) => ShowSection(button, createView);
            _navigationButtons.Add(button);
            navigation.Controls.Add(button);
        }

        Controls.Add(_content);
        Controls.Add(navigation);

        // Началният екран показва веднага дали има просрочени заемания.
        ShowSection(_navigationButtons[0], sections[0].CreateView);
    }

    private void ShowSection(Button selectedButton, Func<Control> createView)
    {
        foreach (var button in _navigationButtons)
        {
            var isSelected = button == selectedButton;
            button.BackColor = isSelected ? SystemColors.Highlight : SystemColors.Control;
            button.ForeColor = isSelected ? SystemColors.HighlightText : SystemColors.ControlText;
        }

        var oldViews = _content.Controls.Cast<Control>().ToList();
        _content.Controls.Clear();
        foreach (var old in oldViews)
        {
            old.Dispose();
        }

        var view = createView();
        view.Dock = DockStyle.Fill;
        _content.Controls.Add(view);
    }

    /// <summary>Версията от Directory.Build.props, напр. „1.0.0-rc1“ (без хеша на commit-а).</summary>
    private static string AppVersion =>
        typeof(MainForm).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? string.Empty;

    private static Control Placeholder(string title, string description) => new Label
    {
        Text = $"{title}\n\n{description}\n\n(Предстои реализация.)",
        Font = new Font(SystemFonts.DefaultFont.FontFamily, 12),
    };
}
