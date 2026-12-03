using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Abstractions;

public interface IUserRepository : IRepository<SystemUser>
{
    SystemUser? GetByUsername(string username);
}
