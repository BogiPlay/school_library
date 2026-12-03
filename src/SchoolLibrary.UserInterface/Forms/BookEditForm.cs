using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Application.Validation;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>Нова книга (заглавие + първи екземпляр) или редакция на избрания екземпляр и неговото заглавие.</summary>
public class BookEditForm : EditDialogBase
{
    private readonly CatalogService _catalog;
    private readonly CatalogItem? _existing;

    private readonly TextBox _title = new() { MaxLength = BookValidator.TitleMaxLength };
    private readonly TextBox _author = new() { MaxLength = BookValidator.AuthorMaxLength };
    private readonly TextBox _publisher = new() { MaxLength = BookValidator.PublisherMaxLength };
    private readonly TextBox _year = new() { MaxLength = 4 };
    private readonly TextBox _inventoryNumber = new() { MaxLength = BookValidator.InventoryNumberMaxLength, CharacterCasing = CharacterCasing.Upper };

    public BookEditForm(CatalogService catalog, CatalogItem? existing)
        : base(existing is null ? "Нова книга" : "Редакция на книга")
    {
        _catalog = catalog;
        _existing = existing;

        AddField("Заглавие *", _title);
        AddField("Автор *", _author);
        AddField("Издателство", _publisher);
        AddField("Година", _year);
        AddField("Инвентарен номер *", _inventoryNumber);
        AddHint(existing is null
            ? "Уникален номер на физическия екземпляр, напр. INV-0001. Още екземпляри се добавят от „Добави екземпляр“."
            : "Промените в заглавие, автор, издателство и година важат за всички екземпляри на книгата.");

        if (existing is not null)
        {
            _title.Text = existing.Title;
            _author.Text = existing.Author;
            _publisher.Text = existing.Publisher;
            _year.Text = existing.Year?.ToString();
            _inventoryNumber.Text = existing.InventoryNumber;
        }
    }

    protected override OperationResult Save()
    {
        int? year = null;
        if (!string.IsNullOrWhiteSpace(_year.Text))
        {
            if (!int.TryParse(_year.Text.Trim(), out var parsed))
            {
                return OperationResult.Fail("Годината трябва да е цяло число, напр. 2019.");
            }

            year = parsed;
        }

        var book = new Book
        {
            Id = _existing?.BookId ?? 0,
            Title = _title.Text,
            Author = _author.Text,
            Publisher = _publisher.Text,
            Year = year,
        };

        return _existing is null
            ? _catalog.AddBookWithCopy(book, _inventoryNumber.Text)
            : _catalog.UpdateBookAndCopy(book, _existing.BookCopyId, _inventoryNumber.Text);
    }
}
