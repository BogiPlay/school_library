using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>
/// Спринт 7 – търсене с наличност, просрочия спрямо текущата дата, блокиране и справка.
/// Гранични случаи: празно търсене, няколко думи, специални символи, краен срок,
/// преход между години, високосна година.
/// </summary>
[Trait(TestCategory.Name, TestCategory.Integration)]
public class SearchAndOverdueTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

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
        var result = _library.Readers.AddReader(new Reader { FirstName = first, LastName = last, Type = ReaderType.Teacher });
        Assert.True(result.Success, result.Message);
        return result.Value!.Id;
    }

    private void AddSampleCatalog()
    {
        AddCopy("INV-0001", "Под игото", "Иван Вазов");
        AddCopy("INV-0002", "Под игото", "Иван Вазов");
        AddCopy("INV-0003", "Немили-недраги", "Иван Вазов");
        AddCopy("INV-0004", "Тютюн", "Димитър Димов");
        AddCopy("INV-0005", "Железният светилник", "Димитър Талев");
    }

    // ======================== Търсене ========================

    [Theory]
    [InlineData("Под игото", 2)]
    [InlineData("вазов", 3)]
    [InlineData("ДИМИТЪР", 2)]
    [InlineData("вазов игото", 2)]      // няколко думи – всички трябва да се срещат
    [InlineData("игото вазов", 2)]      // редът на думите няма значение
    [InlineData("  под    игото  ", 2)] // излишни интервали
    [InlineData("вазов тютюн", 0)]      // думи от различни книги
    [InlineData("светилник", 1)]
    [InlineData("INV-0004", 1)]
    public void Search_ByTitleAndAuthor_ReturnsCorrectCopies(string query, int expectedCount)
    {
        AddSampleCatalog();

        Assert.Equal(expectedCount, _library.Catalog.Search(query).Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Search_EmptyQuery_ReturnsWholeCatalog(string? query)
    {
        AddSampleCatalog();

        Assert.Equal(5, _library.Catalog.Search(query).Count);
        Assert.Equal(4, _library.Catalog.SearchTitles(query).Count);
    }

    [Theory]
    [InlineData("(")]
    [InlineData("*")]
    [InlineData("\"")]
    [InlineData("%")]
    [InlineData("'; DROP")]
    public void Search_SpecialCharacters_DoNotCrash_AndFindNothing(string query)
    {
        AddSampleCatalog();

        Assert.Empty(_library.Catalog.Search(query));
        Assert.Empty(_library.Catalog.SearchTitles(query));
    }

    [Fact]
    public void Search_HyphenatedTitle_IsFound()
    {
        AddSampleCatalog();

        Assert.Equal("Немили-недраги", Assert.Single(_library.Catalog.Search("немили-недраги")).Title);
    }

    [Fact]
    public void Search_EmptyCatalog_ReturnsEmptyList()
    {
        Assert.Empty(_library.Catalog.Search("вазов"));
        Assert.Empty(_library.Catalog.SearchTitles(null));
    }

    [Fact]
    public void Search_ShowsDueDate_AndOverdueFlag_ForCopyOnLoan()
    {
        var copy = AddCopy("INV-0001");
        _library.Library.LendCopy(AddReader(), copy);

        var onTime = Assert.Single(_library.Catalog.Search("INV-0001"));
        _library.Clock.Today = Today.AddDays(15);
        var late = Assert.Single(_library.Catalog.Search("INV-0001"));

        Assert.Equal(CopyStatus.OnLoan, onTime.Status);
        Assert.Equal(new DateOnly(2026, 12, 17), onTime.DueDate);
        Assert.False(onTime.IsOverdue);
        Assert.True(late.IsOverdue);
    }

    [Fact]
    public void SearchTitles_ShowsAvailabilityPerTitle()
    {
        AddSampleCatalog();
        var podIgotoCopies = _library.Catalog.Search("Под игото");
        _library.Library.LendCopy(AddReader(), podIgotoCopies[0].BookCopyId);
        _library.Catalog.SetCopyActive(_library.Catalog.Search("Тютюн")[0].BookCopyId, isActive: false);

        var titles = _library.Catalog.SearchTitles(null);

        var podIgoto = titles.Single(t => t.Title == "Под игото");
        Assert.Equal(2, podIgoto.TotalCopies);
        Assert.Equal(1, podIgoto.AvailableCopies);
        Assert.Equal(1, podIgoto.CopiesOnLoan);
        Assert.True(podIgoto.IsAvailable);
        Assert.Equal(new DateOnly(2026, 12, 17), podIgoto.NearestDueDate);

        var tyutyun = titles.Single(t => t.Title == "Тютюн");
        Assert.Equal(0, tyutyun.AvailableCopies);
        Assert.Equal(1, tyutyun.InactiveCopies);
        Assert.False(tyutyun.IsAvailable);
        Assert.Null(tyutyun.NearestDueDate);
    }

    [Fact]
    public void SearchTitles_AllCopiesOnLoan_ShowsNotAvailable_WithEarliestReturn()
    {
        var first = AddCopy("INV-0001");
        var second = AddCopy("INV-0002");
        _library.Library.LendCopy(AddReader("Мария", "Иванова"), first);    // срок 17.12
        _library.Clock.Today = Today.AddDays(-3);
        _library.Library.LendCopy(AddReader("Петър", "Петров"), second);    // срок 14.12
        _library.Clock.Today = Today;

        var title = Assert.Single(_library.Catalog.SearchTitles("игото"));

        Assert.False(title.IsAvailable);
        Assert.Equal(2, title.CopiesOnLoan);
        Assert.Equal(new DateOnly(2026, 12, 14), title.NearestDueDate);
    }

    [Fact]
    public void SearchTitles_ByInventoryNumber_FindsItsTitle()
    {
        AddSampleCatalog();

        var title = Assert.Single(_library.Catalog.SearchTitles("INV-0002"));

        Assert.Equal("Под игото", title.Title);
        Assert.Equal(2, title.TotalCopies);
    }

    // ======================== Просрочие спрямо текущата дата ========================

    [Theory]
    [InlineData(0, false, 0)]    // денят на заемане
    [InlineData(14, false, 0)]   // самият краен срок – още не е просрочено (BR-08)
    [InlineData(15, true, 1)]    // ден след срока
    [InlineData(45, true, 31)]
    public void Overdue_IsCalculatedAgainstCurrentDate(int daysAfterLoan, bool expectedOverdue, int expectedDays)
    {
        _library.Library.LendCopy(AddReader(), AddCopy("INV-0001"));

        _library.Clock.Today = Today.AddDays(daysAfterLoan);
        var loan = Assert.Single(_library.Library.GetActiveLoans());

        Assert.Equal(expectedOverdue, loan.IsOverdue);
        Assert.Equal(expectedDays, loan.DaysOverdue);
        Assert.Equal(expectedOverdue ? 1 : 0, _library.Library.GetOverdueLoans().Count);
    }

    [Fact]
    public void Overdue_AcrossNewYear_IsCorrect()
    {
        _library.Clock.Today = new DateOnly(2026, 12, 25);
        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;
        Assert.Equal(new DateOnly(2027, 1, 8), loan.DueDate);

        _library.Clock.Today = new DateOnly(2027, 1, 8);
        Assert.Empty(_library.Library.GetOverdueLoans());

        _library.Clock.Today = new DateOnly(2027, 1, 9);
        Assert.Equal(1, Assert.Single(_library.Library.GetOverdueLoans()).DaysOverdue);
    }

    [Fact]
    public void DueDate_InLeapYear_FallsOnFebruary29()
    {
        _library.Clock.Today = new DateOnly(2028, 2, 15);

        var loan = _library.Library.LendCopy(AddReader(), AddCopy("INV-0001")).Value!;

        Assert.Equal(new DateOnly(2028, 2, 29), loan.DueDate);
    }

    [Fact]
    public void ReturnedLate_IsNoLongerOverdue_ButHistoryShowsReturnDate()
    {
        var reader = AddReader();
        var loan = _library.Library.LendCopy(reader, AddCopy("INV-0001")).Value!;
        _library.Clock.Today = Today.AddDays(20);
        _library.Library.ReturnCopy(loan.Id);

        Assert.Empty(_library.Library.GetOverdueLoans());
        var history = Assert.Single(_library.Library.GetReaderHistory(reader));
        Assert.False(history.IsOverdue);
        Assert.Equal(Today.AddDays(20), history.ReturnDate);
    }

    [Fact]
    public void GetOverdueLoans_MostOverdueFirst()
    {
        var maria = AddReader("Мария", "Иванова");
        var petar = AddReader("Петър", "Петров");
        _library.Library.LendCopy(maria, AddCopy("INV-0001"));
        _library.Clock.Today = Today.AddDays(-5);
        _library.Library.LendCopy(petar, AddCopy("INV-0002"));
        _library.Clock.Today = Today.AddDays(20);

        var overdue = _library.Library.GetOverdueLoans();

        Assert.Equal(new[] { "Петър Петров", "Мария Иванова" }, overdue.Select(o => o.ReaderName));
        Assert.Equal(new[] { 11, 6 }, overdue.Select(o => o.DaysOverdue));
    }

    // ======================== Блокиране при просрочие (BR-07) ========================

    [Fact]
    public void Overdue_BlocksNewLoan_EvenBelowLimit_AndOnlyForThatReader()
    {
        var late = AddReader("Мария", "Иванова");
        var onTime = AddReader("Петър", "Петров");
        _library.Library.LendCopy(late, AddCopy("INV-0001"));
        _library.Clock.Today = Today.AddDays(15);

        var blocked = _library.Library.LendCopy(late, AddCopy("INV-0002"));
        var allowed = _library.Library.LendCopy(onTime, AddCopy("INV-0003"));

        Assert.False(blocked.Success);
        Assert.Contains("просрочени", blocked.Message);
        Assert.True(allowed.Success, allowed.Message);
    }

    [Fact]
    public void Overdue_BlockStartsTheDayAfterDueDate()
    {
        var reader = AddReader();
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));
        var nextCopy = AddCopy("INV-0002");

        _library.Clock.Today = Today.AddDays(14);
        Assert.True(_library.Library.PreviewLoan(reader, nextCopy).Success);

        _library.Clock.Today = Today.AddDays(15);
        Assert.False(_library.Library.PreviewLoan(reader, nextCopy).Success);
    }

    [Fact]
    public void GetOverdueLoansForReader_ListsOnlyThatReadersOverdueLoans()
    {
        var maria = AddReader("Мария", "Иванова");
        var petar = AddReader("Петър", "Петров");
        _library.Library.LendCopy(maria, AddCopy("INV-0001"));
        _library.Library.LendCopy(petar, AddCopy("INV-0002"));
        _library.Clock.Today = Today.AddDays(20);

        var overdue = Assert.Single(_library.Library.GetOverdueLoansForReader(maria));

        Assert.Equal("INV-0001", overdue.InventoryNumber);
    }

    // ======================== Справка (FR-10) ========================

    [Fact]
    public void GetReport_CountsEachCopyInExactlyOneGroup()
    {
        AddSampleCatalog();
        var maria = AddReader("Мария", "Иванова");
        var petar = AddReader("Петър", "Петров");
        var inactiveReader = AddReader("Иван", "Георгиев");
        _library.Readers.SetReaderActive(inactiveReader, isActive: false);
        var copies = _library.Catalog.Search(null);
        _library.Library.LendCopy(maria, copies.Single(c => c.InventoryNumber == "INV-0001").BookCopyId);
        _library.Clock.Today = Today.AddDays(-20);
        _library.Library.LendCopy(petar, copies.Single(c => c.InventoryNumber == "INV-0003").BookCopyId);
        _library.Clock.Today = Today;
        _library.Catalog.SetCopyActive(copies.Single(c => c.InventoryNumber == "INV-0005").BookCopyId, isActive: false);

        var report = _library.Library.GetReport();

        Assert.Equal(Today, report.Date);
        Assert.Equal(4, report.TotalTitles);
        Assert.Equal(5, report.TotalCopies);
        Assert.Equal(2, report.AvailableCopies);
        Assert.Equal(2, report.CopiesOnLoan);
        Assert.Equal(1, report.InactiveCopies);
        Assert.Equal(report.TotalCopies, report.AvailableCopies + report.CopiesOnLoan + report.InactiveCopies);
        Assert.Equal(2, report.ActiveLoans);
        Assert.Equal(1, report.OverdueLoans);
        Assert.Equal(1, report.ReadersWithOverdueLoans);
        Assert.Equal(2, report.ActiveReaders);
    }

    [Fact]
    public void GetReport_EmptyLibrary_IsAllZeros()
    {
        var report = _library.Library.GetReport();

        Assert.Equal(0, report.TotalCopies);
        Assert.Equal(0, report.OverdueLoans);
        Assert.Equal(0, report.ActiveReaders);
    }

    // ======================== Съхранение между стартиранията ========================

    [Fact]
    public void OverdueStatus_IsRecalculatedAfterRestart_OnLaterDate()
    {
        var reader = AddReader();
        _library.Library.LendCopy(reader, AddCopy("INV-0001"));

        _library.Clock.Today = Today.AddDays(30);
        _library.Restart();

        Assert.Equal(16, Assert.Single(_library.Library.GetOverdueLoans()).DaysOverdue);
        Assert.False(_library.Library.LendCopy(reader, AddCopy("INV-0002")).Success);
    }

    [Fact]
    public void WholeLibrary_SurvivesRestart()
    {
        AddSampleCatalog();
        var reader = AddReader();
        var loanCopy = _library.Catalog.Search("INV-0001")[0].BookCopyId;
        _library.Library.LendCopy(reader, loanCopy);
        var before = _library.Library.GetReport();

        _library.Restart();

        Assert.Equal(before, _library.Library.GetReport());
        Assert.Equal(CopyStatus.OnLoan, _library.Library.GetCopyStatus(loanCopy));
        Assert.Equal("R-0001", _library.Readers.GetById(reader)!.CardNumber);
    }

    [Fact]
    public void SaveError_IsReportedAsMessage_AndNothingIsAdded()
    {
        // Файлът с данни е недостъпен за запис (на мястото му има папка).
        _library.Dispose();
        Directory.CreateDirectory(_library.DataFilePath);
        _library.Restart();

        var result = _library.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001");

        Assert.False(result.Success);
        Assert.Contains("не можаха да бъдат записани", result.Message);
        Assert.Empty(_library.Catalog.Search(null));
    }
}
