namespace SchoolLibrary.Application.Abstractions;

/// <summary>
/// Общ договор за хранилище. Бизнес логиката зависи само от интерфейса,
/// а конкретното съхранение (JSON файл, SQLite…) е в слоя Infrastructure.
/// </summary>
public interface IRepository<T> where T : class
{
    T? GetById(int id);

    IReadOnlyList<T> GetAll();

    /// <summary>Добавя запис и му присвоява нов Id.</summary>
    T Add(T entity);

    void Update(T entity);
}
