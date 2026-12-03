using SchoolLibrary.Domain.Entities;
using Xunit;

namespace SchoolLibrary.Tests;

/// <summary>Първи тестове – проверяват правило BR-08 за просрочване.</summary>
[Trait(TestCategory.Name, TestCategory.Component)]
public class LoanTests
{
    private static Loan CreateLoan(DateOnly? returnDate = null) => new()
    {
        LoanDate = new DateOnly(2026, 12, 1),
        DueDate = new DateOnly(2026, 12, 15),
        ReturnDate = returnDate,
    };

    [Fact]
    public void ActiveLoan_OnDueDate_IsNotOverdue()
    {
        Assert.False(CreateLoan().IsOverdue(new DateOnly(2026, 12, 15)));
    }

    [Fact]
    public void ActiveLoan_AfterDueDate_IsOverdue()
    {
        Assert.True(CreateLoan().IsOverdue(new DateOnly(2026, 12, 16)));
    }

    [Fact]
    public void ReturnedLoan_IsNeverOverdue()
    {
        var loan = CreateLoan(returnDate: new DateOnly(2026, 12, 20));

        Assert.False(loan.IsActive);
        Assert.False(loan.IsOverdue(new DateOnly(2026, 12, 31)));
    }
}
