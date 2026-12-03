using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Infrastructure;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>
/// Регресионни тестове за дефектите от tests/defects.md. Всеки тест възпроизвежда
/// стъпките от регистъра; след поправката той гарантира, че дефектът не се връща.
/// </summary>
[Trait(TestCategory.Name, TestCategory.Regression)]
public class RegressionTests : IDisposable
{
    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private LibraryApp App => _library.App;

    /// <summary>
    /// DEF-01 – Ако програмата се отвори два пъти (напр. двоен клик), двата прозореца
    /// записват върху един файл и промените на единия изчезват.
    /// </summary>
    [Fact]
    [Trait("Defect", "DEF-01")]
    public void DEF01_SecondInstance_CannotOpenSameDataFile()
    {
        var error = Assert.Throws<DataStoreException>(() => LibraryApp.Open(_library.DataFilePath));

        Assert.Contains("вече е отворена", error.Message);
    }

    [Fact]
    [Trait("Defect", "DEF-01")]
    public void DEF01_AfterClosing_DataFileCanBeOpenedAgain()
    {
        App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001");
        App.Dispose();

        using var reopened = LibraryApp.Open(_library.DataFilePath);

        Assert.Single(reopened.Catalog.Search(null));
    }

    /// <summary>
    /// DEF-02 – „Нова книга“ с вече съществуващо заглавие създава второ заглавие вместо екземпляр;
    /// наличността „по заглавия“ се разделя на два реда.
    /// </summary>
    [Fact]
    [Trait("Defect", "DEF-02")]
    public void DEF02_SameBookAddedTwice_IsRejected_WithHintToAddCopy()
    {
        App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов", Year = 2019 }, "INV-0001");

        var result = App.Catalog.AddBookWithCopy(new Book { Title = "под  игото", Author = "иван вазов", Year = 2019 }, "INV-0002");

        Assert.False(result.Success);
        Assert.Contains("Добави екземпляр", result.Message);
        Assert.Single(App.Catalog.SearchTitles("игото"));
    }

    [Fact]
    [Trait("Defect", "DEF-02")]
    public void DEF02_DifferentEdition_IsStillAllowed()
    {
        App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов", Year = 2019 }, "INV-0001");

        var result = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов", Year = 1894 }, "INV-0002");

        Assert.True(result.Success, result.Message);
    }

    /// <summary>
    /// DEF-03 – Инвентарен номер с кирилска „А“ (А-001) и с латинска „A“ (A-001) се приемат като
    /// различни, макар етикетите да изглеждат еднакво; търсенето на „а-001“ на кирилица не намира „A-001“.
    /// </summary>
    [Fact]
    [Trait("Defect", "DEF-03")]
    public void DEF03_LookAlikeCyrillicInventoryNumber_IsDuplicate()
    {
        App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "A-001");   // латинско A

        var result = App.Catalog.AddBookWithCopy(new Book { Title = "Тютюн", Author = "Димитър Димов" }, "А-001"); // кирилско А

        Assert.False(result.Success);
        Assert.Contains("вече е използван", result.Message);
    }

    [Fact]
    [Trait("Defect", "DEF-03")]
    public void DEF03_SearchWithCyrillicLookAlike_FindsLatinInventoryNumber()
    {
        App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "KA-007");  // латиница

        Assert.Single(App.Catalog.Search("ка-007"));   // кирилица
        Assert.Single(App.Catalog.SearchTitles("КА-007"));
    }

    /// <summary>
    /// DEF-04 – Деактивиране на читател, който още има книги, минава без предупреждение;
    /// библиотекарят не разбира, че книгите трябва да бъдат прибрани.
    /// </summary>
    [Fact]
    [Trait("Defect", "DEF-04")]
    public void DEF04_DeactivatingReaderWithBooks_WarnsAboutBooksToReturn()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;
        var copy = App.Catalog.AddBookWithCopy(new Book { Title = "Под игото", Author = "Иван Вазов" }, "INV-0001").Value!.Id;
        App.Library.LendCopy(reader, copy);

        var result = App.Readers.SetReaderActive(reader, isActive: false);

        Assert.True(result.Success, result.Message);
        Assert.Contains("1 книга за връщане", result.Message);
    }

    [Fact]
    [Trait("Defect", "DEF-04")]
    public void DEF04_DeactivatingReaderWithoutBooks_HasNoWarning()
    {
        var reader = App.Readers.AddReader(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Teacher }).Value!.Id;

        var result = App.Readers.SetReaderActive(reader, isActive: false);

        Assert.DoesNotContain("за връщане", result.Message);
    }
}
