using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

public class SortById : ISortStrategy
{
    public string Description => "Device ID";

    public int Compare(Device? x, Device? y)
    {
        return string.Compare(x?.Id, y?.Id, StringComparison.OrdinalIgnoreCase);
    }
}
