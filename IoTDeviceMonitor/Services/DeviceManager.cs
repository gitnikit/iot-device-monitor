using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Sorting;

namespace IoTDeviceMonitor.Services;

// The business rules of the application. It never reads from the console.
public class DeviceManager
{
    // List<T> keeps the records in order, grows automatically and can be sorted.
    private readonly List<Device> _devices = new();
    private readonly IDeviceRepository _repository;
    private readonly ILogger _logger;

    // The objects it needs are passed in, so tests can pass in fake ones.
    public DeviceManager(IDeviceRepository repository, ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }
    // Gives a read-only list of all devices.
    public IReadOnlyList<Device> GetAll() => _devices.AsReadOnly();

    // Returns a warning message, or null if loading went well.
    public string? Load()
    {
        LoadResult result = _repository.Load();
        _devices.Clear();
        _devices.AddRange(result.Devices);

        if (result.Warning != null)
        {
            _logger.LogError(result.Warning);
        }

        _logger.Log($"Data loaded: {_devices.Count} device(s).");
        return result.Warning;
    }

    // Returns false and an error message instead of crashing when saving fails.
    public bool Save(out string error)
    {
        try
        {
            _repository.Save(_devices);
            _logger.Log($"Data saved: {_devices.Count} device(s).");
            error = string.Empty;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Save failed: {ex.Message}");
            error = ex.Message;
            return false;
        }
    }
    // Adds a device only if its ID and IP address are not already used.
    public void AddDevice(Device device)
    {
        if (FindById(device.Id) != null)
        {
            Fail($"A device with ID {device.Id} already exists.");
        }

        if (FindByIp(device.IpAddress) != null)
        {
            Fail($"IP address {device.IpAddress} is already in use.");
        }

        _devices.Add(device);
        _logger.Log($"Device added: {device.Id} ({device.Name}, {device.IpAddress}).");
    }

    // Linear search by ID: check each record in turn. O(n).
    public Device? FindById(string id)
    {
        for (int i = 0; i < _devices.Count; i++)
        {
            if (string.Equals(_devices[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return _devices[i];
            }
        }

        return null;
    }

    // Linear search by IP address. O(n).
    public Device? FindByIp(string ipAddress)
    {
        foreach (Device device in _devices)
        {
            if (device.IpAddress == ipAddress)
            {
                return device;
            }
        }

        return null;
    }

    // Linear search by part of a name. Several devices can match. O(n * name length).
    public List<Device> FindByName(string text)
    {
        var matches = new List<Device>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return matches;
        }

        foreach (Device device in _devices)
        {
            if (device.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(device);
            }
        }

        return matches;
    }
    // Writes the search and the number of matches to the log.
    public void RecordSearch(string field, string value, int matches)
    {
        _logger.Log($"Search by {field} for '{value}': {matches} match(es).");
    }
    // Updates a device. Another device cannot already have the new IP address.
    public void UpdateDevice(string id, string name, string ipAddress, string detail)
    {
        Device device = GetExisting(id);
        Device? owner = FindByIp(ipAddress);

        if (owner != null && owner != device)
        {
            Fail($"IP address {ipAddress} is already in use.");
        }

        device.Update(name, ipAddress, detail);
        _logger.Log($"Device updated: {device.Id} ({device.Name}, {device.IpAddress}).");
    }
    // Changes the status and logs the old and new values.
    public void ChangeStatus(string id, DeviceStatus status)
    {
        Device device = GetExisting(id);
        DeviceStatus oldStatus = device.Status;

        device.ChangeStatus(status);
        _logger.Log($"Status changed: {device.Id} from {oldStatus} to {status}.");
    }
    // Removes the device with this ID and logs it.
    public void DeleteDevice(string id)
    {
        Device device = GetExisting(id);
        _devices.Remove(device);
        _logger.Log($"Device deleted: {device.Id} ({device.Name}).");
    }

    // Sorts a copy, so the saved order of the records does not change.
    public List<Device> GetSorted(ISortStrategy strategy, bool useBuiltIn)
    {
        var copy = new List<Device>(_devices);

        if (useBuiltIn)
        {
            DeviceSorter.BuiltInSort(copy, strategy);
        }
        else
        {
            DeviceSorter.InsertionSort(copy, strategy);
        }

        return copy;
    }
    // Removes the device with this ID and logs it.
    private Device GetExisting(string id)
    {
        Device? device = FindById(id);

        if (device == null)
        {
            Fail($"No device with ID {id} was found.");
        }

        return device!;
    }
    // Logs the error message, then stops the action with an exception.
    private void Fail(string message)
    {
        _logger.LogError(message);
        throw new InvalidOperationException(message);
    }
}
