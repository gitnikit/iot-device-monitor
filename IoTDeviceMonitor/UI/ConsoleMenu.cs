using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Reports;
using IoTDeviceMonitor.Services;
using IoTDeviceMonitor.Sorting;
using IoTDeviceMonitor.Utilities;

namespace IoTDeviceMonitor.UI;

// Everything the user sees. The rules themselves are in DeviceManager.
public class ConsoleMenu
{
    private readonly DeviceManager _manager;
    private readonly ReportGenerator _reports;
    private readonly ILogger _logger;
    private readonly string _dataFolder;

    public ConsoleMenu(DeviceManager manager, ReportGenerator reports, ILogger logger, string dataFolder)
    {
        _manager = manager;
        _reports = reports;
        _logger = logger;
        _dataFolder = dataFolder;
    }

    public void Run()
    {
        _logger.Log("Application started.");
        string? warning = _manager.Load();

        Console.WriteLine($"Data folder: {_dataFolder}");
        Console.WriteLine($"Loaded {_manager.GetAll().Count} device(s).");

        if (warning != null)
        {
            Console.WriteLine($"Warning: {warning}");
        }

        try
        {
            bool running = true;

            while (running)
            {
                ShowMenu();
                string choice = ConsoleInput.Read("Choose an option: ");
                running = Handle(choice);
            }
        }
        catch (EndOfStreamException)
        {
            SaveAndReport();
        }

        _logger.Log("Application closed.");
    }

    private static void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine("       IoT DEVICE MONITORING SYSTEM");
        Console.WriteLine("========================================");
        Console.WriteLine(" 1. Add New Device");
        Console.WriteLine(" 2. View All Devices");
        Console.WriteLine(" 3. Search Device");
        Console.WriteLine(" 4. Update Device Information");
        Console.WriteLine(" 5. Change Device Status");
        Console.WriteLine(" 6. Sort Devices");
        Console.WriteLine(" 7. Generate System Health Report");
        Console.WriteLine(" 8. Save Data");
        Console.WriteLine(" 9. View Activity Logs");
        Console.WriteLine("10. Delete Device");
        Console.WriteLine("11. Exit");
        Console.WriteLine("========================================");
        Console.WriteLine("Type 'cancel' at a prompt to return here.");
    }

    // Returns false when the program should close.
    private bool Handle(string choice)
    {
        try
        {
            switch (choice)
            {
                case "1": AddDevice(); break;
                case "2": PrintTable(_manager.GetAll()); break;
                case "3": SearchDevice(); break;
                case "4": UpdateDevice(); break;
                case "5": ChangeStatus(); break;
                case "6": SortDevices(); break;
                case "7": GenerateReport(); break;
                case "8": SaveAndReport(); break;
                case "9": ViewLogs(); break;
                case "10": DeleteDevice(); break;
                case "11": return !ConfirmExit();
                default:
                    Console.WriteLine("Error: invalid selection. Enter a number from 1 to 11.");
                    break;
            }
        }
        // Only expected problems are caught: bad values and broken business rules.
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }

        return true;
    }

    private void AddDevice()
    {
        int? kindNumber = ConsoleInput.ReadChoice("Type (1 = Sensor, 2 = Gateway): ", 1, 2);
        if (kindNumber == null) return;
        var kind = (DeviceKind)kindNumber.Value;

        string? id = ConsoleInput.ReadValid("Unique ID (e.g. SEN-004): ",
            value => InputValidator.IsValidId(value) && _manager.FindById(value) == null,
            "ID must be 1-20 letters, digits or hyphens and not already used.");
        if (id == null) return;

        string? name = ConsoleInput.ReadValid("Device name: ",
            InputValidator.IsValidName, "Name must be 1-50 characters and not blank.");
        if (name == null) return;

        string? ip = ConsoleInput.ReadValid("IP address (e.g. 192.168.1.50): ",
            value => InputValidator.IsValidIpAddress(value) && _manager.FindByIp(value) == null,
            "Enter a valid IPv4 address that is not already used.");
        if (ip == null) return;

        string? detail = kind == DeviceKind.Sensor
            ? ConsoleInput.ReadValid("Measurement (e.g. Temperature): ",
                value => value.Length >= 1 && value.Length <= 30,
                "Measurement must be 1-30 characters.")
            : ConsoleInput.ReadValid("Number of ports (1-128): ",
                value => int.TryParse(value, out int ports) && ports >= 1 && ports <= 128,
                "Enter a whole number from 1 to 128.");
        if (detail == null) return;

        Device device = DeviceFactory.Create(kind, id.ToUpperInvariant(), name, ip, detail);
        _manager.AddDevice(device);

        Console.WriteLine($"Success: {device.Id} added with status {device.Status}.");
        SaveAndReport();
    }

    private void SearchDevice()
    {
        int? field = ConsoleInput.ReadChoice("Search by 1 = ID, 2 = Name, 3 = IP address: ", 1, 3);
        if (field == null) return;

        string value = ConsoleInput.Read("Search for: ");
        var matches = new List<Device>();
        string fieldName;

        if (field == 2)
        {
            fieldName = "name";
            matches = _manager.FindByName(value);
        }
        else
        {
            fieldName = field == 1 ? "ID" : "IP address";
            Device? found = field == 1 ? _manager.FindById(value) : _manager.FindByIp(value);

            if (found != null)
            {
                matches.Add(found);
            }
        }

        _manager.RecordSearch(fieldName, value, matches.Count);
        PrintTable(matches);
    }

    private void UpdateDevice()
    {
        Device? device = AskForDevice();
        if (device == null) return;

        PrintTable(new List<Device> { device });
        Console.WriteLine("Press Enter to keep the current value.");

        string name = ReadOrKeep("New name", device.Name);
        string ip = ReadOrKeep("New IP address", device.IpAddress);
        string detail = ReadOrKeep(device is SensorDevice ? "New measurement" : "New port count", device.GetDetail());

        if (!ConsoleInput.Confirm("Save these changes?"))
        {
            Console.WriteLine("No changes made.");
            return;
        }

        _manager.UpdateDevice(device.Id, name, ip, detail);
        Console.WriteLine("Success: device updated.");
        SaveAndReport();
    }

    private void ChangeStatus()
    {
        Device? device = AskForDevice();
        if (device == null) return;

        Console.WriteLine($"Current status: {device.Status}");
        int? choice = ConsoleInput.ReadChoice("New status (1 = Online, 2 = Offline, 3 = Maintenance): ", 1, 3);
        if (choice == null) return;

        // The enum values are 0, 1 and 2.
        _manager.ChangeStatus(device.Id, (DeviceStatus)(choice.Value - 1));
        Console.WriteLine($"Success: {device.Id} is now {device.Status}.");
        SaveAndReport();
    }

    private void SortDevices()
    {
        int? field = ConsoleInput.ReadChoice("Sort by 1 = Name, 2 = ID, 3 = Status: ", 1, 3);
        if (field == null) return;

        int? method = ConsoleInput.ReadChoice("Method 1 = Manual insertion sort, 2 = Built-in List.Sort: ", 1, 2);
        if (method == null) return;

        ISortStrategy strategy = field switch
        {
            1 => new SortByName(),
            2 => new SortById(),
            _ => new SortByStatus()
        };

        string methodName = method == 1 ? "insertion sort, O(n^2)" : "built-in sort, O(n log n)";
        Console.WriteLine($"\nSorted by {strategy.Description} using {methodName}:");
        PrintTable(_manager.GetSorted(strategy, method == 2));
    }

    private void GenerateReport()
    {
        IReadOnlyList<Device> devices = _manager.GetAll();
        Console.WriteLine();
        Console.WriteLine(_reports.BuildReport(devices));

        if (!ConsoleInput.Confirm("Export to TXT and CSV files?")) return;

        try
        {
            var (textPath, csvPath) = _reports.Export(devices);
            _logger.Log($"Report exported: {Path.GetFileName(textPath)} and {Path.GetFileName(csvPath)}.");
            Console.WriteLine($"Success: saved\n {textPath}\n {csvPath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Report export failed: {ex.Message}");
            Console.WriteLine($"Error: could not export the report. {ex.Message}");
        }
    }

    private void ViewLogs()
    {
        List<string> lines = _logger.ReadRecent(20);
        Console.WriteLine("\n--- Last 20 log entries ---");

        if (lines.Count == 0)
        {
            Console.WriteLine("The log is empty.");
        }

        foreach (string line in lines)
        {
            Console.WriteLine(line);
        }
    }

    private void DeleteDevice()
    {
        Device? device = AskForDevice();
        if (device == null) return;

        if (!ConsoleInput.Confirm($"Permanently delete {device.Id} ({device.Name})?"))
        {
            Console.WriteLine("Nothing was deleted.");
            return;
        }

        _manager.DeleteDevice(device.Id);
        Console.WriteLine("Success: device deleted.");
        SaveAndReport();
    }

    // Saves, then returns true if it is all right to close.
    private bool ConfirmExit()
    {
        if (SaveAndReport())
        {
            Console.WriteLine("Goodbye.");
            return true;
        }

        return ConsoleInput.Confirm("Data was NOT saved. Exit anyway and lose changes?");
    }

    private bool SaveAndReport()
    {
        if (_manager.Save(out string error))
        {
            Console.WriteLine("Data saved.");
            return true;
        }

        Console.WriteLine($"Error: data could not be saved. {error}");
        return false;
    }

    private Device? AskForDevice()
    {
        string? id = ConsoleInput.ReadValid("Device ID: ",
            value => _manager.FindById(value) != null,
            "No device has that ID. Try again or type 'cancel'.");

        return id == null ? null : _manager.FindById(id);
    }

    private static string ReadOrKeep(string label, string current)
    {
        string value = ConsoleInput.Read($"{label} [{current}]: ");
        return value.Length == 0 ? current : value;
    }

    private static void PrintTable(IReadOnlyList<Device> devices)
    {
        if (devices.Count == 0)
        {
            Console.WriteLine("No devices found.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"{"ID",-21}{"Name",-24}{"IP Address",-17}{"Status",-13}{"Type",-9}Detail");
        Console.WriteLine(new string('-', 96));

        foreach (Device d in devices)
        {
            string name = d.Name.Length > 22 ? d.Name[..20] + ".." : d.Name;
            Console.WriteLine($"{d.Id,-21}{name,-24}{d.IpAddress,-17}{d.Status,-13}{d.GetTypeName(),-9}{d.GetDetail()}");
        }

        Console.WriteLine($"{devices.Count} device(s).");
    }
}
