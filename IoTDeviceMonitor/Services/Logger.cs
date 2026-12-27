using System.Globalization;
using IoTDeviceMonitor.Interfaces;

namespace IoTDeviceMonitor.Services;

// Writes timestamped lines to a TXT file.
public class Logger : ILogger
{
    private readonly string _path;

    public Logger(string path)
    {
        _path = path;
    }

    public void Log(string message) => Write("INFO", message);

    public void LogError(string message) => Write("ERROR", message);

    public List<string> ReadRecent(int count)
    {
        try
        {
            if (!File.Exists(_path))
            {
                return new List<string>();
            }

            return File.ReadLines(_path).TakeLast(count).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new List<string> { $"The log file could not be read: {ex.Message}" };
        }
    }

    private void Write(string level, string message)
    {
        string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.AppendAllText(_path, $"{time} [{level}] {message}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A logging problem must never stop the application.
            Console.WriteLine($"Warning: could not write to the log file ({ex.Message}).");
        }
    }
}
