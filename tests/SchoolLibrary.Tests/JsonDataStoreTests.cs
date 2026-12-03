using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure.Storage;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Съхранение на данните – FR-12, NFR-02, NFR-03.</summary>
public class JsonDataStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "SchoolLibraryTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_StartsWithEmptyData()
    {
        var store = new JsonDataStore(Path.Combine(_directory, "library.json"));

        store.Load();

        Assert.Empty(store.Data.Books);
        Assert.Empty(store.Data.Readers);
    }

    [Fact]
    public void SaveChanges_CreatesFolder_AndKeepsCyrillicReadable()
    {
        var path = Path.Combine(_directory, "nested", "library.json");
        var store = new JsonDataStore(path);
        store.Load();
        store.Data.Books.Add(new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" });

        store.SaveChanges();

        Assert.True(File.Exists(path));
        Assert.Contains("Под игото", File.ReadAllText(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Load_CorruptedFile_ThrowsUnderstandableError()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "library.json");
        File.WriteAllText(path, "{ това не е JSON");
        var store = new JsonDataStore(path);

        var error = Assert.Throws<DataStoreException>(() => store.Load());

        Assert.Contains("не може да бъде прочетен", error.Message);
    }

    [Fact]
    public void SaveAndLoad_KeepsDatesAndEnums()
    {
        var path = Path.Combine(_directory, "library.json");
        var store = new JsonDataStore(path);
        store.Load();
        store.Data.Readers.Add(new Reader { Id = 1, CardNumber = "R-0001", FirstName = "Петър", LastName = "Георгиев", Type = ReaderType.Teacher });
        store.Data.Loans.Add(new Loan { Id = 1, ReaderId = 1, BookCopyId = 1, LoanDate = new DateOnly(2026, 12, 1), DueDate = new DateOnly(2026, 12, 15) });
        store.SaveChanges();

        var reopened = new JsonDataStore(path);
        reopened.Load();

        Assert.Equal(ReaderType.Teacher, Assert.Single(reopened.Data.Readers).Type);
        var loan = Assert.Single(reopened.Data.Loans);
        Assert.Equal(new DateOnly(2026, 12, 15), loan.DueDate);
        Assert.Null(loan.ReturnDate);
    }
}
