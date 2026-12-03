using SchoolLibrary.Application.Validation;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Компонентни тестове: валидаторите самостоятелно, без хранилище и файл.</summary>
[Trait(TestCategory.Name, TestCategory.Component)]
public class ValidatorTests
{
    [Fact]
    public void BookValidator_ValidBook_HasNoErrors()
    {
        var book = BookValidator.Normalize(new Book { Title = "Под игото", Author = "Иван Вазов", Year = 1894 });

        Assert.Empty(BookValidator.Validate(book, currentYear: 2026));
    }

    [Theory]
    [InlineData(1450, true)]
    [InlineData(2027, true)]
    [InlineData(1449, false)]
    [InlineData(2028, false)]
    public void BookValidator_YearBoundaries(int year, bool valid)
    {
        var book = new Book { Title = "Т", Author = "А", Year = year };

        Assert.Equal(valid, BookValidator.Validate(book, currentYear: 2026).Count == 0);
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void BookValidator_TitleLengthBoundary(int length, bool valid)
    {
        var book = new Book { Title = new string('а', length), Author = "Автор" };

        Assert.Equal(valid, BookValidator.Validate(book, currentYear: 2026).Count == 0);
    }

    [Theory]
    [InlineData("INV-0001", true)]
    [InlineData("2024/15", true)]
    [InlineData("ИНВ-1", true)]
    [InlineData("12345678901234567890", true)]
    [InlineData("123456789012345678901", false)]
    [InlineData("INV 1", false)]
    [InlineData("INV.1", false)]
    [InlineData("", false)]
    public void BookValidator_InventoryNumberFormat(string number, bool valid)
    {
        Assert.Equal(valid, BookValidator.ValidateInventoryNumber(BookValidator.NormalizeInventoryNumber(number)).Count == 0);
    }

    [Fact]
    public void BookValidator_Normalize_CleansWhitespace()
    {
        var book = BookValidator.Normalize(new Book { Title = "  Под \t игото ", Author = "Иван  Вазов", Publisher = "  " });

        Assert.Equal("Под игото", book.Title);
        Assert.Equal("Иван Вазов", book.Author);
        Assert.Null(book.Publisher);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("12", true)]
    [InlineData("10Б", true)]
    [InlineData("12A", true)]
    [InlineData("0", false)]
    [InlineData("13", false)]
    [InlineData("10БВ", false)]
    [InlineData("Б10", false)]
    public void ReaderValidator_SchoolClassBoundaries(string schoolClass, bool valid)
    {
        var reader = ReaderValidator.Normalize(new Reader { FirstName = "Мария", LastName = "Иванова", Type = ReaderType.Student, SchoolClass = schoolClass });

        Assert.Equal(valid, ReaderValidator.Validate(reader).Count == 0);
    }

    [Theory]
    [InlineData("Мария", true)]
    [InlineData("Анна-Мария", true)]
    [InlineData("Д'Артанян", true)]
    [InlineData("Ян Ли", true)]
    [InlineData("-Мария", false)]
    [InlineData("Мария2", false)]
    [InlineData("М@рия", false)]
    public void ReaderValidator_NameFormat(string name, bool valid)
    {
        var reader = ReaderValidator.Normalize(new Reader { FirstName = name, LastName = "Иванова", Type = ReaderType.Teacher });

        Assert.Equal(valid, ReaderValidator.Validate(reader).Count == 0);
    }

    [Theory]
    [InlineData(new string[0], "R-0001")]
    [InlineData(new[] { "R-0001", "R-0002" }, "R-0003")]
    [InlineData(new[] { "R-0009", "R-0002" }, "R-0010")]
    [InlineData(new[] { "КАРТА-5", "R-0003" }, "R-0004")]
    [InlineData(new[] { "R-9999" }, "R-10000")]
    public void ReaderValidator_NextCardNumber(string[] existing, string expected)
    {
        Assert.Equal(expected, ReaderValidator.NextCardNumber(existing));
    }

    [Fact]
    public void ReaderValidator_Teacher_LosesClass_OnNormalize()
    {
        var reader = ReaderValidator.Normalize(new Reader { FirstName = "Петър", LastName = "Петров", Type = ReaderType.Teacher, SchoolClass = "10Б" });

        Assert.Null(reader.SchoolClass);
    }
}
