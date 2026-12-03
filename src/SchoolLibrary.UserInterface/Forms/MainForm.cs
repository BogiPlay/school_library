namespace SchoolLibrary.UserInterface.Forms;

/// <summary>
/// Главен прозорец: лява навигация и област за съдържание – същата
/// подредба като в прототипа (prototype/index.html, docs/06_interface_prototype.md).
/// </summary>
public class MainForm : Form
{
    private readonly AppServices _services;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(24) };

    private static readonly (string Title, string Placeholder)[] Sections =
    {
        ("Начало", "Обобщение: налични, заети и просрочени екземпляри (PB-11)."),
        ("Каталог", "Търсене и управление на книги и екземпляри (PB-03, PB-05, PB-06)."),
        ("Читатели", "Регистър на учениците и учителите (PB-04)."),
        ("Заемания", "Ново заемане и приемане на връщане (PB-07 – PB-10)."),
        ("Справки", "Справки за налични, заети и просрочени (PB-11)."),
    };

    public MainForm(AppServices services)
    {
        _services = services;

        Text = "Училищна библиотека";
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 180,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(8),
        };

        foreach (var (title, placeholder) in Sections)
        {
            var button = new Button { Text = title, Width = 160, Height = 40 };
            button.Click += (_, _) => ShowSection(title, placeholder);
            navigation.Controls.Add(button);
        }

        Controls.Add(_content);
        Controls.Add(navigation);

        ShowSection(Sections[0].Title, Sections[0].Placeholder);
    }

    /// <summary>
    /// Временно показва заглавие и описание. Всяка секция ще бъде заменена
    /// от собствен UserControl (CatalogView, ReadersView, LoansView…).
    /// </summary>
    private void ShowSection(string title, string placeholder)
    {
        _content.Controls.Clear();
        _content.Controls.Add(new Label
        {
            Text = $"{title}\n\n{placeholder}\n\n(Предстои реализация.)",
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, 12),
        });
    }
}
