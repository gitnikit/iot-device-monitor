namespace IoTDeviceMonitor.Models;

// What came back from loading: the devices, plus a warning if something was wrong.
public class LoadResult
{
    public List<Device> Devices { get; }
    public string? Warning { get; }

    public LoadResult(List<Device> devices, string? warning = null)
    {
        Devices = devices;
        Warning = warning;
    }
}
