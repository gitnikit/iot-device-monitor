using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

// Most urgent first: Offline, then Maintenance, then Online.
public class SortByStatus : ISortStrategy
{
    public string Description => "Status (most urgent first)";

    public int Compare(Device? x, Device? y)
    {
        int result = Rank(x).CompareTo(Rank(y));

        return result != 0 ? result : string.Compare(x?.Id, y?.Id, StringComparison.OrdinalIgnoreCase);
    }

    private static int Rank(Device? device)
    {
        return device?.Status switch
        {
            DeviceStatus.Offline => 0,
            DeviceStatus.Maintenance => 1,
            DeviceStatus.Online => 2,
            _ => 3
        };
    }
}
