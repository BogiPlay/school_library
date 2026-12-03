using System.Diagnostics;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Модул „Книги“ – FR-01, FR-02, FR-04, FR-05, FR-11, FR-12, BR-11.</summary>
[Trait(TestCategory.Name, TestCategory.Integration)]
public class CatalogServiceTests : IDisposable
{
    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private static Book PodIgoto() => new() { Title = "Под игото", Author = "Иван Вазов", Publisher = "Просвета", Year = 2019 };

    // ---------- Добавяне ----------

    [Fact]
    public void AddBookWithCopy_ValidData_AppearsInCatalogAsAvailable()
    {
        var result = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001");

        Assert.True(result.Success, result.Message);
        var item = Assert.Single(_library.Catalog.Search(null));
        Assert.Equal("Под игото", item.Title);
        Assert.Equal("Иван Вазов", item.Author);
        Assert.Equal("INV-0001", item.InventoryNumber);
        Assert.Equal(CopyStatus.Available, item.Status);
    }

    [Fact]
    public void AddBookWithCopy_TrimsSpacesAndNormalizesInventoryNumber()
    {
        var book = new Book { Title = "  Под   игото ", Author = " Иван Вазов ", Publisher = "   " };

        var result = _library.Catalog.AddBookWithCopy(book, "  inv-0001 ");

        Assert.True(result.Success, result.Message);
        var item = Assert.Single(_library.Catalog.Search(null));
        Assert.Equal("Под игото", item.Title);
        Assert.Equal("Иван Вазов", item.Author);
        Assert.Null(item.Publisher);
        Assert.Equal("INV-0001", item.InventoryNumber);
    }

    [Theory]
    [InlineData("", "Иван Вазов", "Заглавието е задължително.")]
    [InlineData("   ", "Иван Вазов", "Заглавието е задължително.")]
    [InlineData("Под игото", "", "Авторът е задължителен.")]
    public void AddBookWithCopy_MissingRequiredField_IsRejected(string title, string author, string expectedMessage)
    {
        var result = _library.Catalog.AddBookWithCopy(new Book { Title = title, Author = author }, "INV-0001");

        Assert.False(result.Success);
        Assert.Contains(expectedMessage, result.Message);
        Assert.Empty(_library.Catalog.Search(null));
    }

    [Fact]
    public void AddBookWithCopy_SeveralErrors_AreAllReported()
    {
        var result = _library.Catalog.AddBookWithCopy(new Book(), "");

        Assert.False(result.Success);
        Assert.Contains("Заглавието е задължително.", result.Message);
        Assert.Contains("Авторът е задължителен.", result.Message);
        Assert.Contains("Инвентарният номер е задължителен.", result.Message);
    }

    [Theory]
    [InlineData(1449)]
    [InlineData(2028)]
    public void AddBookWithCopy_ImpossibleYear_IsRejected(int year)
    {
        var book = PodIgoto();
        book.Year = year;

        var result = _library.Catalog.AddBookWithCopy(book, "INV-0001");

        Assert.False(result.Success);
        Assert.Contains("Годината на издаване", result.Message);
    }

    [Theory]
    [InlineData("INV 0001")]
    [InlineData("INV_0001")]
    [InlineData("123456789012345678901")]
    public void AddBookWithCopy_InvalidInventoryNumber_IsRejected(string inventoryNumber)
    {
        var result = _library.Catalog.AddBookWithCopy(PodIgoto(), inventoryNumber);

        Assert.False(result.Success);
        Assert.Contains("Инвентарният номер", result.Message);
    }

    // ---------- Уникален инвентарен номер (FR-02) ----------

    [Theory]
    [InlineData("INV-0001")]
    [InlineData("inv-0001")]
    [InlineData(" INV-0001 ")]
    public void AddBookWithCopy_DuplicateInventoryNumber_IsRejected(string duplicate)
    {
        _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001");

        var result = _library.Catalog.AddBookWithCopy(new Book { Title = "Немили-недраги", Author = "Иван Вазов" }, duplicate);

        Assert.False(result.Success);
        Assert.Contains("вече е използван", result.Message);
        Assert.Single(_library.Catalog.Search(null));
    }

    [Fact]
    public void AddCopy_ToExistingBook_CreatesSecondIndependentCopy()
    {
        var first = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;

        var result = _library.Catalog.AddCopy(first.BookId, "INV-0002");

        Assert.True(result.Success, result.Message);
        var items = _library.Catalog.Search("Под игото");
        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.Equal(first.BookId, i.BookId));
        Assert.Equal(new[] { "INV-0001", "INV-0002" }, items.Select(i => i.InventoryNumber));
    }

    [Fact]
    public void AddCopy_DuplicateInventoryNumber_IsRejected()
    {
        var first = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;

        var result = _library.Catalog.AddCopy(first.BookId, "INV-0001");

        Assert.False(result.Success);
        Assert.Single(_library.Catalog.GetCopies(first.BookId));
    }

    [Fact]
    public void AddCopy_UnknownBook_IsRejected()
    {
        var result = _library.Catalog.AddCopy(bookId: 999, "INV-0001");

        Assert.False(result.Success);
        Assert.Contains("не е намерена", result.Message);
    }

    // ---------- Редакция ----------

    [Fact]
    public void UpdateBook_ValidData_ChangesAllCopies()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;
        _library.Catalog.AddCopy(copy.BookId, "INV-0002");
        var book = _library.Catalog.GetBook(copy.BookId)!;
        book.Year = 2021;
        book.Publisher = "Захарий Стоянов";

        var result = _library.Catalog.UpdateBook(book);

        Assert.True(result.Success, result.Message);
        Assert.All(_library.Catalog.Search(null), i =>
        {
            Assert.Equal(2021, i.Year);
            Assert.Equal("Захарий Стоянов", i.Publisher);
        });
    }

    [Fact]
    public void UpdateBook_InvalidData_LeavesStoredBookUnchanged()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;
        var book = _library.Catalog.GetBook(copy.BookId)!;
        book.Title = "";

        var result = _library.Catalog.UpdateBook(book);

        Assert.False(result.Success);
        Assert.Equal("Под игото", _library.Catalog.GetBook(copy.BookId)!.Title);
    }

    [Fact]
    public void ChangingReturnedObject_WithoutSaving_DoesNotChangeData()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;

        _library.Catalog.GetBook(copy.BookId)!.Title = "Променено без запис";

        Assert.Equal("Под игото", _library.Catalog.GetBook(copy.BookId)!.Title);
    }

    [Fact]
    public void UpdateBookAndCopy_DuplicateInventoryNumber_SavesNothing()
    {
        var first = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;
        _library.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "INV-0002");
        var book = _library.Catalog.GetBook(first.BookId)!;
        book.Title = "Ново заглавие";

        var result = _library.Catalog.UpdateBookAndCopy(book, first.Id, "INV-0002");

        Assert.False(result.Success);
        Assert.Equal("Под игото", _library.Catalog.GetBook(first.BookId)!.Title);
        Assert.Equal("INV-0001", _library.Catalog.GetCopy(first.Id)!.InventoryNumber);
    }

    [Fact]
    public void UpdateCopyInventoryNumber_SameNumberForSameCopy_IsAllowed()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;

        var result = _library.Catalog.UpdateCopyInventoryNumber(copy.Id, "inv-0001");

        Assert.True(result.Success, result.Message);
    }

    // ---------- Активност (BR-11) ----------

    [Fact]
    public void SetCopyActive_False_MarksCopyInactive()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;

        var result = _library.Catalog.SetCopyActive(copy.Id, isActive: false);

        Assert.True(result.Success, result.Message);
        Assert.Equal(CopyStatus.Inactive, Assert.Single(_library.Catalog.Search(null)).Status);
    }

    [Fact]
    public void SetCopyActive_False_ForCopyOnLoan_IsRejected()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;
        _library.Loans.Add(new Loan
        {
            ReaderId = 1,
            BookCopyId = copy.Id,
            LoanDate = _library.Clock.Today,
            DueDate = _library.Clock.Today.AddDays(14),
        });

        var result = _library.Catalog.SetCopyActive(copy.Id, isActive: false);

        Assert.False(result.Success);
        Assert.Contains("зает", result.Message);
        Assert.Equal(CopyStatus.OnLoan, Assert.Single(_library.Catalog.Search(null)).Status);
    }

    // ---------- Търсене (FR-04) ----------

    [Theory]
    [InlineData("игото")]
    [InlineData("ВАЗОВ")]
    [InlineData("inv-0002")]
    public void Search_ByTitleAuthorOrInventoryNumber_FindsBook(string query)
    {
        _library.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "INV-0001");
        _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0002");

        var item = Assert.Single(_library.Catalog.Search(query));

        Assert.Equal("Под игото", item.Title);
    }

    [Fact]
    public void Search_NoMatch_ReturnsEmptyList()
    {
        _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001");

        Assert.Empty(_library.Catalog.Search("Хари Потър"));
    }

    [Fact]
    public void Search_In1000Copies_TakesLessThanTwoSeconds()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0000").Value!;
        for (var i = 1; i < 1000; i++)
        {
            _library.Store.Data.BookCopies.Add(new BookCopy { Id = i + 1, BookId = copy.BookId, InventoryNumber = $"INV-{i:D4}" });
        }

        var stopwatch = Stopwatch.StartNew();
        var byTitle = _library.Catalog.Search("игото");
        var byNumber = _library.Catalog.Search("INV-0999");
        stopwatch.Stop();

        Assert.Equal(1000, byTitle.Count);
        Assert.Single(byNumber);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2), $"Търсенето отне {stopwatch.Elapsed}.");
    }

    // ---------- Съхранение (FR-12) ----------

    [Fact]
    public void Data_SurvivesApplicationRestart()
    {
        var copy = _library.Catalog.AddBookWithCopy(PodIgoto(), "INV-0001").Value!;
        _library.Catalog.AddCopy(copy.BookId, "INV-0002");
        _library.Catalog.SetCopyActive(copy.Id, isActive: false);

        _library.Restart();

        var items = _library.Catalog.Search(null);
        Assert.Equal(2, items.Count);
        Assert.Equal(CopyStatus.Inactive, items.Single(i => i.InventoryNumber == "INV-0001").Status);
        Assert.Equal(CopyStatus.Available, items.Single(i => i.InventoryNumber == "INV-0002").Status);
        Assert.False(_library.Catalog.AddCopy(copy.BookId, "INV-0002").Success);
    }
}
