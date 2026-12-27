namespace IoTDeviceMonitor.Interfaces;

// An interface lets the unit tests use a fake logger instead of a real file.
public interface ILogger
{
    void Log(string message);
    void LogError(string message);
    List<string> ReadRecent(int count);
}
