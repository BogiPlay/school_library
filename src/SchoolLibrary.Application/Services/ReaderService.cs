using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Application.Validation;
using SchoolLibrary.Domain.Entities;

namespace SchoolLibrary.Application.Services;

/// <summary>Модул „Читатели“: регистър на учениците и учителите (FR-03, FR-11, BR-10).</summary>
public class ReaderService
{
    private readonly IReaderRepository _readers;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;

    public ReaderService(IReaderRepository readers, ILoanRepository loans, IUnitOfWork unitOfWork)
    {
        _readers = readers;
        _loans = loans;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Брой книги, които читателят още не е върнал.</summary>
    public int CountActiveLoans(int readerId) => _loans.GetByReaderId(readerId).Count(l => l.IsActive);

    public Reader? GetById(int readerId) => _readers.GetById(readerId);

    /// <summary>
    /// Добавя читател. Ако номерът на читателската карта е празен, системата генерира
    /// следващия свободен (R-0001, R-0002…). Въведен ръчно номер трябва да е уникален.
    /// </summary>
    public OperationResult<Reader> AddReader(Reader reader)
    {
        var normalized = ReaderValidator.Normalize(reader);
        var errors = ReaderValidator.Validate(normalized);

        if (errors.Count == 0 && normalized.CardNumber.Length > 0 && IsCardNumberTaken(normalized.CardNumber, exceptReaderId: null))
        {
            errors.Add($"Читателска карта {normalized.CardNumber} вече е дадена на друг читател.");
        }

        if (errors.Count > 0)
        {
            return OperationResult<Reader>.Fail(ServiceHelpers.JoinErrors(errors));
        }

        if (normalized.CardNumber.Length == 0)
        {
            normalized.CardNumber = ReaderValidator.NextCardNumber(_readers.GetAll().Select(r => r.CardNumber));
        }

        normalized.Id = 0;
        normalized.IsActive = true;
        var saved = _readers.Add(normalized);

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return OperationResult<Reader>.Fail(saveError.Message);
        }

        return OperationResult<Reader>.Ok(saved, $"Читателят {saved.FullName} е добавен с карта {saved.CardNumber}.");
    }

    /// <summary>Редактира читател. Номерът на картата не може да остане празен и трябва да е уникален.</summary>
    public OperationResult UpdateReader(Reader reader)
    {
        var existing = _readers.GetById(reader.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Читателят не е намерен. Обновете списъка и опитайте отново.");
        }

        var normalized = ReaderValidator.Normalize(reader);
        var errors = ReaderValidator.Validate(normalized);

        if (normalized.CardNumber.Length == 0)
        {
            errors.Add("Номерът на читателската карта е задължителен.");
        }
        else if (errors.Count == 0 && IsCardNumberTaken(normalized.CardNumber, exceptReaderId: reader.Id))
        {
            errors.Add($"Читателска карта {normalized.CardNumber} вече е дадена на друг читател.");
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(ServiceHelpers.JoinErrors(errors));
        }

        // Активността се сменя само чрез SetReaderActive.
        normalized.IsActive = existing.IsActive;
        _readers.Update(normalized);

        return ServiceHelpers.TrySave(_unitOfWork) ?? OperationResult.Ok("Промените по читателя са записани.");
    }

    /// <summary>
    /// Активира или деактивира читател. Читатели не се изтриват, за да се пази историята;
    /// неактивен читател не може да получава нови книги (BR-10).
    /// </summary>
    public OperationResult SetReaderActive(int readerId, bool isActive)
    {
        var reader = _readers.GetById(readerId);
        if (reader is null)
        {
            return OperationResult.Fail("Читателят не е намерен. Обновете списъка и опитайте отново.");
        }

        if (reader.IsActive == isActive)
        {
            return OperationResult.Ok();
        }

        reader.IsActive = isActive;
        _readers.Update(reader);

        if (ServiceHelpers.TrySave(_unitOfWork) is { } saveError)
        {
            return saveError;
        }

        if (isActive)
        {
            return OperationResult.Ok($"Читателят {reader.FullName} е активиран.");
        }

        // DEF-04: библиотекарят трябва да знае, че има книги за прибиране.
        var booksToReturn = CountActiveLoans(readerId);
        var warning = booksToReturn == 0
            ? string.Empty
            : $" Внимание: има {booksToReturn} {(booksToReturn == 1 ? "книга" : "книги")} за връщане – заеманията остават активни, докато не бъдат върнати.";
        return OperationResult.Ok($"Читателят {reader.FullName} е деактивиран и не може да получава нови книги.{warning}");
    }

    /// <summary>Търсене по име, фамилия, номер на карта или клас. Празен текст връща всички.</summary>
    public IReadOnlyList<Reader> Search(string? text)
    {
        var query = (text ?? string.Empty).Trim();
        var result = query.Length == 0 ? _readers.GetAll() : _readers.Search(query);

        return result
            .OrderBy(r => r.LastName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.FirstName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private bool IsCardNumberTaken(string cardNumber, int? exceptReaderId)
    {
        var existing = _readers.GetByCardNumber(cardNumber);
        return existing is not null && existing.Id != exceptReaderId;
    }
}
