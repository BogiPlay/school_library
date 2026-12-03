using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Services;
using SchoolLibrary.Application.Validation;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>Добавяне на още един физически екземпляр към съществуващо заглавие.</summary>
public class AddCopyForm : EditDialogBase
{
    private readonly CatalogService _catalog;
    private readonly int _bookId;
    private readonly TextBox _inventoryNumber = new() { MaxLength = BookValidator.InventoryNumberMaxLength, CharacterCasing = CharacterCasing.Upper };

    public AddCopyForm(CatalogService catalog, int bookId, string title, string author)
        : base("Нов екземпляр")
    {
        _catalog = catalog;
        _bookId = bookId;

        AddField("Книга", new Label { Text = $"{title} – {author}", AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        AddField("Инвентарен номер *", _inventoryNumber);
    }

    /// <summary>Id на създадения екземпляр – за да бъде избран в каталога (DEF-06).</summary>
    public int? CreatedCopyId { get; private set; }

    protected override OperationResult Save()
    {
        var result = _catalog.AddCopy(_bookId, _inventoryNumber.Text);
        CreatedCopyId = result.Value?.Id;
        return result;
    }
}
