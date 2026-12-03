using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Application.Models;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Application.Services;

internal static class ServiceHelpers
{
    /// <summary>Записва промените; при проблем с диска връща разбираемо съобщение вместо изключение.</summary>
    public static OperationResult? TrySave(IUnitOfWork unitOfWork)
    {
        try
        {
            unitOfWork.SaveChanges();
            return null;
        }
        catch (DataStoreException ex)
        {
            return OperationResult.Fail(ex.Message);
        }
    }

    /// <summary>Наличност на екземпляр – изчислява се, а не се съхранява (FR-05, BR-03).</summary>
    public static CopyStatus GetStatus(BookCopy copy, ISet<int> copiesOnLoan)
    {
        if (copiesOnLoan.Contains(copy.Id))
        {
            return CopyStatus.OnLoan;
        }

        return copy.IsActive ? CopyStatus.Available : CopyStatus.Inactive;
    }

    public static string JoinErrors(IEnumerable<string> errors) => string.Join(Environment.NewLine, errors);
}
