using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

public class UserRepository : JsonRepository<SystemUser>, IUserRepository
{
    public UserRepository(JsonDataStore store) : base(store)
    {
    }

    protected override List<SystemUser> Items => Store.Data.Users;

    protected override SystemUser Copy(SystemUser entity) => entity.Clone();

    public SystemUser? GetByUsername(string username) =>
        FirstOrDefault(u => string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));
}
