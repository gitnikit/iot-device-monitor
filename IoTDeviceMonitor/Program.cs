using IoTDeviceMonitor.Data;
using IoTDeviceMonitor.Reports;
using IoTDeviceMonitor.Services;
using IoTDeviceMonitor.UI;
using IoTDeviceMonitor.Utilities;

// Program.cs only creates the objects and connects them together.
string dataFolder = AppPaths.GetDataFolder();

var logger = new Logger(Path.Combine(dataFolder, "activity_log.txt"));
var repository = new FileManager(Path.Combine(dataFolder, "devices.json"));
var manager = new DeviceManager(repository, logger);
var reports = new ReportGenerator(Path.Combine(dataFolder, "reports"));

var menu = new ConsoleMenu(manager, reports, logger, dataFolder);
menu.Run();
