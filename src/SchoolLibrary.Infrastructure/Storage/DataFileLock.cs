using SchoolLibrary.Application.Abstractions;

namespace SchoolLibrary.Infrastructure.Storage;

/// <summary>
/// Позволява само един отворен прозорец на програмата върху един файл с данни (DEF-01).
/// Създава файл „library.json.lock“, отворен изключително, докато програмата работи.
/// Операционната система освобождава заключването и при срив на програмата.
/// </summary>
public sealed class DataFileLock : IDisposable
{
    private readonly FileStream _stream;

    private DataFileLock(FileStream stream)
    {
        _stream = stream;
    }

    /// <exception cref="DataStoreException">Файлът с данни вече се използва от друг прозорец на програмата.</exception>
    public static DataFileLock Acquire(string dataFilePath)
    {
        var lockPath = dataFilePath + ".lock";
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(lockPath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var stream = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
            return new DataFileLock(stream);
        }
        catch (IOException ex)
        {
            throw new DataStoreException(
                "Програмата вече е отворена в друг прозорец. Използвайте вече отворения прозорец – " +
                "два прозореца върху едни и същи данни биха изтрили промените си един на друг.",
                ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new DataStoreException($"Няма права за достъп до папката с данни „{Path.GetDirectoryName(lockPath)}“.", ex);
        }
    }

    public void Dispose() => _stream.Dispose();
}
