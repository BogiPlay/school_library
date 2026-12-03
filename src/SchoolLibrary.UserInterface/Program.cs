using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.Infrastructure.Storage;
using SchoolLibrary.UserInterface.Forms;

namespace SchoolLibrary.UserInterface;

internal static class Program
{
    private const string AppTitle = "Училищна библиотека";

    /// <param name="args">
    /// <c>--demo</c> – работи с демонстрационните данни (отделна папка, реалните данни не се пипат);
    /// <c>--demo --reset</c> – зарежда наново демонстрационните данни преди старта.
    /// </param>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Неочаквана грешка в екран не трябва да затваря програмата без обяснение.
        // Пълното име е нужно, защото „Application“ съвпада с namespace SchoolLibrary.Application.
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);

        var demo = args.Contains("--demo", StringComparer.OrdinalIgnoreCase);
        var resetDemo = demo && args.Contains("--reset", StringComparer.OrdinalIgnoreCase);
        var dataFilePath = demo ? DemoData.DefaultDemoFilePath() : LibraryApp.DefaultDataFilePath();

        // Само един прозорец върху едни и същи данни (DEF-01).
        DataFileLock fileLock;
        try
        {
            fileLock = DataFileLock.Acquire(dataFilePath);
        }
        catch (DataStoreException ex)
        {
            MessageBox.Show(ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (resetDemo)
        {
            DemoData.Reset(dataFilePath);
        }

        var store = new JsonDataStore(dataFilePath);
        if (!TryLoadData(store))
        {
            fileLock.Dispose();
            return;
        }

        if (demo && store.Data.Books.Count == 0)
        {
            DemoData.Seed(store, DateOnly.FromDateTime(DateTime.Now));
        }

        using var app = LibraryApp.Create(store, fileLock: fileLock);

        // TODO PB-13: първо LoginForm, след успешен вход – MainForm.
        System.Windows.Forms.Application.Run(new MainForm(app, demo));
    }

    /// <summary>
    /// Зарежда данните. Ако файлът е повреден, предлага възстановяване от резервното копие.
    /// Програмата НЕ започва с празни данни върху повреден файл, за да не го презапише.
    /// </summary>
    private static bool TryLoadData(JsonDataStore store)
    {
        try
        {
            store.Load();
            return true;
        }
        catch (DataStoreException loadError)
        {
            if (!store.HasBackup)
            {
                MessageBox.Show(
                    $"{loadError.Message}\n\nНяма резервно копие. Програмата ще се затвори, без да променя файла.\n" +
                    "Обърнете се към администратора или възстановете файла от ваш архив.",
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            var answer = MessageBox.Show(
                $"{loadError.Message}\n\nИма резервно копие от {File.GetLastWriteTime(store.BackupFilePath):dd.MM.yyyy HH:mm}. " +
                "То съдържа данните преди последната промяна.\n\nДа се възстанови ли резервното копие?",
                AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return false;
            }

            try
            {
                var damagedCopy = store.RestoreFromBackup();
                MessageBox.Show(
                    "Данните са възстановени от резервното копие." +
                    (damagedCopy is null ? string.Empty : $"\nПовреденият файл е запазен като:\n{damagedCopy}"),
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            catch (DataStoreException restoreError)
            {
                MessageBox.Show(restoreError.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }

    private static void ShowUnexpectedError(Exception ex)
    {
        var message = ex is DataStoreException
            ? ex.Message
            : $"Възникна неочаквана грешка. Последната операция може да не е изпълнена.\n\n{ex.Message}";
        MessageBox.Show(message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
