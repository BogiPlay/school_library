using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Domain;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.Infrastructure.Repositories;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Tests;

/// <summary>Категории тестове – вижте tests/test_plan.md.</summary>
public static class TestCategory
{
    public const string Name = "Category";

    /// <summary>Един клас/правило самостоятелно, без файл.</summary>
    public const string Component = "Component";

    /// <summary>Услуга + хранилище + реален JSON файл.</summary>
    public const string Integration = "Integration";

    /// <summary>Пълни сценарии през всички модули, както ги изпълнява библиотекарят.</summary>
    public const string System = "System";

    /// <summary>Проверка, че поправен дефект не се е върнал.</summary>
    public const string Regression = "Regression";
}

/// <summary>Фиксирана дата, за да не зависят тестовете от деня на пускане.</summary>
public class FixedClock : IClock
{
    public FixedClock(DateOnly today) => Today = today;

    public DateOnly Today { get; set; }
}

/// <summary>
/// Цялата програма без интерфейса: <see cref="LibraryApp"/> (същата интеграция като в
/// реалното приложение) върху временен JSON файл. Файлът се изтрива след теста.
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

    public LibraryApp App { get; private set; } = null!;

    public JsonDataStore Store => App.Store;

    public CatalogService Catalog => App.Catalog;

    public ReaderService Readers => App.Readers;

    public LibraryService Library => App.Library;

    public LoanRepository Loans { get; private set; } = null!;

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
        App?.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void Open()
    {
        App?.Dispose();
        App = LibraryApp.Open(DataFilePath, Clock, Rules);
        Loans = new LoanRepository(App.Store);
    }
}
