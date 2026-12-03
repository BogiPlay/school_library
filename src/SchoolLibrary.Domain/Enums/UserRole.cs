namespace SchoolLibrary.Domain.Enums;

/// <summary>Роля на потребител на системата (FR-13).</summary>
public enum UserRole
{
    /// <summary>Управлява книги, читатели и заемания.</summary>
    Librarian = 1,

    /// <summary>Като библиотекар + управление на потребителски профили.</summary>
    Administrator = 2
}
