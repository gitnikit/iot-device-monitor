using System.Text.Json;
using System.Text.Json.Serialization;
using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Data;

// The JSON implementation of the repository.
public class FileManager : IDeviceRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        AllowOutOfOrderMetadataProperties = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly string _path;

    // Set to false when the file could not be read, so it is never overwritten.
    private bool _canSave = true;

    public FileManager(string path)
    {
        _path = Path.GetFullPath(path);
    }

    private string BackupPath => _path + ".bak";

    public LoadResult Load()
    {
        _canSave = true;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

            // Missing file: create an empty one.
            if (!File.Exists(_path))
            {
                File.WriteAllText(_path, "[]");
                return new LoadResult(new List<Device>());
            }

            string json = File.ReadAllText(_path);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new LoadResult(new List<Device>(), "The data file was empty. Starting with no devices.");
            }

            try
            {
                return new LoadResult(Parse(json));
            }
            catch (Exception ex) when (IsBadData(ex))
            {
                return Recover(ex.Message);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _canSave = false;
            return new LoadResult(new List<Device>(),
                $"The data file could not be opened ({ex.Message}). Saving is disabled to protect it.");
        }
    }

    public void Save(IEnumerable<Device> devices)
    {
        if (!_canSave)
        {
            throw new IOException("Saving is disabled because the data file could not be loaded. Fix the file and restart.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        // Write a temporary file first. If anything fails, the old file is untouched.
        string tempPath = _path + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(devices.ToList(), Options));

        if (File.Exists(_path))
        {
            // Swaps in the new file and keeps the previous one as a .bak backup.
            File.Replace(tempPath, _path, BackupPath);
        }
        else
        {
            File.Move(tempPath, _path);
        }
    }

    // Keeps the damaged file under a new name, then tries the last good backup.
    private LoadResult Recover(string reason)
    {
        string damagedPath = $"{_path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
        File.Move(_path, damagedPath);

        string warning = $"The data file was damaged ({reason}). A copy was kept as {Path.GetFileName(damagedPath)}.";

        if (File.Exists(BackupPath))
        {
            try
            {
                string backupJson = File.ReadAllText(BackupPath);
                List<Device> devices = Parse(backupJson);
                File.WriteAllText(_path, backupJson);
                return new LoadResult(devices, warning + " Devices were restored from the backup.");
            }
            catch (Exception ex) when (IsBadData(ex))
            {
                warning += " The backup was also damaged.";
            }
        }

        return new LoadResult(new List<Device>(), warning + " Starting with no devices.");
    }

    private static List<Device> Parse(string json)
    {
        List<Device>? devices = JsonSerializer.Deserialize<List<Device>>(json, Options);

        if (devices == null || devices.Any(d => d == null))
        {
            throw new JsonException("The file does not contain a list of devices.");
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var addresses = new HashSet<string>();

        foreach (Device device in devices)
        {
            // HashSet.Add returns false when the value is already in the set.
            if (!ids.Add(device.Id) || !addresses.Add(device.IpAddress))
            {
                throw new JsonException($"Duplicate ID or IP address found at device {device.Id}.");
            }
        }

        return devices;
    }

    private static bool IsBadData(Exception ex)
    {
        // JsonException: broken syntax. NotSupportedException: missing "type".
        // ArgumentException: a value failed validation in a constructor.
        return ex is JsonException or NotSupportedException or ArgumentException;
    }
}
