using SchoolLibrary.Application.Abstractions;
using SchoolLibrary.Domain.Entities;
using SchoolLibrary.Infrastructure.Storage;

namespace SchoolLibrary.Infrastructure.Repositories;

/// <summary>
/// Обща реализация на <see cref="IRepository{T}"/> върху списък от <see cref="JsonDataStore"/>.
/// Връща и приема копия, така че промяна на обект в интерфейса не променя
/// данните, преди услугата да я е валидирала и записала.
/// </summary>
public abstract class JsonRepository<T> : IRepository<T> where T : class, IEntity
{
    protected JsonRepository(JsonDataStore store)
    {
        Store = store;
    }

    protected JsonDataStore Store { get; }

    /// <summary>Списъкът в <see cref="LibraryData"/>, с който работи хранилището.</summary>
    protected abstract List<T> Items { get; }

    protected abstract T Copy(T entity);

    public T? GetById(int id)
    {
        var item = Items.Find(x => x.Id == id);
        return item is null ? null : Copy(item);
    }

    public IReadOnlyList<T> GetAll() => Items.Select(Copy).ToList();

    public T Add(T entity)
    {
        var stored = Copy(entity);
        stored.Id = Items.Count == 0 ? 1 : Items.Max(x => x.Id) + 1;
        Items.Add(stored);
        entity.Id = stored.Id;
        return Copy(stored);
    }

    public void Update(T entity)
    {
        var index = Items.FindIndex(x => x.Id == entity.Id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"Запис с Id {entity.Id} не съществува.");
        }

        Items[index] = Copy(entity);
    }

    /// <summary>Филтриране без копиране на целия списък.</summary>
    protected IReadOnlyList<T> Where(Func<T, bool> predicate) => Items.Where(predicate).Select(Copy).ToList();

    protected T? FirstOrDefault(Func<T, bool> predicate)
    {
        var item = Items.FirstOrDefault(predicate);
        return item is null ? null : Copy(item);
    }

    protected static bool ContainsText(string? value, string text) =>
        value is not null && value.Contains(text, StringComparison.OrdinalIgnoreCase);
}
