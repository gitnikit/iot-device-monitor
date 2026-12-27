using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Services;

// Factory pattern: the menu asks for a kind of device and does not need
// to know which class to construct.
public static class DeviceFactory
{
    // New devices start as Offline until the user confirms they are working.
    public static Device Create(DeviceKind kind, string id, string name, string ipAddress, string detail)
    {
        switch (kind)
        {
            case DeviceKind.Sensor:
                return new SensorDevice(id, name, ipAddress, DeviceStatus.Offline, detail);

            case DeviceKind.Gateway:
                if (!int.TryParse(detail, out int portCount))
                {
                    throw new ArgumentException("Port count must be a whole number from 1 to 128.");
                }

                return new GatewayDevice(id, name, ipAddress, DeviceStatus.Offline, portCount);

            default:
                throw new ArgumentException("Unknown device type.");
        }
    }
}
