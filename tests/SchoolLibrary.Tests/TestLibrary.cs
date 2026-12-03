using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain;
using SchoolLibrary.Infrastructure.Repositories;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Tests;

/// <summary>Фиксирана дата, за да не зависят тестовете от деня на пускане.</summary>
public class FixedClock : IClock
{
    public FixedClock(DateOnly today) => Today = today;

    public DateOnly Today { get; set; }
}

/// <summary>
/// Пълна библиотека върху временен JSON файл: реалните хранилища и услуги,
/// без интерфейс. Файлът се изтрива след теста.
/// </summary>
public sealed class TestLibrary : IDisposable
{
    private readonly string _directory;

    public TestLibrary()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SchoolLibraryTests", Guid.NewGuid().ToString("N"));
        DataFilePath = Path.Combine(_directory, "library.json");
        Clock = new FixedClock(new DateOnly(2026, 12, 3));
        Open();
    }

    public string DataFilePath { get; }

    public FixedClock Clock { get; }

    public JsonDataStore Store { get; private set; } = null!;

    public CatalogService Catalog { get; private set; } = null!;

    public ReaderService Readers { get; private set; } = null!;

    public LoanRepository Loans { get; private set; } = null!;

    public LibraryService Library { get; private set; } = null!;

    /// <summary>Правилата (срок, лимит) – по подразбиране 14 дни и 3 книги.</summary>
    public LibraryRules Rules { get; private set; } = new();

    /// <summary>Сменя правилата, както ако библиотекарят ги е настроил различно.</summary>
    public void UseRules(LibraryRules rules)
    {
        Rules = rules;
        Open();
    }

    /// <summary>Симулира затваряне и повторно стартиране на приложението (FR-12).</summary>
    public void Restart() => Open();

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void Open()
    {
        Store = new JsonDataStore(DataFilePath);
        Store.Load();

        var books = new BookRepository(Store);
        var copies = new BookCopyRepository(Store);
        var readers = new ReaderRepository(Store);
        Loans = new LoanRepository(Store);

        Catalog = new CatalogService(books, copies, Loans, Store, Clock);
        Readers = new ReaderService(readers, Store);
        Library = new LibraryService(books, copies, readers, Loans, Store, Clock, Rules);
    }
}
