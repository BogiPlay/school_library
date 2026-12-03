using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure;
using SchoolLibrary.Infrastructure.Storage;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>
/// Системни (end-to-end) тестове: пълните сценарии на библиотекаря през интегрираните
/// модули „Книги“, „Читатели“ и „Заемания“ (<see cref="LibraryApp"/>), с реален файл с данни
/// и рестартиране на програмата между стъпките. Номерата ST-xx са от tests/test_plan.md.
/// </summary>
[Trait(TestCategory.Name, TestCategory.System)]
public class SystemTests : IDisposable
{
    private static readonly DateOnly Day1 = new(2026, 12, 3);

    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private LibraryApp App => _library.App;

    /// <summary>
    /// ST-01 – Основният сценарий от начало до край: празна библиотека → книги и читатели →
    /// търсене → заемане → рестартиране → връщане → история и справка.
    /// </summary>
    [Fact]
    public void ST01_MainScenario_FromEmptyLibraryToReturn()
    {
        // 1. Първо стартиране – празна библиотека
        Assert.Equal(0, App.Library.GetReport().TotalCopies);

        // 2. Модул „Книги“: две заглавия, едното с два екземпляра
        var podIgoto = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов", Year = 2019 }, "INV-0001");
        Assert.True(podIgoto.Success, podIgoto.Message);
        Assert.True(App.Catalog.AddCopy(podIgoto.Value!.BookId, "INV-0002").Success);
        Assert.True(App.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "INV-0003").Success);

        // 3. Модул „Читатели“: ученик и учител, карти се генерират автоматично
        var student = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Student, SchoolClass = "10б" });
        var teacher = App.Readers.AddReader(new Reader { FirstName = "Петър", LastName = "Георгиев", Type = ReaderType.Teacher });
        Assert.True(student.Success && teacher.Success);
        Assert.Equal("R-0001", student.Value!.CardNumber);
        Assert.Equal("10Б", student.Value.SchoolClass);

        // 4. Търсене: „Имате ли Под игото?“ → да, 2 от 2
        var title = Assert.Single(App.Catalog.SearchTitles("вазов игото"));
        Assert.Equal(2, title.AvailableCopies);

        // 5. Модул „Заемания“: преглед и заемане
        var copyId = App.Catalog.Search("INV-0001").Single().BookCopyId;
        var preview = App.Library.PreviewLoan(student.Value.Id, copyId);
        Assert.True(preview.Success, preview.Message);
        Assert.Equal(new DateOnly(2026, 12, 17), preview.Value!.DueDate);
        var loan = App.Library.LendCopy(student.Value.Id, copyId);
        Assert.True(loan.Success, loan.Message);

        // 6. Каталогът и справката отразяват заемането
        Assert.Equal(CopyStatus.OnLoan, App.Catalog.Search("INV-0001").Single().Status);
        Assert.Equal(1, App.Catalog.SearchTitles("игото").Single().AvailableCopies);
        var report = App.Library.GetReport();
        Assert.Equal((2, 1, 0), (report.AvailableCopies, report.CopiesOnLoan, report.OverdueLoans));

        // 7. Затваряне и ново стартиране след 5 дни
        _library.Clock.Today = Day1.AddDays(5);
        _library.Restart();
        var active = Assert.Single(App.Library.GetActiveLoans("INV-0001"));
        Assert.Equal("Мария Иванова", active.ReaderName);

        // 8. Връщане
        var returned = App.Library.ReturnCopy(active.LoanId);
        Assert.True(returned.Success, returned.Message);

        // 9. Всичко е отново налично, историята е запазена
        Assert.Equal(CopyStatus.Available, App.Library.GetCopyStatus(copyId));
        var history = Assert.Single(App.Library.GetReaderHistory(student.Value.Id));
        Assert.Equal(Day1.AddDays(5), history.ReturnDate);
        Assert.Equal(3, App.Library.GetReport().AvailableCopies);

        // 10. След още едно рестартиране нищо не е изгубено
        _library.Restart();
        Assert.Equal(3, App.Library.GetReport().TotalCopies);
        Assert.Equal(2, App.Readers.Search(null).Count);
        Assert.Single(App.Library.GetReaderHistory(student.Value.Id));
    }

    /// <summary>ST-02 – Просрочие: заемане → минава срокът → блокиране → късно връщане → отблокиране.</summary>
    [Fact]
    public void ST02_OverdueScenario()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var first = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        var second = App.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "INV-0002").Value!.Id;
        var loan = App.Library.LendCopy(reader, first).Value!;

        _library.Clock.Today = Day1.AddDays(20);
        _library.Restart();

        Assert.Equal(1, App.Library.GetReport().OverdueLoans);
        Assert.Equal(6, Assert.Single(App.Library.GetOverdueLoans()).DaysOverdue);
        Assert.True(App.Catalog.Search("INV-0001").Single().IsOverdue);
        Assert.False(App.Library.LendCopy(reader, second).Success);

        var returned = App.Library.ReturnCopy(loan.Id);
        Assert.Contains("6 дни закъснение", returned.Message);
        Assert.Empty(App.Library.GetOverdueLoans());
        Assert.True(App.Library.LendCopy(reader, second).Success);
    }

    /// <summary>ST-03 – Лимит от 3 книги: четвъртата се отказва, след връщане се разрешава.</summary>
    [Fact]
    public void ST03_LoanLimitScenario()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var book = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!;
        var copies = new List<int> { book.Id };
        for (var i = 2; i <= 4; i++)
        {
            copies.Add(App.Catalog.AddCopy(book.BookId, $"INV-000{i}").Value!.Id);
        }

        var loans = copies.Take(3).Select(c => App.Library.LendCopy(reader, c).Value!).ToList();
        Assert.False(App.Library.LendCopy(reader, copies[3]).Success);

        App.Library.ReturnCopy(loans[0].Id);
        Assert.True(App.Library.LendCopy(reader, copies[3]).Success);
        Assert.Equal(1, App.Catalog.SearchTitles("игото").Single().AvailableCopies); // върнатият екземпляр
    }

    /// <summary>ST-04 – Екземпляр: не може да се извади от употреба, докато е зает; неактивен не се заема.</summary>
    [Fact]
    public void ST04_CopyLifecycleScenario()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var copy = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        var loan = App.Library.LendCopy(reader, copy).Value!;

        Assert.False(App.Catalog.SetCopyActive(copy, isActive: false).Success);
        App.Library.ReturnCopy(loan.Id);
        Assert.True(App.Catalog.SetCopyActive(copy, isActive: false).Success);
        Assert.False(App.Library.LendCopy(reader, copy).Success);

        Assert.True(App.Catalog.SetCopyActive(copy, isActive: true).Success);
        Assert.True(App.Library.LendCopy(reader, copy).Success);
        Assert.Equal(2, App.Library.GetReaderHistory(reader).Count);
    }

    /// <summary>
    /// ST-05 – Читател: деактивиран читател с книга остава в активните заемания,
    /// не може да заема нови, но може да върне книгата; след активиране – отново заема.
    /// </summary>
    [Fact]
    public void ST05_ReaderLifecycleScenario()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var first = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        var second = App.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "INV-0002").Value!.Id;
        var loan = App.Library.LendCopy(reader, first).Value!;

        Assert.True(App.Readers.SetReaderActive(reader, isActive: false).Success);
        Assert.Single(App.Library.GetActiveLoans());
        Assert.False(App.Library.LendCopy(reader, second).Success);
        Assert.True(App.Library.ReturnCopy(loan.Id).Success);

        App.Readers.SetReaderActive(reader, isActive: true);
        Assert.True(App.Library.LendCopy(reader, second).Success);
    }

    /// <summary>ST-06 – Повреден файл: програмата не стартира с празни данни, възстановява резервното копие.</summary>
    [Fact]
    public void ST06_CorruptedDataFileScenario()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var copy = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        App.Library.LendCopy(reader, copy);                 // последният запис – .bak пази състоянието преди него
        App.Dispose();
        File.WriteAllText(_library.DataFilePath, "{ \"Books\": [ { \"Id\": 1, ");   // спиране на тока по време на запис

        Assert.Throws<DataStoreException>(() => LibraryApp.Open(_library.DataFilePath));

        var store = new JsonDataStore(_library.DataFilePath);
        Assert.True(store.HasBackup);
        store.RestoreFromBackup();
        using var restored = LibraryApp.Create(store, _library.Clock);
        Assert.Equal("INV-0001", Assert.Single(restored.Catalog.Search(null)).InventoryNumber);
        Assert.Single(restored.Readers.Search(null));
        Assert.Empty(restored.Library.GetActiveLoans());    // губи се само последната промяна
        Assert.True(restored.Library.LendCopy(reader, copy).Success);
    }

    /// <summary>ST-07 – Двойно заемане: и след рестартиране екземплярът не може да се заеме втори път.</summary>
    [Fact]
    public void ST07_NoDoubleLoanAcrossRestarts()
    {
        var maria = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var petar = App.Readers.AddReader(new Reader { FirstName = "Петър", LastName = "Петров", Type = ReaderType.Teacher }).Value!.Id;
        var copy = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        App.Library.LendCopy(maria, copy);

        _library.Restart();

        Assert.False(App.Library.LendCopy(petar, copy).Success);
        Assert.False(App.Library.LendCopy(maria, copy).Success);
        Assert.Single(App.Library.GetActiveLoans());
    }

    /// <summary>ST-08 – Целият учебен срок: 30 читатели, 60 екземпляра, 90 операции; справките остават верни.</summary>
    [Fact]
    public void ST08_BusyTermScenario_ReportsStayConsistent()
    {
        var readers = Enumerable.Range(1, 30)
            .Select(i => App.Readers.AddReader(new Reader { FirstName = "Ученик", LastName = $"Номер{new string('а', i % 5 + 1)}", Type = ReaderType.Student, SchoolClass = $"{i % 12 + 1}А" }).Value!.Id)
            .ToList();
        var book = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!;
        var copies = new List<int> { book.Id };
        for (var i = 2; i <= 60; i++)
        {
            copies.Add(App.Catalog.AddCopy(book.BookId, $"INV-{i:D4}").Value!.Id);
        }

        var random = new Random(2026);
        var openLoans = new List<int>();
        for (var day = 0; day < 90; day++)
        {
            _library.Clock.Today = Day1.AddDays(day);
            if (openLoans.Count > 0 && random.Next(3) == 0)
            {
                var loanId = openLoans[random.Next(openLoans.Count)];
                Assert.True(App.Library.ReturnCopy(loanId).Success);
                openLoans.Remove(loanId);
            }
            else
            {
                var result = App.Library.LendCopy(readers[random.Next(readers.Count)], copies[random.Next(copies.Count)]);
                if (result.Success)
                {
                    openLoans.Add(result.Value!.Id);
                }
            }

            var report = App.Library.GetReport();
            Assert.Equal(report.TotalCopies, report.AvailableCopies + report.CopiesOnLoan + report.InactiveCopies);
            Assert.Equal(openLoans.Count, report.ActiveLoans);
            Assert.Equal(report.CopiesOnLoan, report.ActiveLoans);
        }

        _library.Restart();
        Assert.Equal(openLoans.Count, App.Library.GetActiveLoans().Count);
        Assert.Empty(LibraryDataValidator.FindProblems(App.Store.Data));
    }
}
