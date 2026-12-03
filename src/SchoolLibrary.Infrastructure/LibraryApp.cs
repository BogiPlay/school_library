using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain;
using SchoolLibrary.Infrastructure.Repositories;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure;

/// <summary>
/// Интеграция на модулите „Книги“, „Читатели“ и „Заемания“ върху общо хранилище.
/// Това е единственото място, където се свързват конкретните класове („composition root“).
/// Използва се от програмата и от системните тестове, така че тестовете проверяват
/// същата конфигурация, с която работи библиотекарят.
/// </summary>
public sealed class LibraryApp : IDisposable
{
    private readonly DataFileLock? _fileLock;

    private LibraryApp(JsonDataStore store, IClock clock, LibraryRules rules, DataFileLock? fileLock)
    {
        _fileLock = fileLock;
        Store = store;
        Clock = clock;
        Rules = rules;

        var books = new BookRepository(store);
        var copies = new BookCopyRepository(store);
        var readers = new ReaderRepository(store);
        var loans = new LoanRepository(store);
        var users = new UserRepository(store);

        Catalog = new CatalogService(books, copies, loans, store, clock);
        Readers = new ReaderService(readers, loans, store);
        Library = new LibraryService(books, copies, readers, loans, store, clock, rules);
        Auth = new AuthService(users);
    }

    /// <summary>Модул „Книги“.</summary>
    public CatalogService Catalog { get; }

    /// <summary>Модул „Читатели“.</summary>
    public ReaderService Readers { get; }

    /// <summary>Модул „Заемания“ – заемане, връщане, просрочия и справки.</summary>
    public LibraryService Library { get; }

    public AuthService Auth { get; }

    public JsonDataStore Store { get; }

    public IClock Clock { get; }

    public LibraryRules Rules { get; }

    public string DataFilePath => Store.FilePath;

    /// <summary>
    /// Заключва файла с данни за този прозорец, зарежда го и сглобява всички модули.
    /// Заключването се освобождава с <see cref="Dispose"/>.
    /// </summary>
    /// <exception cref="DataStoreException">Файлът е повреден, недостъпен или вече отворен в друг прозорец.</exception>
    public static LibraryApp Open(string dataFilePath, IClock? clock = null, LibraryRules? rules = null)
    {
        var fileLock = DataFileLock.Acquire(dataFilePath);
        try
        {
            var store = new JsonDataStore(dataFilePath);
            store.Load();
            return Create(store, clock, rules, fileLock);
        }
        catch
        {
            fileLock.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Сглобява модулите върху вече заредено (или възстановено) хранилище.
    /// Ако е подадено заключване, приложението го освобождава при <see cref="Dispose"/>.
    /// </summary>
    public static LibraryApp Create(JsonDataStore loadedStore, IClock? clock = null, LibraryRules? rules = null, DataFileLock? fileLock = null) =>
        new(loadedStore, clock ?? new SystemClock(), rules ?? new LibraryRules(), fileLock);

    /// <summary>
    /// Данните се пазят в профила на потребителя (%LOCALAPPDATA%\SchoolLibrary),
    /// където приложението винаги има право да пише.
    /// </summary>
    public static string DefaultDataFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SchoolLibrary",
            "library.json");

    public void Dispose() => _fileLock?.Dispose();
}
