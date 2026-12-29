namespace IoTDeviceMonitor.Models;

// A device that measures something, such as temperature or motion.
public class SensorDevice : Device
{
    public string Measurement { get; private set; } = string.Empty;

    public SensorDevice(string id, string name, string ipAddress, DeviceStatus status, string measurement)
        : base(id, name, ipAddress, status)
    {
        SetDetail(measurement);
    }

    public override string GetTypeName() => "Sensor";

    public override string GetDetail() => Measurement;


    // Gives a warning if the sensor is offline, or a notice if it is under maintenance.
    public override string? GetHealthAlert()
    {
        return Status switch
        {
            DeviceStatus.Offline => $"WARNING: {Measurement} readings are missing from {Name} ({Id}).",
            DeviceStatus.Maintenance => $"NOTICE: sensor {Name} ({Id}) is under maintenance.",
            _ => null
        };
    }
    // The measurement cannot be empty or longer than 30 characters.
    protected override void SetDetail(string detail)
    {
        if (string.IsNullOrWhiteSpace(detail) || detail.Trim().Length > 30)
        {
            throw new ArgumentException("Measurement must be 1-30 characters, for example Temperature.");
        }

        Measurement = detail.Trim();
    }
}
