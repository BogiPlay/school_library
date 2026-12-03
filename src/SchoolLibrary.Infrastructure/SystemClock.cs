using SchoolLibrary.Application.Abstractions;

namespace SchoolLibrary.Infrastructure;

/// <summary>Реалната системна дата.</summary>
public class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
