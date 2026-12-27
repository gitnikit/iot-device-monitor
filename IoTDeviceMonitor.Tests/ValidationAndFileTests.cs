using IoTDeviceMonitor.Data;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Reports;
using IoTDeviceMonitor.Utilities;
using Xunit;

namespace IoTDeviceMonitor.Tests;

public class ValidationAndFileTests : IDisposable
{
    // Each test gets its own temporary folder, removed afterwards.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "iot-tests-" + Guid.NewGuid());

    private string DataFile => Path.Combine(_folder, "devices.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Theory]
    [InlineData("192.168.1.1", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("255.255.255.255", true)]
    [InlineData("256.1.1.1", false)]
    [InlineData("192.168.1", false)]
    [InlineData("192.168.01.1", false)]
    [InlineData("abc.def.ghi.jkl", false)]
    [InlineData("", false)]
    public void IsValidIpAddress_ReturnsExpectedResult(string ip, bool expected)
    {
        Assert.Equal(expected, InputValidator.IsValidIpAddress(ip));
    }

    [Fact]
    public void Load_MissingFile_CreatesEmptyFile()
    {
        LoadResult result = new FileManager(DataFile).Load();

        Assert.Empty(result.Devices);
        Assert.True(File.Exists(DataFile));
    }

    [Fact]
    public void SaveThenLoad_KeepsDeviceSubclassesAndValues()
    {
        var file = new FileManager(DataFile);
        file.Save(new Device[]
        {
            new SensorDevice("SEN-1", "Lab", "10.0.0.1", DeviceStatus.Online, "Motion"),
            new GatewayDevice("GTW-1", "Router", "10.0.0.2", DeviceStatus.Offline, 8)
        });

        List<Device> loaded = new FileManager(DataFile).Load().Devices;

        var sensor = Assert.IsType<SensorDevice>(loaded[0]);
        var gateway = Assert.IsType<GatewayDevice>(loaded[1]);
        Assert.Equal("Motion", sensor.Measurement);
        Assert.Equal(8, gateway.PortCount);
        Assert.Equal(DeviceStatus.Offline, gateway.Status);
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    [InlineData("[ { \"id\": \"A\" } ]")]
    public void Load_MalformedData_KeepsACopyAndWarns(string badJson)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataFile, badJson);

        LoadResult result = new FileManager(DataFile).Load();

        Assert.Empty(result.Devices);
        Assert.NotNull(result.Warning);
        string copy = Assert.Single(Directory.GetFiles(_folder, "*.corrupt-*"));
        Assert.Equal(badJson, File.ReadAllText(copy));
    }

    [Fact]
    public void Load_DamagedFileWithBackup_RestoresDevices()
    {
        var file = new FileManager(DataFile);
        var devices = new Device[] { new SensorDevice("SEN-1", "Lab", "10.0.0.1", DeviceStatus.Online, "Motion") };
        file.Save(devices);
        file.Save(devices); // The second save creates the .bak file.
        File.WriteAllText(DataFile, "damaged");

        LoadResult result = new FileManager(DataFile).Load();

        Assert.Single(result.Devices);
    }

    [Fact]
    public void HealthRating_OfflineGateway_IsCritical()
    {
        var devices = new List<Device>
        {
            new SensorDevice("S-1", "One", "10.0.0.1", DeviceStatus.Online, "Motion"),
            new SensorDevice("S-2", "Two", "10.0.0.2", DeviceStatus.Online, "Motion"),
            new GatewayDevice("G-1", "Router", "10.0.0.3", DeviceStatus.Offline, 8)
        };

        Assert.Equal("CRITICAL", ReportGenerator.GetHealthRating(devices));
    }
}
