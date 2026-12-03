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

    public MainForm(AppServices services)
    {
        Text = "Училищна библиотека";
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;

        var sections = new (string Title, Func<Control> CreateView)[]
        {
            ("Начало", () => Placeholder("Начало", "Обобщение: налични, заети и просрочени екземпляри (PB-11).")),
            ("Каталог", () => new CatalogView(services.Catalog)),
            ("Читатели", () => new ReadersView(services.Readers, services.Library)),
            ("Заемания", () => new LoansView(services.Library, services.Catalog, services.Readers)),
            ("Справки", () => Placeholder("Справки", "Справки за налични, заети и просрочени (PB-11).")),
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

        // Каталогът е най-използваният екран, затова се отваря първи.
        ShowSection(_navigationButtons[1], sections[1].CreateView);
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

    private static Control Placeholder(string title, string description) => new Label
    {
        Text = $"{title}\n\n{description}\n\n(Предстои реализация.)",
        Font = new Font(SystemFonts.DefaultFont.FontFamily, 12),
    };
}
