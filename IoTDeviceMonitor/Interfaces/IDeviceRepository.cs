using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Interfaces;

// Repository pattern: DeviceManager only knows about this interface,
// not about files or JSON.
public interface IDeviceRepository
{
    LoadResult Load();
    void Save(IEnumerable<Device> devices);
}
