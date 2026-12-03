namespace SchoolLibrary.Application.Abstractions;

/// <summary>
/// Записва всички натрупани промени наведнъж, за да няма частично
/// записано заемане/връщане (NFR-02, NFR-03).
/// </summary>
public interface IUnitOfWork
{
    void SaveChanges();
}
