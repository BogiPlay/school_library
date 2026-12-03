using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Application.Validation;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>Нов читател или редакция на съществуващ.</summary>
public class ReaderEditForm : EditDialogBase
{
    private readonly ReaderService _readers;
    private readonly Reader? _existing;

    private readonly TextBox _firstName = new() { MaxLength = ReaderValidator.NameMaxLength };
    private readonly TextBox _lastName = new() { MaxLength = ReaderValidator.NameMaxLength };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _schoolClass = new() { MaxLength = 4, CharacterCasing = CharacterCasing.Upper };
    private readonly TextBox _cardNumber = new() { MaxLength = ReaderValidator.CardNumberMaxLength, CharacterCasing = CharacterCasing.Upper };

    public ReaderEditForm(ReaderService readers, Reader? existing)
        : base(existing is null ? "Нов читател" : "Редакция на читател")
    {
        _readers = readers;
        _existing = existing;

        _type.Items.AddRange(new object[] { "Ученик", "Учител" });
        _type.SelectedIndexChanged += (_, _) => _schoolClass.Enabled = _type.SelectedIndex == 0;

        AddField("Име *", _firstName);
        AddField("Фамилия *", _lastName);
        AddField("Тип *", _type);
        AddField("Клас", _schoolClass);
        AddHint("Задължителен за ученик, напр. 10Б.");
        AddField("Читателска карта", _cardNumber);
        AddHint(existing is null
            ? "Оставете празно – системата ще даде следващия свободен номер (R-0001, R-0002…)."
            : "Уникален номер на читателя.");

        if (existing is not null)
        {
            _firstName.Text = existing.FirstName;
            _lastName.Text = existing.LastName;
            _type.SelectedIndex = existing.Type == ReaderType.Teacher ? 1 : 0;
            _schoolClass.Text = existing.SchoolClass;
            _cardNumber.Text = existing.CardNumber;
        }
        else
        {
            _type.SelectedIndex = 0;
        }
    }

    protected override OperationResult Save()
    {
        var reader = new Reader
        {
            Id = _existing?.Id ?? 0,
            CardNumber = _cardNumber.Text,
            FirstName = _firstName.Text,
            LastName = _lastName.Text,
            Type = _type.SelectedIndex switch
            {
                0 => ReaderType.Student,
                1 => ReaderType.Teacher,
                _ => default,
            },
            SchoolClass = _schoolClass.Text,
            IsActive = _existing?.IsActive ?? true,
        };

        return _existing is null ? _readers.AddReader(reader) : _readers.UpdateReader(reader);
    }
}
