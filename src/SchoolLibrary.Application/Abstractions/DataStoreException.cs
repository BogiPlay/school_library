namespace SchoolLibrary.Application.Abstractions;

/// <summary>
/// Грешка при четене или запис на данните. Съобщението е предназначено
/// за потребителя; техническата причина е в <see cref="Exception.InnerException"/>.
/// </summary>
public class DataStoreException : Exception
{
    public DataStoreException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
