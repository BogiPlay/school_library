using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        AppServices services;
        try
        {
            services = AppServices.Create(AppServices.DefaultDataFilePath());
        }
        catch (DataStoreException ex)
        {
            MessageBox.Show(ex.Message, "Училищна библиотека", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // TODO PB-13: първо LoginForm, след успешен вход – MainForm.
        // Пълното име е нужно, защото „Application“ съвпада с namespace SchoolLibrary.Application.
        System.Windows.Forms.Application.Run(new MainForm(services));
    }
}
