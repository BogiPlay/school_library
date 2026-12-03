using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Entities;

/// <summary>Потребител, който влиза в системата – библиотекар или администратор (FR-13).</summary>
public class SystemUser : IEntity
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    /// <summary>Само хеш на паролата – паролата никога не се пази в явен вид (NFR-04).</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    /// <summary>Независимо копие – хранилището никога не връща оригиналния обект.</summary>
    public SystemUser Clone() => (SystemUser)MemberwiseClone();
}
