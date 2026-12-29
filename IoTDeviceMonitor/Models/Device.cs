using System.Text.Json.Serialization;
using IoTDeviceMonitor.Utilities;

namespace IoTDeviceMonitor.Models;

// Base class for every device. It is abstract because every real device is
// either a sensor or a gateway.
// The attributes below store a "type" value in the JSON file, so that each
// record is loaded back as the correct subclass.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SensorDevice), "sensor")]
[JsonDerivedType(typeof(GatewayDevice), "gateway")]
public abstract class Device
{
    // Private setters give encapsulation: other classes can read these values
    // but can only change them through the methods below, which validate them.
    public string Id { get; private set; }
    public string Name { get; private set; }
    public string IpAddress { get; private set; }
    public DeviceStatus Status { get; private set; }

    [JsonInclude]
    public DateTime LastUpdated { get; private set; }
    // Checks the values first, then creates the device and records the time.
    protected Device(string id, string name, string ipAddress, DeviceStatus status)
    {
        if (!InputValidator.IsValidId(id))
        {
            throw new ArgumentException("Device ID must be 1-20 letters, digits or hyphens.");
        }

        CheckNameAndIp(name, ipAddress);
        CheckStatus(status);

        Id = id;
        Name = name.Trim();
        IpAddress = ipAddress;
        Status = status;
        LastUpdated = DateTime.Now;
    }

    // Each subclass must answer these in its own way (polymorphism).
    public abstract string GetTypeName();
    public abstract string GetDetail();
    public abstract string? GetHealthAlert();

    // Checks and then stores the value that only this kind of device has.
    protected abstract void SetDetail(string detail);

    // A subclass can override this when losing it affects other devices.
    public virtual bool IsCritical()
    {
        return false;
    }
    // Changes the name, IP and detail, and records the time of the change.
    public void Update(string name, string ipAddress, string detail)
    {
        // Check everything first, so a bad value never leaves a half-updated device.
        CheckNameAndIp(name, ipAddress);
        SetDetail(detail);

        Name = name.Trim();
        IpAddress = ipAddress;
        LastUpdated = DateTime.Now;
    }
    // Checks that the new status is valid, saves it and records the time.
    public void ChangeStatus(DeviceStatus newStatus)
    {
        CheckStatus(newStatus);
        Status = newStatus;
        LastUpdated = DateTime.Now;
    }
    // Stops with an error if the name or IP address is not valid.
    private static void CheckNameAndIp(string name, string ipAddress)
    {
        if (!InputValidator.IsValidName(name))
        {
            throw new ArgumentException("Device name must be 1-50 characters and not blank.");
        }

        if (!InputValidator.IsValidIpAddress(ipAddress))
        {
            throw new ArgumentException("IP address must be IPv4, for example 192.168.1.10.");
        }
    }
    // Stops with an error if the status is not Online, Offline or Maintenance.
    private static void CheckStatus(DeviceStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("Unknown device status.");
        }
    }
}
