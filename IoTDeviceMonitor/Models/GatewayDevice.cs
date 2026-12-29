namespace IoTDeviceMonitor.Models;

// A router, switch or hub that other devices connect through.
public class GatewayDevice : Device
{
    public int PortCount { get; private set; }

    public GatewayDevice(string id, string name, string ipAddress, DeviceStatus status, int portCount)
        : base(id, name, ipAddress, status)
    {
        SetPortCount(portCount);
    }

    public override string GetTypeName() => "Gateway";

    public override string GetDetail() => PortCount.ToString();

    // An offline gateway cuts off other devices, so it is more serious than a sensor.
    public override bool IsCritical() => Status == DeviceStatus.Offline;
    // Gives a critical alert if the gateway is offline, or a notice if it is under maintenance.
    public override string? GetHealthAlert()
    {
        return Status switch
        {
            DeviceStatus.Offline => $"CRITICAL: gateway {Name} ({Id}) is offline; devices on its {PortCount} ports may be unreachable.",
            DeviceStatus.Maintenance => $"NOTICE: gateway {Name} ({Id}) is under maintenance.",
            _ => null
        };
    }

    protected override void SetDetail(string detail)
    {
        if (!int.TryParse(detail, out int portCount))
        {
            throw new ArgumentException("Port count must be a whole number from 1 to 128.");
        }

        SetPortCount(portCount);
    }
    // The port count must be between 1 and 128.
    private void SetPortCount(int portCount)
    {
        if (portCount < 1 || portCount > 128)
        {
            throw new ArgumentException("Port count must be a whole number from 1 to 128.");
        }

        PortCount = portCount;
    }
}
