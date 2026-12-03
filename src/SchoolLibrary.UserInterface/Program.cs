using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var dataFile = Path.Combine(AppContext.BaseDirectory, "data", "library.json");
        var services = AppServices.Create(dataFile);

        // TODO PB-13: първо LoginForm, след успешен вход – MainForm.
        // Пълното име е нужно, защото „Application“ съвпада с namespace SchoolLibrary.Application.
        System.Windows.Forms.Application.Run(new MainForm(services));
    }
}
