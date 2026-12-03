using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using SchoolLibrary.Application.Abstractions;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>
/// Съхранява данните в JSON файл (FR-12). Зарежда ги при стартиране,
/// а <see cref="SaveChanges"/> ги записва атомарно: първо във временен
/// файл, после го подменя, за да не остане повреден файл (NFR-02, NFR-03).
/// </summary>
public class JsonDataStore : IUnitOfWork
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        // Кирилицата се записва четимо, а не като З...
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _filePath;

    public JsonDataStore(string filePath)
    {
        _filePath = filePath;
    }

    public string FilePath => _filePath;

    /// <summary>Заредените в паметта данни, с които работят хранилищата.</summary>
    public LibraryData Data { get; private set; } = new();

    /// <summary>
    /// Зарежда данните от файла. Ако файлът още не съществува (първо стартиране),
    /// започва с празни данни.
    /// </summary>
    /// <exception cref="DataStoreException">Файлът съществува, но не може да бъде прочетен.</exception>
    public void Load()
    {
        if (!File.Exists(_filePath))
        {
            Data = new LibraryData();
            return;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            Data = JsonSerializer.Deserialize<LibraryData>(json, SerializerOptions) ?? new LibraryData();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new DataStoreException(
                $"Файлът с данни „{_filePath}“ не може да бъде прочетен. Възстановете го от архив или се обърнете към администратора.",
                ex);
        }
    }

    /// <exception cref="DataStoreException">Записът не е успял; старият файл и данните в паметта остават непроменени.</exception>
    public void SaveChanges()
    {
        var tempPath = _filePath + ".tmp";
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(_filePath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(tempPath, JsonSerializer.Serialize(Data, SerializerOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RestoreLastSavedState();
            throw new DataStoreException("Промените не можаха да бъдат записани на диска. Опитайте отново.", ex);
        }
    }

    /// <summary>
    /// След неуспешен запис връща данните в паметта към последно записаното
    /// състояние, за да не се показват промени, които реално не са запазени.
    /// </summary>
    private void RestoreLastSavedState()
    {
        try
        {
            Load();
        }
        catch (DataStoreException)
        {
            // Файлът също не е достъпен – оставяме данните в паметта както са.
        }
    }
}
