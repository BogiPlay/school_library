using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.Infrastructure.Storage;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>
/// Демонстрацията за защитата (presentation/demo_script.md), изпълнена автоматично
/// стъпка по стъпка върху демо данните. Ако тези тестове минават, демонстрацията
/// минава без ръчна намеса в данните – в който и ден да е защитата.
/// </summary>
[Trait(TestCategory.Name, TestCategory.System)]
public class DemoScenarioTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "SchoolLibraryTests", Guid.NewGuid().ToString("N"));

    private string DemoFile => Path.Combine(_directory, "demo", "library.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private LibraryApp OpenFreshDemo(DateOnly today)
    {
        DemoData.Reset(DemoFile);
        var store = new JsonDataStore(DemoFile);
        store.Load();
        DemoData.Seed(store, today);
        return LibraryApp.Create(store, new FixedClock(today));
    }

    // ======================== Демо данните ========================

    [Theory]
    [InlineData(2026, 12, 3)]
    [InlineData(2027, 1, 5)]    // защита след Нова година
    [InlineData(2028, 3, 1)]    // заемания през 29 февруари
    [InlineData(2027, 1, 29)]   // краят на първия срок
    public void DemoData_OnAnyDefenseDay_HasTheSameStartingState(int year, int month, int day)
    {
        using var app = OpenFreshDemo(new DateOnly(year, month, day));

        var report = app.Library.GetReport();

        Assert.Equal(8, report.TotalTitles);
        Assert.Equal(13, report.TotalCopies);
        Assert.Equal(4, report.AvailableCopies);
        Assert.Equal(8, report.CopiesOnLoan);
        Assert.Equal(1, report.InactiveCopies);
        Assert.Equal(2, report.OverdueLoans);
        Assert.Equal(6, report.ActiveReaders);
        Assert.Equal(new[] { 6, 2 }, app.Library.GetOverdueLoans().Select(l => l.DaysOverdue));
        Assert.Empty(LibraryDataValidator.FindProblems(app.Store.Data));
    }

    [Fact]
    public void DemoData_IsSavedToFile_AndReset_StartsOver()
    {
        var today = new DateOnly(2026, 12, 3);
        using (var app = OpenFreshDemo(today))
        {
            app.Catalog.AddBookWithCopy(new Book { Title = "Чичовци", Author = "Иван Вазов" }, "INV-0014");
        }

        using (var continued = LibraryApp.Open(DemoFile, new FixedClock(today)))
        {
            Assert.Equal(14, continued.Library.GetReport().TotalCopies);   // „Демо-продължи“ пази промените
        }

        using var fresh = OpenFreshDemo(today);
        Assert.Equal(13, fresh.Library.GetReport().TotalCopies);           // „Демо-ново“ започва отначало
    }

    [Fact]
    public void DemoData_SeedIntoNonEmptyLibrary_IsRefused()
    {
        using var app = OpenFreshDemo(new DateOnly(2026, 12, 3));

        Assert.Throws<InvalidOperationException>(() => DemoData.Seed(app.Store, new DateOnly(2026, 12, 3)));
    }

    [Fact]
    public void DemoData_NeverTouchesRealDataFile()
    {
        Assert.NotEqual(LibraryApp.DefaultDataFilePath(), DemoData.DefaultDemoFilePath());
        Assert.Contains($"{Path.DirectorySeparatorChar}demo{Path.DirectorySeparatorChar}", DemoData.DefaultDemoFilePath());
    }

    // ======================== Демонстрацията стъпка по стъпка ========================

    [Fact]
    public void DemoScript_RunsFromStartToEnd_WithoutTouchingData()
    {
        var today = new DateOnly(2026, 12, 3);
        var app = OpenFreshDemo(today);
        var reader = (string card) => app.Readers.Search(card).Single();
        var copy = (string inventoryNumber) => app.Catalog.Search(inventoryNumber).Single(c => c.InventoryNumber == inventoryNumber);

        // Стъпка 1 – „Начало“: 4 налични, 8 заети, 2 просрочени; първи е Георги (6 дни)
        var home = app.Library.GetReport();
        Assert.Equal((4, 8, 2), (home.AvailableCopies, home.CopiesOnLoan, home.OverdueLoans));
        Assert.Equal("Георги Петров", app.Library.GetOverdueLoans()[0].ReaderName);

        // Стъпка 2 – Каталог „По заглавия“, „вазов игото“: налична 1 от 3, най-рано връщане след 9 дни
        var podIgoto = Assert.Single(app.Catalog.SearchTitles("вазов игото"));
        Assert.Equal((1, 3), (podIgoto.AvailableCopies, podIgoto.TotalCopies));
        Assert.Equal(today.AddDays(9), podIgoto.NearestDueDate);

        // Стъпка 3 – Нова книга „Чичовци“; повторно → отказ (DEF-02); зает инвентарен номер → отказ
        Assert.True(app.Catalog.AddBookWithCopy(new Book { Title = "Чичовци", Author = "Иван Вазов" }, "INV-0014").Success);
        Assert.Contains("вече е в каталога", app.Catalog.AddBookWithCopy(new Book { Title = "Чичовци", Author = "Иван Вазов" }, "INV-0015").Message);
        Assert.Contains("вече е използван", app.Catalog.AddBookWithCopy(new Book { Title = "Котешка шапка", Author = "Д-р Сюс" }, "INV-0001").Message);

        // Стъпка 4 – Нов читател Стефан Илиев, 9А, без карта → R-0008
        var stefan = app.Readers.AddReader(new Reader { FirstName = "Стефан", LastName = "Илиев", Type = ReaderType.Student, SchoolClass = "9а" });
        Assert.True(stefan.Success, stefan.Message);
        Assert.Equal("R-0008", stefan.Value!.CardNumber);

        // Стъпка 5 – Заемане: Стефан + INV-0014, срок след 14 дни
        var preview = app.Library.PreviewLoan(stefan.Value.Id, copy("INV-0014").BookCopyId);
        Assert.Equal(today.AddDays(14), preview.Value!.DueDate);
        Assert.True(app.Library.LendCopy(stefan.Value.Id, copy("INV-0014").BookCopyId).Success);

        // Стъпка 6 – Отказани заемания: Георги (просрочие), Йоана (лимит 3)
        Assert.Contains("просрочени книги", app.Library.PreviewLoan(reader("R-0002").Id, copy("INV-0006").BookCopyId).Message);
        Assert.Contains("максимумът е 3", app.Library.PreviewLoan(reader("R-0005").Id, copy("INV-0012").BookCopyId).Message);

        // Стъпка 7 – Връщане от Георги (INV-0005) със закъснение, после той отново може да заема
        var georgiLoan = Assert.Single(app.Library.GetActiveLoans("INV-0005"));
        Assert.Contains("6 дни закъснение", app.Library.ReturnCopy(georgiLoan.LoanId).Message);
        Assert.True(app.Library.LendCopy(reader("R-0002").Id, copy("INV-0006").BookCopyId).Success);

        // Стъпка 8 – История на Георги: 1 върната и 1 активна
        var history = app.Library.GetReaderHistory(reader("R-0002").Id);
        Assert.Equal(2, history.Count);
        Assert.Single(history, h => h.ReturnDate == today);

        // Стъпка 9 – „Начало“: остава 1 просрочено (Николай)
        Assert.Equal("Николай Стоянов", Assert.Single(app.Library.GetOverdueLoans()).ReaderName);

        // Стъпка 10 – Затваряне и „Демо-продължи“: всичко е запазено
        app.Dispose();
        using var reopened = LibraryApp.Open(DemoFile, new FixedClock(today));
        Assert.Equal(CopyStatus.OnLoan, reopened.Catalog.Search("INV-0014").Single().Status);
        Assert.Equal("R-0008", reopened.Readers.Search("Стефан").Single().CardNumber);

        // Стъпка 11 – Втори прозорец върху същите данни се отказва (DEF-01)
        Assert.Throws<SchoolLibrary.Application.Abstractions.DataStoreException>(() => LibraryApp.Open(DemoFile));
    }
}
