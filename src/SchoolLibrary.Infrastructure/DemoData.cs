using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure;

/// <summary>
/// Демонстрационни данни за защитата (PB-21). Пазят се в отделна папка, така че
/// реалните данни на библиотеката никога не се пипат. Датите са спрямо днешния ден,
/// затова в деня на демонстрацията винаги има точно две просрочени заемания,
/// читател на лимита от 3 книги и история на върната книга.
/// Сценарият на демонстрацията е в presentation/demo_script.md.
/// </summary>
public static class DemoData
{
    /// <summary>%LOCALAPPDATA%\SchoolLibrary\demo\library.json</summary>
    public static string DefaultDemoFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SchoolLibrary",
            "demo",
            "library.json");

    /// <summary>
    /// Изтрива демо файла, резервното му копие и временните файлове (но не и заключването),
    /// за да започне демонстрацията от едно и също начало.
    /// </summary>
    public static void Reset(string demoFilePath)
    {
        foreach (var path in new[] { demoFilePath, demoFilePath + ".bak", demoFilePath + ".tmp" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(demoFilePath));
        if (directory is not null && Directory.Exists(directory))
        {
            foreach (var damaged in Directory.GetFiles(directory, Path.GetFileName(demoFilePath) + ".damaged-*"))
            {
                File.Delete(damaged);
            }
        }
    }

    /// <summary>
    /// Попълва празно хранилище с примерни данни чрез истинските услуги – значи всички
    /// бизнес правила се спазват, както при реална работа.
    /// </summary>
    /// <exception cref="InvalidOperationException">Хранилището не е празно.</exception>
    public static void Seed(JsonDataStore store, DateOnly today)
    {
        if (store.Data.Books.Count > 0 || store.Data.Readers.Count > 0)
        {
            throw new InvalidOperationException("Демо данните се зареждат само в празна библиотека.");
        }

        var clock = new MovableClock(today);
        var app = LibraryApp.Create(store, clock);

        // ---------- Книги и екземпляри ----------
        int AddBook(string title, string author, string? publisher, int? year, params string[] inventoryNumbers)
        {
            var first = Check(app.Catalog.AddBookWithCopy(new Book { Title = title, Author = author, Publisher = publisher, Year = year }, inventoryNumbers[0]));
            foreach (var number in inventoryNumbers.Skip(1))
            {
                Check(app.Catalog.AddCopy(first.BookId, number));
            }

            return first.BookId;
        }

        AddBook("Под игото", "Иван Вазов", "Просвета", 2019, "INV-0001", "INV-0002", "INV-0003");
        AddBook("Немили-недраги", "Иван Вазов", "Просвета", 2018, "INV-0004");
        AddBook("Тютюн", "Димитър Димов", "Захарий Стоянов", 2017, "INV-0005", "INV-0006");
        AddBook("Железният светилник", "Димитър Талев", "Захарий Стоянов", 2016, "INV-0007");
        AddBook("Бай Ганьо", "Алеко Константинов", "Изток-Запад", 2020, "INV-0008", "INV-0009");
        AddBook("Време разделно", "Антон Дончев", "Бард", 2015, "INV-0010");
        AddBook("Малкият принц", "Антоан дьо Сент-Екзюпери", "Пан", 2021, "INV-0011", "INV-0012");
        AddBook("Хари Потър и философският камък", "Дж. К. Роулинг", "Егмонт", 2014, "INV-0013");

        // ---------- Читатели ----------
        int AddReader(string first, string last, ReaderType type, string? schoolClass = null) =>
            Check(app.Readers.AddReader(new Reader { FirstName = first, LastName = last, Type = type, SchoolClass = schoolClass })).Id;

        var maria = AddReader("Мария", "Иванова", ReaderType.Student, "10Б");      // R-0001
        var georgi = AddReader("Георги", "Петров", ReaderType.Student, "10Б");     // R-0002
        var elena = AddReader("Елена", "Димитрова", ReaderType.Student, "11А");    // R-0003
        var nikolay = AddReader("Николай", "Стоянов", ReaderType.Student, "8В");   // R-0004
        var yoana = AddReader("Йоана", "Колева", ReaderType.Student, "12А");       // R-0005
        var teacher = AddReader("Петър", "Георгиев", ReaderType.Teacher);          // R-0006
        var graduate = AddReader("Иван", "Тодоров", ReaderType.Student, "12Б");    // R-0007

        // ---------- Заемания – в миналото, чрез истинската услуга ----------
        void Lend(int reader, string inventoryNumber, int daysAgo)
        {
            clock.Today = today.AddDays(-daysAgo);
            Check(app.Library.LendCopy(reader, CopyId(inventoryNumber)));
        }

        void Return(string inventoryNumber, int daysAgo)
        {
            clock.Today = today.AddDays(-daysAgo);
            var loan = Check(app.Library.FindActiveLoanByInventoryNumber(inventoryNumber));
            Check(app.Library.ReturnCopy(loan.LoanId));
        }

        int CopyId(string inventoryNumber) => app.Catalog.Search(inventoryNumber).Single(c => c.InventoryNumber == inventoryNumber).BookCopyId;

        Lend(maria, "INV-0009", daysAgo: 30);     // история: върната навреме
        Return("INV-0009", daysAgo: 18);
        Lend(georgi, "INV-0005", daysAgo: 20);    // просрочена с 6 дни → Георги е блокиран
        Lend(nikolay, "INV-0010", daysAgo: 16);   // просрочена с 2 дни
        Lend(elena, "INV-0008", daysAgo: 10);
        Lend(elena, "INV-0001", daysAgo: 5);
        Lend(teacher, "INV-0007", daysAgo: 3);
        Lend(yoana, "INV-0004", daysAgo: 2);      // Йоана – 3 книги, на лимита
        Lend(yoana, "INV-0011", daysAgo: 1);
        Lend(yoana, "INV-0002", daysAgo: 1);

        clock.Today = today;
        Check(app.Readers.SetReaderActive(graduate, isActive: false));                 // завършил
        Check(app.Catalog.SetCopyActive(CopyId("INV-0013"), isActive: false));         // изгубен екземпляр
    }

    private static T Check<T>(OperationResult<T> result) =>
        result.Success ? result.Value! : throw new InvalidOperationException("Демо данните не могат да бъдат заредени: " + result.Message);

    private static void Check(OperationResult result)
    {
        if (!result.Success)
        {
            throw new InvalidOperationException("Демо данните не могат да бъдат заредени: " + result.Message);
        }
    }

    private sealed class MovableClock : IClock
    {
        public MovableClock(DateOnly today) => Today = today;

        public DateOnly Today { get; set; }
    }
}
