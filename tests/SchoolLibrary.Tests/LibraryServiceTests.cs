using SchoolLibrary.Domain;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>
/// Заемане и връщане – UC-01, UC-02, FR-05 – FR-09, BR-01 – BR-10.
/// Датата в тестовете е 03.12.2026 (<see cref="TestLibrary"/>).
/// </summary>
[Trait(TestCategory.Name, TestCategory.Integration)]
public class LibraryServiceTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

    // ---------- Помощни ----------

    private int AddCopy(string inventoryNumber, string title = "Под игото", string author = "Иван Вазов")
    {
        var existing = _library.Catalog.Search(null).FirstOrDefault(i => i.Title == title);
        var result = existing is null
            ? _library.Catalog.AddBookWithCopy(new Book { Title = title, Author = author }, inventoryNumber)
            : _library.Catalog.AddCopy(existing.BookId, inventoryNumber);
        Assert.True(result.Success, result.Message);
        return result.Value!.Id;
    }

    private int AddReader(string first = "Мария", string last = "Иванова")
    {
        var result = _library.Readers.AddReader(new Reader { FirstName = first, LastName = last, Type = ReaderType.Student, SchoolClass = "10Б" });
        Assert.True(result.Success, result.Message);
        return result.Value!.Id;
    }

    private CopyStatus StatusOf(int copyId) => _library.Library.GetCopyStatus(copyId);

    // ======================== Успешно заемане ========================

    [Fact]
    public void LendCopy_AvailableCopy_CreatesActiveLoanWithTodayAndDueDate()
    {
        var reader = AddReader();
        var copy = AddCopy("INV-0001");

        var result = _library.Library.LendCopy(reader, copy);

        Assert.True(result.Success, result.Message);
        var loan = result.Value!;
        Assert.Equal(reader, loan.ReaderId);
        Assert.Equal(copy, loan.BookCopyId);
        Assert.Equal(Today, loan.LoanDate);                 // BR-04
        Assert.Equal(new DateOnly(2026, 12, 17), loan.DueDate); // BR-05: +14 дни
        Assert.Null(loan.ReturnDate);
        Assert.True(loan.IsActive);
    }

    [Fact]
    public void LendCopy_MarksCopyAsOnLoan_InStatusAndCatalog()
    {
        var copy = AddCopy("INV-0001");

        _library.Library.LendCopy(AddReader(), copy);

        Assert.Equal(CopyStatus.OnLoan, StatusOf(copy));
        Assert.Equal(CopyStatus.OnLoan, Assert.Single(_library.Catalog.Search("INV-0001")).Status);
    }

    [Fact]
    public void LendCopy_MessageContainsDueDate()
    {
        var result = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001"));

        Assert.Contains("17.12.2026", result.Message);
    }

    [Fact]
    public void LendCopy_DueDate_FollowsConfiguredLoanPeriod()
    {
        _library.UseRules(new LibraryRules { LoanPeriodDays = 21 });

        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;

        Assert.Equal(Today.AddDays(21), loan.DueDate);
    }

    [Fact]
    public void LendCopy_OtherCopyOfSameTitle_CanBeLentWhileFirstIsOnLoan()
    {
        var first = AddCopy("INV-0001");
        var second = AddCopy("INV-0002");
        _library.Library.LendCopy(AddReader("Мария", "Иванова"), first);

        var result = _library.Library.LendCopy(AddReader("Петър", "Петров"), second);

        Assert.True(result.Success, result.Message);
    }

    [Fact]
    public void PreviewLoan_ShowsDueDate_WithoutCreatingLoan()
    {
        var copy = AddCopy("INV-0001");

        var preview = _library.Library.PreviewLoan(AddReader(), copy);

        Assert.True(preview.Success, preview.Message);
        Assert.Equal(new DateOnly(2026, 12, 17), preview.Value!.DueDate);
        Assert.Equal("Мария Иванова", preview.Value.ReaderName);
        Assert.Equal("INV-0001", preview.Value.InventoryNumber);
        Assert.Empty(_library.Library.GetActiveLoans());
        Assert.Equal(CopyStatus.Available, StatusOf(copy));
    }

    // ======================== Отказано заемане ========================

    [Fact]
    public void LendCopy_SameCopyTwice_ToAnotherReader_IsRejected()
    {
        var copy = AddCopy("INV-0001");
        _library.Library.LendCopy(AddReader("Мария", "Иванова"), copy);

        var result = _library.Library.LendCopy(AddReader("Петър", "Петров"), copy);

        Assert.False(result.Success);
        Assert.Contains("вече е зает", result.Message);
        Assert.Single(_library.Library.GetActiveLoans());      // BR-03
    }

    [Fact]
    public void LendCopy_SameCopyTwice_ToSameReader_IsRejected()
    {
        var reader = AddReader();
        var copy = AddCopy("INV-0001");
        _library.Library.LendCopy(reader, copy);

        var result = _library.Library.LendCopy(reader, copy);

        Assert.False(result.Success);
        Assert.Contains("вече е зает от същия читател", result.Message);
        Assert.Single(_library.Library.GetActiveLoans());
    }

    [Fact]
    public void LendCopy_InactiveReader_IsRejected()
    {
        var reader = AddReader();
        _library.Readers.SetReaderActive(reader, isActive: false);

        var result = _library.Library.LendCopy(reader, AddCopy("INV-0001"));

        Assert.False(result.Success);
        Assert.Contains("неактивен и не може да получава нови книги", result.Message); // BR-10
    }

    [Fact]
    public void LendCopy_InactiveCopy_IsRejected()
    {
        var copy = AddCopy("INV-0001");
        _library.Catalog.SetCopyActive(copy, isActive: false);

        var result = _library.Library.LendCopy(AddReader(), copy);

        Assert.False(result.Success);
        Assert.Contains("неактивен (бракуван или изгубен)", result.Message); // BR-02
    }

    [Fact]
    public void LendCopy_UnknownReaderOrCopy_IsRejected()
    {
        var copy = AddCopy("INV-0001");
        var reader = AddReader();

        var noReader = _library.Library.LendCopy(readerId: 999, copy);
        var noCopy = _library.Library.LendCopy(reader, bookCopyId: 999);

        Assert.False(noReader.Success);
        Assert.Contains("Изберете читател.", noReader.Message);  // BR-01
        Assert.False(noCopy.Success);
        Assert.Contains("Изберете екземпляр.", noCopy.Message);
    }

    [Fact]
    public void LendCopy_FourthBook_IsRejected_WhenLimitIsThree()
    {
        var reader = AddReader();
        for (var i = 1; i <= 3; i++)
        {
            Assert.True(_library.Library.LendCopy(reader, AddCopy($"INV-000{i}")).Success);
        }

        var result = _library.Library.LendCopy(reader, AddCopy("INV-0004"));

        Assert.False(result.Success);
        Assert.Contains("вече има 3 активни заемания – максимумът е 3", result.Message); // BR-06
        Assert.Equal(3, _library.Library.GetActiveLoans().Count);
    }

    [Fact]
    public void LendCopy_AfterReturningABook_LimitAllowsNewLoan()
    {
        var reader = AddReader();
        var firstLoan = _library.Library.LendCopy(reader, AddCopy("INV-0001")).Value!;
        _library.Library.LendCopy(reader, AddCopy("INV-0002"));
        _library.Library.LendCopy(reader, AddCopy("INV-0003"));

        _library.Library.ReturnCopy(firstLoan.Id);
        var result = _library.Library.LendCopy(reader, AddCopy("INV-0004"));

        Assert.True(result.Success, result.Message);
    }

    [Fact]
    public void LendCopy_ReaderWithOverdueBook_IsRejected()
    {
        var reader = AddReader();
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));
        _library.Clock.Today = Today.AddDays(15); // срокът (17.12) е минал

        var result = _library.Library.LendCopy(reader, AddCopy("INV-0002", "Тютюн", "Димитър Димов"));

        Assert.False(result.Success);
        Assert.Contains("има просрочени книги", result.Message); // BR-07
        Assert.Contains("„Под игото“ (INV-0001, срок 17.12.2026)", result.Message);
    }

    [Fact]
    public void LendCopy_OnDueDateOfOtherBook_IsAllowed_BecauseItIsNotOverdueYet()
    {
        var reader = AddReader();
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));
        _library.Clock.Today = Today.AddDays(14); // точно на крайния срок

        var result = _library.Library.LendCopy(reader, AddCopy("INV-0002"));

        Assert.True(result.Success, result.Message); // BR-08
    }

    [Fact]
    public void LendCopy_SeveralBrokenRules_AreAllReported()
    {
        var reader = AddReader();
        var copy = AddCopy("INV-0001");
        _library.Library.LendCopy(AddReader("Петър", "Петров"), copy);
        _library.Readers.SetReaderActive(reader, isActive: false);

        var result = _library.Library.LendCopy(reader, copy);

        Assert.Contains("неактивен", result.Message);
        Assert.Contains("вече е зает", result.Message);
    }

    [Fact]
    public void LendCopy_Rejected_WritesNothing()
    {
        var reader = AddReader();
        _library.Readers.SetReaderActive(reader, isActive: false);
        var copy = AddCopy("INV-0001");

        _library.Library.LendCopy(reader, copy);
        _library.Restart();

        Assert.Empty(_library.Store.Data.Loans);
        Assert.Equal(CopyStatus.Available, StatusOf(copy));
    }

    [Fact]
    public void PreviewLoan_ForbiddenLoan_ReturnsReason()
    {
        var copy = AddCopy("INV-0001");
        _library.Catalog.SetCopyActive(copy, isActive: false);

        var preview = _library.Library.PreviewLoan(AddReader(), copy);

        Assert.False(preview.Success);
        Assert.Contains("неактивен", preview.Message);
    }

    // ======================== Връщане ========================

    [Fact]
    public void ReturnCopy_ClosesLoan_AndMakesCopyAvailableAgain()
    {
        var copy = AddCopy("INV-0001");
        var loan = _library.Library.LendCopy(AddReader(), copy).Value!;
        _library.Clock.Today = Today.AddDays(5);

        var result = _library.Library.ReturnCopy(loan.Id);

        Assert.True(result.Success, result.Message);
        var stored = _library.Loans.GetById(loan.Id)!;
        Assert.Equal(Today.AddDays(5), stored.ReturnDate);  // BR-09: действителна дата
        Assert.False(stored.IsActive);
        Assert.Equal(CopyStatus.Available, StatusOf(copy));
        Assert.Empty(_library.Library.GetActiveLoans());
    }

    [Fact]
    public void ReturnCopy_ReturnedCopy_CanBeLentAgain()
    {
        var copy = AddCopy("INV-0001");
        var loan = _library.Library.LendCopy(AddReader("Мария", "Иванова"), copy).Value!;
        _library.Library.ReturnCopy(loan.Id);

        var result = _library.Library.LendCopy(AddReader("Петър", "Петров"), copy);

        Assert.True(result.Success, result.Message);
    }

    [Fact]
    public void ReturnCopy_KeepsLoanInHistory()
    {
        var reader = AddReader();
        var loan = _library.Library.LendCopy(reader, AddCopy("INV-0001")).Value!;
        _library.Library.ReturnCopy(loan.Id);
        _library.Library.LendCopy(reader, AddCopy("INV-0002"));

        var history = _library.Library.GetReaderHistory(reader);

        Assert.Equal(2, history.Count);
        Assert.Single(history, h => h.IsActive);
        var returned = Assert.Single(history, h => !h.IsActive);
        Assert.Equal("INV-0001", returned.InventoryNumber);
        Assert.Equal(Today, returned.ReturnDate);
    }

    [Fact]
    public void ReturnCopy_Twice_IsRejected()
    {
        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;
        _library.Library.ReturnCopy(loan.Id);

        var result = _library.Library.ReturnCopy(loan.Id);

        Assert.False(result.Success);
        Assert.Contains("вече е върната на 03.12.2026", result.Message); // UC-02, A2
    }

    [Fact]
    public void ReturnCopy_UnknownLoan_IsRejected()
    {
        Assert.False(_library.Library.ReturnCopy(999).Success);
    }

    [Fact]
    public void ReturnCopy_Late_ReportsDaysLate()
    {
        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;
        _library.Clock.Today = loan.DueDate.AddDays(3);

        var result = _library.Library.ReturnCopy(loan.Id);

        Assert.True(result.Success, result.Message);
        Assert.Contains("с 3 дни закъснение", result.Message);
    }

    [Fact]
    public void ReturnCopy_OverdueBook_UnblocksReader()
    {
        var reader = AddReader();
        var loan = _library.Library.LendCopy(reader, AddCopy("INV-0001")).Value!;
        _library.Clock.Today = Today.AddDays(20);
        Assert.False(_library.Library.LendCopy(reader, AddCopy("INV-0002")).Success);

        _library.Library.ReturnCopy(loan.Id);

        Assert.True(_library.Library.LendCopy(reader, AddCopy("INV-0003")).Success);
    }

    [Fact]
    public void FindActiveLoanByInventoryNumber_FindsLoan_IgnoringCase()
    {
        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;

        var found = _library.Library.FindActiveLoanByInventoryNumber(" inv-0001 ");

        Assert.True(found.Success, found.Message);
        Assert.Equal(loan.Id, found.Value!.LoanId);
        Assert.Equal("Мария Иванова", found.Value.ReaderName);
    }

    [Fact]
    public void FindActiveLoanByInventoryNumber_CopyNotOnLoan_ReturnsReason()
    {
        AddCopy("INV-0001");

        var found = _library.Library.FindActiveLoanByInventoryNumber("INV-0001");

        Assert.False(found.Success);
        Assert.Equal("Няма активно заемане за екземпляр INV-0001.", found.Message); // UC-02, A1
    }

    // ======================== Списъци ========================

    [Fact]
    public void GetActiveLoans_ShowsReaderAndBook_SortedByDueDate()
    {
        var maria = AddReader("Мария", "Иванова");
        var petar = AddReader("Петър", "Петров");
        _library.Library.LendCopy(maria, AddCopy("INV-0001"));
        _library.Clock.Today = Today.AddDays(-2);
        _library.Library.LendCopy(petar, AddCopy("INV-0002", "Тютюн", "Димитър Димов"));
        _library.Clock.Today = Today;

        var loans = _library.Library.GetActiveLoans();

        Assert.Equal(2, loans.Count);
        Assert.Equal("Тютюн", loans[0].Title);              // по-ранен срок
        Assert.Equal("Петър Петров", loans[0].ReaderName);
        Assert.Equal("R-0002", loans[0].ReaderCardNumber);
        Assert.Equal("Под игото", loans[1].Title);
    }

    [Theory]
    [InlineData("INV-0002")]
    [InlineData("петров")]
    [InlineData("тютюн")]
    [InlineData("R-0002")]
    public void GetActiveLoans_Filter_FindsLoan(string filter)
    {
        _library.Library.LendCopy(AddReader("Мария", "Иванова"), AddCopy("INV-0001"));
        _library.Library.LendCopy(AddReader("Петър", "Петров"), AddCopy("INV-0002", "Тютюн", "Димитър Димов"));

        var loan = Assert.Single(_library.Library.GetActiveLoans(filter));

        Assert.Equal("INV-0002", loan.InventoryNumber);
    }

    [Fact]
    public void GetOverdueLoans_ContainsOnlyActiveLoansAfterDueDate()
    {
        var reader = AddReader("Мария", "Иванова");
        var other = AddReader("Петър", "Петров");
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));
        var returned = _library.Library.LendCopy(other, AddCopy("INV-0002")).Value!;
        _library.Library.ReturnCopy(returned.Id);
        _library.Clock.Today = Today.AddDays(16);
        _library.Library.LendCopy(other, AddCopy("INV-0003")); // нов – още в срок

        var overdue = Assert.Single(_library.Library.GetOverdueLoans());

        Assert.Equal("INV-0001", overdue.InventoryNumber);
        Assert.Equal(2, overdue.DaysOverdue);
    }

    [Fact]
    public void DeactivatedReader_KeepsActiveLoansVisible()
    {
        var reader = AddReader();
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));

        _library.Readers.SetReaderActive(reader, isActive: false);

        Assert.Single(_library.Library.GetActiveLoans()); // BR-10
    }

    // ======================== Съхранение ========================

    [Fact]
    public void LoanAndReturn_SurviveApplicationRestart()
    {
        var reader = AddReader();
        var first = AddCopy("INV-0001");
        var second = AddCopy("INV-0002");
        var returned = _library.Library.LendCopy(reader, first).Value!;
        _library.Library.ReturnCopy(returned.Id);
        _library.Library.LendCopy(reader, second);

        _library.Restart();

        Assert.Equal(CopyStatus.Available, StatusOf(first));
        Assert.Equal(CopyStatus.OnLoan, StatusOf(second));
        Assert.Equal(2, _library.Library.GetReaderHistory(reader).Count);
        Assert.False(_library.Library.LendCopy(AddReader("Петър", "Петров"), second).Success);
    }
}
