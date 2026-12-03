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

    private AppServices(LibraryService library, CatalogService catalog, ReaderService readers, AuthService auth)
    {
        Library = library;
        Catalog = catalog;
        Readers = readers;
        Auth = auth;
    }

    public static AppServices Create(string dataFilePath)
    {
        var store = new JsonDataStore(dataFilePath);
        // TODO PB-02: store.Load();

        var books = new BookRepository(store);
        var copies = new BookCopyRepository(store);
        var readers = new ReaderRepository(store);
        var loans = new LoanRepository(store);
        var users = new UserRepository(store);

        return new AppServices(
            new LibraryService(books, copies, readers, loans, store, new SystemClock(), new LibraryRules()),
            new CatalogService(books, copies, loans, store),
            new ReaderService(readers, store),
            new AuthService(users));
    }
}
