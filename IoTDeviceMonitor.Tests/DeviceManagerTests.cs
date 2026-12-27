using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;
using IoTDeviceMonitor.Sorting;
using Xunit;

namespace IoTDeviceMonitor.Tests;

public class DeviceManagerTests
{
    private static DeviceManager CreateManager() => new(new FakeRepository(), new FakeLogger());

    private static SensorDevice Sensor(string id, string name, string ip,
        DeviceStatus status = DeviceStatus.Online) => new(id, name, ip, status, "Temperature");

    // A new manager holding three devices in an unsorted order.
    private static DeviceManager CreateFilledManager()
    {
        DeviceManager manager = CreateManager();
        manager.AddDevice(Sensor("C-3", "Alpha", "10.0.0.3", DeviceStatus.Online));
        manager.AddDevice(Sensor("A-1", "Charlie", "10.0.0.1", DeviceStatus.Maintenance));
        manager.AddDevice(Sensor("B-2", "Bravo", "10.0.0.2", DeviceStatus.Offline));
        return manager;
    }

    [Fact]
    public void AddDevice_ValidDevice_IsStored()
    {
        DeviceManager manager = CreateManager();

        manager.AddDevice(Sensor("SEN-001", "Lab", "192.168.0.10"));

        Device stored = Assert.Single(manager.GetAll());
        Assert.Equal("SEN-001", stored.Id);
    }

    [Fact]
    public void AddDevice_DuplicateIdInDifferentCase_Throws()
    {
        DeviceManager manager = CreateManager();
        manager.AddDevice(Sensor("SEN-001", "Lab", "192.168.0.10"));

        Assert.Throws<InvalidOperationException>(
            () => manager.AddDevice(Sensor("sen-001", "Other", "192.168.0.11")));
        Assert.Single(manager.GetAll());
    }

    [Fact]
    public void AddDevice_DuplicateIpAddress_Throws()
    {
        DeviceManager manager = CreateManager();
        manager.AddDevice(Sensor("SEN-001", "Lab", "192.168.0.10"));

        Assert.Throws<InvalidOperationException>(
            () => manager.AddDevice(Sensor("SEN-002", "Other", "192.168.0.10")));
    }

    [Fact]
    public void FindById_ExistingDevice_ReturnsIt()
    {
        Device? found = CreateFilledManager().FindById("b-2");

        Assert.NotNull(found);
        Assert.Equal("Bravo", found.Name);
    }

    [Fact]
    public void FindById_MissingDevice_ReturnsNull()
    {
        Assert.Null(CreateFilledManager().FindById("Z-9"));
    }

    [Fact]
    public void FindByName_PartOfName_IgnoresCase()
    {
        List<Device> matches = CreateFilledManager().FindByName("RAV");

        Assert.Equal("B-2", Assert.Single(matches).Id);
    }

    [Fact]
    public void ChangeStatus_ExistingDevice_UpdatesStatus()
    {
        DeviceManager manager = CreateFilledManager();

        manager.ChangeStatus("B-2", DeviceStatus.Online);

        Assert.Equal(DeviceStatus.Online, manager.FindById("B-2")!.Status);
    }

    [Fact]
    public void UpdateDevice_InvalidIp_LeavesDeviceUnchanged()
    {
        DeviceManager manager = CreateFilledManager();

        Assert.Throws<ArgumentException>(
            () => manager.UpdateDevice("B-2", "New name", "999.1.1.1", "Motion"));

        Assert.Equal("Bravo", manager.FindById("B-2")!.Name);
    }

    [Fact]
    public void DeleteDevice_ExistingDevice_RemovesIt()
    {
        DeviceManager manager = CreateFilledManager();

        manager.DeleteDevice("A-1");

        Assert.Null(manager.FindById("A-1"));
        Assert.Equal(2, manager.GetAll().Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetSorted_ByName_ReturnsAlphabeticalOrder(bool useBuiltIn)
    {
        List<Device> sorted = CreateFilledManager().GetSorted(new SortByName(), useBuiltIn);

        Assert.Equal(new[] { "Alpha", "Bravo", "Charlie" }, sorted.Select(d => d.Name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetSorted_ById_ReturnsIdOrder(bool useBuiltIn)
    {
        List<Device> sorted = CreateFilledManager().GetSorted(new SortById(), useBuiltIn);

        Assert.Equal(new[] { "A-1", "B-2", "C-3" }, sorted.Select(d => d.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetSorted_ByStatus_PutsOfflineFirst(bool useBuiltIn)
    {
        List<Device> sorted = CreateFilledManager().GetSorted(new SortByStatus(), useBuiltIn);

        Assert.Equal(new[] { "B-2", "A-1", "C-3" }, sorted.Select(d => d.Id));
    }
}
