using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

public class SortByName : ISortStrategy
{
    public string Description => "Device name";

    public int Compare(Device? x, Device? y)
    {
        int result = string.Compare(x?.Name, y?.Name, StringComparison.OrdinalIgnoreCase);

        // Equal names are ordered by ID so the output is always the same.
        return result != 0 ? result : string.Compare(x?.Id, y?.Id, StringComparison.OrdinalIgnoreCase);
    }
}
