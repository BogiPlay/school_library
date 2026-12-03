using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Services;

/// <summary>Вход в системата и проверка на правата според ролята (FR-13, NFR-04).</summary>
public class AuthService
{
    private readonly IUserRepository _users;

    public AuthService(IUserRepository users)
    {
        _users = users;
    }

    /// <summary>Текущо влезлият потребител; null, ако няма вход.</summary>
    public SystemUser? CurrentUser { get; private set; }

    public OperationResult Login(string username, string password)
    {
        // TODO PB-13: сравняване на хеш на паролата, а не на явен текст
        throw new NotImplementedException();
    }

    public void Logout() => CurrentUser = null;
}
