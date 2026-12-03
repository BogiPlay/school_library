using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Services;

/// <summary>Регистър на читателите (FR-03).</summary>
public class ReaderService
{
    private readonly IReaderRepository _readers;
    private readonly IUnitOfWork _unitOfWork;

    public ReaderService(IReaderRepository readers, IUnitOfWork unitOfWork)
    {
        _readers = readers;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Добавя читател. Име, фамилия и тип са задължителни; за ученик – и клас.</summary>
    public OperationResult<Reader> AddReader(Reader reader)
    {
        // TODO PB-04
        throw new NotImplementedException();
    }

    public OperationResult UpdateReader(Reader reader)
    {
        // TODO PB-04
        throw new NotImplementedException();
    }

    /// <summary>Неактивният читател остава в системата заради историята (BR-10).</summary>
    public OperationResult DeactivateReader(int readerId)
    {
        // TODO PB-04
        throw new NotImplementedException();
    }

    public IReadOnlyList<Reader> Search(string text)
    {
        // TODO PB-04
        throw new NotImplementedException();
    }
}
