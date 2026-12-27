using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Tests;

// Stand-ins for the file classes, so most tests never touch the disk.
public class FakeRepository : IDeviceRepository
{
    public LoadResult Load() => new LoadResult(new List<Device>());
    public void Save(IEnumerable<Device> devices) { }
}

public class FakeLogger : ILogger
{
    public List<string> Messages { get; } = new();

    public void Log(string message) => Messages.Add(message);
    public void LogError(string message) => Messages.Add(message);
    public List<string> ReadRecent(int count) => Messages.TakeLast(count).ToList();
}
