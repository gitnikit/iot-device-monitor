using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Interfaces;

// Strategy pattern: each class that implements this is one way of ordering devices.
// It extends IComparer<Device> so the same object also works with List.Sort.
public interface ISortStrategy : IComparer<Device>
{
    string Description { get; }
}
