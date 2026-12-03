using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Application.Models;

/// <summary>Ред в каталога: екземпляр + данни за заглавието + изчислен статус (FR-04, FR-05).</summary>
public record CatalogItem(
    int BookCopyId,
    int BookId,
    string InventoryNumber,
    string Title,
    string Author,
    string? Publisher,
    int? Year,
    CopyStatus Status);
