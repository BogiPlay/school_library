using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure.Storage;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Съхранение на данните – FR-12, NFR-02, NFR-03.</summary>
[Trait(TestCategory.Name, TestCategory.Component)]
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
        store.Data.Books.Add(new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" });
        store.Data.BookCopies.Add(new BookCopy { Id = 1, BookId = 1, InventoryNumber = "INV-0001" });
        store.Data.Loans.Add(new Loan { Id = 1, ReaderId = 1, BookCopyId = 1, LoanDate = new DateOnly(2026, 12, 1), DueDate = new DateOnly(2026, 12, 15) });
        store.SaveChanges();

        var reopened = new JsonDataStore(path);
        reopened.Load();

        Assert.Equal(ReaderType.Teacher, Assert.Single(reopened.Data.Readers).Type);
        var loan = Assert.Single(reopened.Data.Loans);
        Assert.Equal(new DateOnly(2026, 12, 15), loan.DueDate);
        Assert.Null(loan.ReturnDate);
    }

    // ======================== Спринт 7: гранични случаи и грешки ========================

    private string DataFile => Path.Combine(_directory, "library.json");

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(DataFile, content);
    }

    /// <summary>Минимални цялостни данни: книга, екземпляр, читател и активно заемане.</summary>
    private static void FillSample(LibraryData data)
    {
        data.Books.Add(new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" });
        data.BookCopies.Add(new BookCopy { Id = 1, BookId = 1, InventoryNumber = "INV-0001" });
        data.Readers.Add(new Reader { Id = 1, CardNumber = "R-0001", FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Student, SchoolClass = "10Б" });
        data.Loans.Add(new Loan { Id = 1, ReaderId = 1, BookCopyId = 1, LoanDate = new DateOnly(2026, 12, 1), DueDate = new DateOnly(2026, 12, 15) });
    }

    [Fact]
    public void Load_EmptyFile_ThrowsUnderstandableError()
    {
        WriteFile(string.Empty);

        var error = Assert.Throws<DataStoreException>(() => new JsonDataStore(DataFile).Load());

        Assert.Contains("не може да бъде прочетен", error.Message);
    }

    [Fact]
    public void Load_JsonNull_ThrowsUnderstandableError()
    {
        WriteFile("null");

        var error = Assert.Throws<DataStoreException>(() => new JsonDataStore(DataFile).Load());

        Assert.Contains("празен или непълен", error.Message);
    }

    [Fact]
    public void Load_TruncatedFile_ThrowsUnderstandableError()
    {
        var store = new JsonDataStore(DataFile);
        store.Load();
        FillSample(store.Data);
        store.SaveChanges();
        var json = File.ReadAllText(DataFile);
        File.WriteAllText(DataFile, json[..(json.Length / 2)]); // запис, прекъснат по средата

        Assert.Throws<DataStoreException>(() => new JsonDataStore(DataFile).Load());
    }

    [Fact]
    public void Load_MissingLists_AreTreatedAsEmpty()
    {
        WriteFile("""{ "Books": null, "Readers": [] }""");
        var store = new JsonDataStore(DataFile);

        store.Load();

        Assert.Empty(store.Data.Books);
        Assert.Empty(store.Data.BookCopies);
        Assert.Empty(store.Data.Loans);
        Assert.Empty(store.Data.Users);
    }

    [Fact]
    public void Load_UnknownFieldsFromNewerVersion_AreIgnored()
    {
        WriteFile("""{ "Books": [ { "Id": 1, "Title": "Тютюн", "Author": "Димитър Димов", "Genre": "роман" } ], "Version": 2 }""");
        var store = new JsonDataStore(DataFile);

        store.Load();

        Assert.Equal("Тютюн", Assert.Single(store.Data.Books).Title);
    }

    [Theory]
    [InlineData("loan-missing-reader", "несъществуващ читател")]
    [InlineData("loan-missing-copy", "несъществуващ екземпляр")]
    [InlineData("copy-missing-book", "несъществуваща книга")]
    [InlineData("duplicate-inventory", "Инвентарен номер INV-0001 се среща 2 пъти")]
    [InlineData("duplicate-card", "Читателска карта R-0001 се среща 2 пъти")]
    [InlineData("duplicate-id", "Повторен идентификатор 1 в списъка с книги")]
    [InlineData("two-active-loans", "има 2 активни заемания едновременно")]
    [InlineData("impossible-dates", "невъзможни дати")]
    public void Load_InconsistentData_IsDetected(string damage, string expectedMessage)
    {
        var store = new JsonDataStore(DataFile);
        store.Load();
        FillSample(store.Data);
        var data = store.Data;
        switch (damage)
        {
            case "loan-missing-reader": data.Loans[0].ReaderId = 99; break;
            case "loan-missing-copy": data.Loans[0].BookCopyId = 99; break;
            case "copy-missing-book": data.BookCopies[0].BookId = 99; break;
            case "duplicate-inventory": data.BookCopies.Add(new BookCopy { Id = 2, BookId = 1, InventoryNumber = "inv-0001" }); break;
            case "duplicate-card": data.Readers.Add(new Reader { Id = 2, CardNumber = "R-0001", FirstName = "Петър", LastName = "Петров", Type = ReaderType.Teacher }); break;
            case "duplicate-id": data.Books.Add(new Book { Id = 1, Title = "Тютюн", Author = "Димитър Димов" }); break;
            case "two-active-loans": data.Loans.Add(new Loan { Id = 2, ReaderId = 1, BookCopyId = 1, LoanDate = new DateOnly(2026, 12, 2), DueDate = new DateOnly(2026, 12, 16) }); break;
            case "impossible-dates": data.Loans[0].DueDate = new DateOnly(2026, 11, 1); break;
        }

        store.SaveChanges();

        var error = Assert.Throws<DataStoreException>(() => new JsonDataStore(DataFile).Load());
        Assert.Contains(expectedMessage, error.Message);
    }

    [Fact]
    public void Load_ConsistentSample_HasNoProblems()
    {
        var data = new LibraryData();
        FillSample(data);

        Assert.Empty(LibraryDataValidator.FindProblems(data));
    }

    [Fact]
    public void SaveChanges_SecondSave_KeepsPreviousVersionAsBackup()
    {
        var store = new JsonDataStore(DataFile);
        store.Load();
        store.Data.Books.Add(new Book { Id = 1, Title = "Първа версия", Author = "Автор" });
        store.SaveChanges();
        Assert.False(store.HasBackup); // първи запис – няма предишна версия

        store.Data.Books[0].Title = "Втора версия";
        store.SaveChanges();

        Assert.True(store.HasBackup);
        Assert.Contains("Първа версия", File.ReadAllText(store.BackupFilePath));
        Assert.Contains("Втора версия", File.ReadAllText(DataFile));
    }

    [Fact]
    public void RestoreFromBackup_AfterCorruption_ReturnsPreviousData_AndKeepsDamagedFile()
    {
        var store = new JsonDataStore(DataFile);
        store.Load();
        FillSample(store.Data);
        store.SaveChanges();
        store.Data.Readers[0].LastName = "Петрова";
        store.SaveChanges();
        File.WriteAllText(DataFile, "{ повреден");

        var reopened = new JsonDataStore(DataFile);
        Assert.Throws<DataStoreException>(() => reopened.Load());
        var damagedCopy = reopened.RestoreFromBackup();

        Assert.Equal("Иванова", Assert.Single(reopened.Data.Readers).LastName);
        Assert.NotNull(damagedCopy);
        Assert.Equal("{ повреден", File.ReadAllText(damagedCopy!));
        var afterRestart = new JsonDataStore(DataFile);
        afterRestart.Load();
        Assert.Single(afterRestart.Data.Loans);
    }

    [Fact]
    public void RestoreFromBackup_WithoutBackup_Throws()
    {
        WriteFile("{ повреден");
        var store = new JsonDataStore(DataFile);

        var error = Assert.Throws<DataStoreException>(() => store.RestoreFromBackup());

        Assert.Contains("Няма резервно копие", error.Message);
        Assert.Equal("{ повреден", File.ReadAllText(DataFile)); // нищо не е променено
    }

    [Fact]
    public void SaveChanges_WhenFileCannotBeWritten_ThrowsAndRevertsMemory()
    {
        // Пътят на файла с данни е заета от папка – записът неизбежно ще се провали.
        Directory.CreateDirectory(DataFile);
        var store = new JsonDataStore(DataFile);
        store.Load();
        store.Data.Books.Add(new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" });

        var error = Assert.Throws<DataStoreException>(() => store.SaveChanges());

        Assert.Contains("не можаха да бъдат записани", error.Message);
        Assert.Empty(store.Data.Books);                    // паметта е върната към записаното
        Assert.False(File.Exists(DataFile + ".tmp"));      // няма останал временен файл
    }

    [Fact]
    public void SaveAndLoad_1000Copies_RoundTrip()
    {
        var store = new JsonDataStore(DataFile);
        store.Load();
        store.Data.Books.Add(new Book { Id = 1, Title = "Под игото", Author = "Иван Вазов" });
        for (var i = 1; i <= 1000; i++)
        {
            store.Data.BookCopies.Add(new BookCopy { Id = i, BookId = 1, InventoryNumber = $"INV-{i:D4}" });
        }

        store.SaveChanges();
        var reopened = new JsonDataStore(DataFile);
        reopened.Load();

        Assert.Equal(1000, reopened.Data.BookCopies.Count);
        Assert.Equal("INV-1000", reopened.Data.BookCopies[^1].InventoryNumber);
    }
}
