using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using SchoolLibrary.Application.Abstractions;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>
/// Съхранява данните в JSON файл (FR-12).
/// <list type="bullet">
/// <item>Зарежда ги при стартиране и проверява целостта им.</item>
/// <item>Записва атомарно: първо във временен файл, после подменя основния.
/// Предишната версия остава като резервно копие (<c>.bak</c>) (NFR-02, NFR-03).</item>
/// <item>При повреден файл може да възстанови резервното копие, като запазва повредения файл за проверка.</item>
/// </list>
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

    /// <summary>Предишната успешно записана версия на файла.</summary>
    public string BackupFilePath => _filePath + ".bak";

    private string TempFilePath => _filePath + ".tmp";

    public bool HasBackup => File.Exists(BackupFilePath);

    /// <summary>Заредените в паметта данни, с които работят хранилищата.</summary>
    public LibraryData Data { get; private set; } = new();

    /// <summary>
    /// Зарежда данните от файла. Ако файлът още не съществува (първо стартиране),
    /// започва с празни данни.
    /// </summary>
    /// <exception cref="DataStoreException">Файлът е повреден, непълен или недостъпен.</exception>
    public void Load()
    {
        Data = File.Exists(_filePath) ? ReadFile(_filePath) : new LibraryData();
    }

    /// <exception cref="DataStoreException">Записът не е успял; файлът и данните в паметта остават непроменени.</exception>
    public void SaveChanges()
    {
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(_filePath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(TempFilePath, JsonSerializer.Serialize(Data, SerializerOptions));

            if (File.Exists(_filePath))
            {
                // Атомарна подмяна: старият файл става резервно копие.
                File.Replace(TempFilePath, _filePath, BackupFilePath, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(TempFilePath, _filePath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(TempFilePath);
            RestoreLastSavedState();
            throw new DataStoreException("Промените не можаха да бъдат записани на диска. Проверете дали има свободно място и опитайте отново.", ex);
        }
    }

    /// <summary>
    /// Възстановява данните от резервното копие. Повреденият файл не се изтрива,
    /// а се преименува, за да може да бъде проверен.
    /// </summary>
    /// <returns>Пътят, на който е запазен повреденият файл, или null, ако основен файл липсва.</returns>
    /// <exception cref="DataStoreException">Няма резервно копие или то също е повредено.</exception>
    public string? RestoreFromBackup()
    {
        if (!HasBackup)
        {
            throw new DataStoreException("Няма резервно копие на данните.", new FileNotFoundException(null, BackupFilePath));
        }

        // Първо проверяваме, че резервното копие е годно – иначе не пипаме нищо.
        var restored = ReadFile(BackupFilePath);

        string? damagedCopy = null;
        try
        {
            if (File.Exists(_filePath))
            {
                damagedCopy = $"{_filePath}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(_filePath, damagedCopy);
            }

            File.Copy(BackupFilePath, _filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DataStoreException("Резервното копие не можа да бъде възстановено.", ex);
        }

        Data = restored;
        return damagedCopy;
    }

    private static LibraryData ReadFile(string path)
    {
        LibraryData? data;
        try
        {
            var json = File.ReadAllText(path);
            data = JsonSerializer.Deserialize<LibraryData>(json, SerializerOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new DataStoreException(
                $"Файлът с данни „{path}“ е повреден или недостъпен и не може да бъде прочетен.",
                ex);
        }

        if (data is null)
        {
            throw new DataStoreException(
                $"Файлът с данни „{path}“ е празен или непълен.",
                new InvalidDataException("JSON null"));
        }

        LibraryDataValidator.FillMissingLists(data);
        var problems = LibraryDataValidator.FindProblems(data);
        if (problems.Count > 0)
        {
            var shown = string.Join(Environment.NewLine, problems.Take(5).Select(p => "• " + p));
            var more = problems.Count > 5 ? $"{Environment.NewLine}… и още {problems.Count - 5}." : string.Empty;
            throw new DataStoreException(
                $"Данните във файла „{path}“ не са цялостни:{Environment.NewLine}{shown}{more}",
                new InvalidDataException(string.Join("; ", problems)));
        }

        return data;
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

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Временният файл ще бъде презаписан при следващия запис.
        }
    }
}
