using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Модул „Читатели“ – FR-03, FR-11, FR-12, BR-10.</summary>
[Trait(TestCategory.Name, TestCategory.Integration)]
public class ReaderServiceTests : IDisposable
{
    private readonly TestLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private static Reader Student(string first = "Мария", string last = "Иванова", string? schoolClass = "10Б", string card = "") => new()
    {
        FirstName = first,
        LastName = last,
        Type = ReaderType.Student,
        SchoolClass = schoolClass,
        CardNumber = card,
    };

    private static Reader Teacher(string first = "Петър", string last = "Георгиев") => new()
    {
        FirstName = first,
        LastName = last,
        Type = ReaderType.Teacher,
    };

    // ---------- Добавяне ----------

    [Fact]
    public void AddReader_ValidStudent_IsSavedAndActive()
    {
        var result = _library.Readers.AddReader(Student());

        Assert.True(result.Success, result.Message);
        var reader = Assert.Single(_library.Readers.Search(null));
        Assert.Equal("Мария Иванова", reader.FullName);
        Assert.Equal(ReaderType.Student, reader.Type);
        Assert.Equal("10Б", reader.SchoolClass);
        Assert.True(reader.IsActive);
    }

    [Fact]
    public void AddReader_Teacher_DoesNotNeedClass_AndClassIsIgnored()
    {
        var teacher = Teacher();
        teacher.SchoolClass = "10Б";

        var result = _library.Readers.AddReader(teacher);

        Assert.True(result.Success, result.Message);
        Assert.Null(result.Value!.SchoolClass);
    }

    [Theory]
    [InlineData("10 б", "10Б")]
    [InlineData("5", "5")]
    [InlineData("12a", "12A")]
    public void AddReader_SchoolClass_IsNormalized(string input, string expected)
    {
        var result = _library.Readers.AddReader(Student(schoolClass: input));

        Assert.True(result.Success, result.Message);
        Assert.Equal(expected, result.Value!.SchoolClass);
    }

    [Theory]
    [InlineData("", "Иванова", "Името е задължително поле.")]
    [InlineData("Мария", "  ", "Фамилията е задължително поле.")]
    [InlineData("Мария1", "Иванова", "Името може да съдържа само букви")]
    public void AddReader_InvalidName_IsRejected(string first, string last, string expectedMessage)
    {
        var result = _library.Readers.AddReader(Student(first, last));

        Assert.False(result.Success);
        Assert.Contains(expectedMessage, result.Message);
        Assert.Empty(_library.Readers.Search(null));
    }

    [Fact]
    public void AddReader_HyphenatedName_IsAccepted()
    {
        var result = _library.Readers.AddReader(Student(first: "Анна-Мария"));

        Assert.True(result.Success, result.Message);
    }

    [Theory]
    [InlineData(null, "За ученик класът е задължителен.")]
    [InlineData("13", "Класът трябва да е число от 1 до 12")]
    [InlineData("0А", "Класът трябва да е число от 1 до 12")]
    [InlineData("10БВ", "Класът трябва да е число от 1 до 12")]
    public void AddReader_StudentWithInvalidClass_IsRejected(string? schoolClass, string expectedMessage)
    {
        var result = _library.Readers.AddReader(Student(schoolClass: schoolClass));

        Assert.False(result.Success);
        Assert.Contains(expectedMessage, result.Message);
    }

    [Fact]
    public void AddReader_WithoutType_IsRejected()
    {
        var reader = Teacher();
        reader.Type = default;

        var result = _library.Readers.AddReader(reader);

        Assert.False(result.Success);
        Assert.Contains("Изберете тип", result.Message);
    }

    // ---------- Уникален идентификатор на читател ----------

    [Fact]
    public void AddReader_WithoutCardNumber_GetsSequentialUniqueNumbers()
    {
        var first = _library.Readers.AddReader(Student()).Value!;
        var second = _library.Readers.AddReader(Teacher()).Value!;

        Assert.Equal("R-0001", first.CardNumber);
        Assert.Equal("R-0002", second.CardNumber);
    }

    [Fact]
    public void AddReader_GeneratedNumber_SkipsNumbersAlreadyTaken()
    {
        _library.Readers.AddReader(Student(card: "R-0007"));

        var next = _library.Readers.AddReader(Teacher()).Value!;

        Assert.Equal("R-0008", next.CardNumber);
    }

    [Theory]
    [InlineData("R-0001")]
    [InlineData("r-0001")]
    [InlineData(" R-0001 ")]
    public void AddReader_DuplicateCardNumber_IsRejected(string duplicate)
    {
        _library.Readers.AddReader(Student(card: "R-0001"));

        var result = _library.Readers.AddReader(WithCard(Teacher(), duplicate));

        Assert.False(result.Success);
        Assert.Contains("вече е дадена на друг читател", result.Message);
        Assert.Single(_library.Readers.Search(null));
    }

    [Fact]
    public void TwoReadersWithSameName_AreAllowed_BecauseCardNumbersDiffer()
    {
        var first = _library.Readers.AddReader(Student()).Value!;
        var second = _library.Readers.AddReader(Student()).Value!;

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(first.CardNumber, second.CardNumber);
    }

    // ---------- Редакция ----------

    [Fact]
    public void UpdateReader_ValidData_IsSaved()
    {
        var reader = _library.Readers.AddReader(Student()).Value!;
        reader.SchoolClass = "11Б";
        reader.LastName = "Петрова";

        var result = _library.Readers.UpdateReader(reader);

        Assert.True(result.Success, result.Message);
        var saved = _library.Readers.GetById(reader.Id)!;
        Assert.Equal("11Б", saved.SchoolClass);
        Assert.Equal("Петрова", saved.LastName);
    }

    [Fact]
    public void UpdateReader_CardNumberOfAnotherReader_IsRejected()
    {
        var first = _library.Readers.AddReader(Student()).Value!;
        var second = _library.Readers.AddReader(Teacher()).Value!;
        second.CardNumber = first.CardNumber;

        var result = _library.Readers.UpdateReader(second);

        Assert.False(result.Success);
        Assert.Equal("R-0002", _library.Readers.GetById(second.Id)!.CardNumber);
    }

    [Fact]
    public void UpdateReader_EmptyCardNumber_IsRejected()
    {
        var reader = _library.Readers.AddReader(Student()).Value!;
        reader.CardNumber = "";

        var result = _library.Readers.UpdateReader(reader);

        Assert.False(result.Success);
        Assert.Contains("Номерът на читателската карта е задължителен.", result.Message);
    }

    [Fact]
    public void UpdateReader_InvalidData_LeavesStoredReaderUnchanged()
    {
        var reader = _library.Readers.AddReader(Student()).Value!;
        reader.FirstName = "";

        Assert.False(_library.Readers.UpdateReader(reader).Success);
        Assert.Equal("Мария", _library.Readers.GetById(reader.Id)!.FirstName);
    }

    [Fact]
    public void UpdateReader_CannotChangeActivity()
    {
        var reader = _library.Readers.AddReader(Student()).Value!;
        _library.Readers.SetReaderActive(reader.Id, isActive: false);
        reader.IsActive = true;

        _library.Readers.UpdateReader(reader);

        Assert.False(_library.Readers.GetById(reader.Id)!.IsActive);
    }

    // ---------- Активност (BR-10) ----------

    [Fact]
    public void SetReaderActive_TogglesStatus_AndKeepsReader()
    {
        var reader = _library.Readers.AddReader(Student()).Value!;

        Assert.True(_library.Readers.SetReaderActive(reader.Id, isActive: false).Success);
        Assert.False(_library.Readers.GetById(reader.Id)!.IsActive);

        Assert.True(_library.Readers.SetReaderActive(reader.Id, isActive: true).Success);
        Assert.True(_library.Readers.GetById(reader.Id)!.IsActive);
    }

    [Fact]
    public void SetReaderActive_UnknownReader_IsRejected()
    {
        Assert.False(_library.Readers.SetReaderActive(999, isActive: false).Success);
    }

    // ---------- Търсене ----------

    [Theory]
    [InlineData("мария")]
    [InlineData("Мария Иванова")]
    [InlineData("R-0001")]
    [InlineData("10б")]
    public void Search_ByNameCardOrClass_FindsReader(string query)
    {
        _library.Readers.AddReader(Student());
        _library.Readers.AddReader(Teacher());

        var reader = Assert.Single(_library.Readers.Search(query));

        Assert.Equal("Мария", reader.FirstName);
    }

    [Fact]
    public void Search_ResultIsSortedByLastName()
    {
        _library.Readers.AddReader(Student("Мария", "Иванова"));
        _library.Readers.AddReader(Teacher("Петър", "Георгиев"));
        _library.Readers.AddReader(Student("Ана", "Атанасова", "7А"));

        var names = _library.Readers.Search(null).Select(r => r.LastName);

        Assert.Equal(new[] { "Атанасова", "Георгиев", "Иванова" }, names);
    }

    // ---------- Съхранение (FR-12) ----------

    [Fact]
    public void Readers_SurviveApplicationRestart()
    {
        var student = _library.Readers.AddReader(Student()).Value!;
        _library.Readers.AddReader(Teacher());
        _library.Readers.SetReaderActive(student.Id, isActive: false);

        _library.Restart();

        Assert.Equal(2, _library.Readers.Search(null).Count);
        Assert.False(_library.Readers.GetById(student.Id)!.IsActive);
        Assert.Equal("R-0003", _library.Readers.AddReader(Student("Ана", "Атанасова")).Value!.CardNumber);
    }

    private static Reader WithCard(Reader reader, string card)
    {
        reader.CardNumber = card;
        return reader;
    }
}
