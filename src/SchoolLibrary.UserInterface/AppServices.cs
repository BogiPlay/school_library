using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.Infrastructure.Repositories;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.UserInterface;

/// <summary>
/// „Composition root“ – единственото място, където се свързват конкретните
/// класове. Формите получават готовите услуги и не знаят как се пазят данните.
/// </summary>
public sealed class AppServices
{
    public LibraryService Library { get; }

    public CatalogService Catalog { get; }

    public ReaderService Readers { get; }

    public AuthService Auth { get; }

    /// <summary>Път до файла с данни – показва се на потребителя при проблем.</summary>
    public string DataFilePath { get; }

    private AppServices(LibraryService library, CatalogService catalog, ReaderService readers, AuthService auth, string dataFilePath)
    {
        Library = library;
        Catalog = catalog;
        Readers = readers;
        Auth = auth;
        DataFilePath = dataFilePath;
    }

    /// <summary>Създава всички услуги и зарежда данните.</summary>
    /// <exception cref="SchoolLibrary.Application.Abstractions.DataStoreException">Файлът с данни е повреден или недостъпен.</exception>
    public static AppServices Create(string dataFilePath)
    {
        var store = new JsonDataStore(dataFilePath);
        store.Load();

        var clock = new SystemClock();
        var books = new BookRepository(store);
        var copies = new BookCopyRepository(store);
        var readers = new ReaderRepository(store);
        var loans = new LoanRepository(store);
        var users = new UserRepository(store);

        return new AppServices(
            new LibraryService(books, copies, readers, loans, store, clock, new LibraryRules()),
            new CatalogService(books, copies, loans, store, clock),
            new ReaderService(readers, store),
            new AuthService(users),
            dataFilePath);
    }

    /// <summary>
    /// Данните се пазят в профила на потребителя (%LOCALAPPDATA%\SchoolLibrary),
    /// където приложението винаги има право да пише.
    /// </summary>
    public static string DefaultDataFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SchoolLibrary",
            "library.json");
}
