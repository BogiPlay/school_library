using SchoolLibrary.Application.Abstractions;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>
/// Съхранява данните в JSON файл (FR-12). Зарежда ги при стартиране,
/// а <see cref="SaveChanges"/> ги записва атомарно: първо във временен
/// файл, после го подменя, за да не остане повреден файл (NFR-02, NFR-03).
/// </summary>
public class JsonDataStore : IUnitOfWork
{
    private readonly string _filePath;

    public JsonDataStore(string filePath)
    {
        _filePath = filePath;
    }

    /// <summary>Заредените в паметта данни, с които работят хранилищата.</summary>
    public LibraryData Data { get; private set; } = new();

    public void Load()
    {
        // TODO PB-02: ако файлът липсва – празни данни; иначе десериализация със System.Text.Json
        throw new NotImplementedException();
    }

    public void SaveChanges()
    {
        // TODO PB-02: сериализация във временен файл + File.Replace/File.Move
        throw new NotImplementedException();
    }
}
