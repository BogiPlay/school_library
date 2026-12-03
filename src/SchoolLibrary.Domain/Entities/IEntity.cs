namespace SchoolLibrary.Domain.Entities;

/// <summary>Общ договор за всички записи, които се пазят в хранилище.</summary>
public interface IEntity
{
    /// <summary>Вътрешен идентификатор; присвоява се от хранилището при добавяне.</summary>
    int Id { get; set; }
}
