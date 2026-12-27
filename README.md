# IoT Device Monitoring System

A C# console application that manages the IoT devices on a network: add, update, search, sort and delete them, track their status, and report on system health. Built for the CET2007 Software Development assignment (Scenario 2).

## Main features
- Add sensors and gateways with a unique ID, name and IPv4 address
- Reject duplicate IDs, duplicate IP addresses and invalid input
- Update device details, change status (Online, Offline, Maintenance), delete with confirmation
- Linear search by ID, name or IP address
- Sort by name, ID or status, using a manual insertion sort or the built-in sort
- System health report, exported to TXT and CSV
- JSON persistence with backup and damaged-file recovery
- Timestamped activity log

## Technologies
C#, .NET 10, System.Text.Json, xUnit.

## Requirements
- Windows with Visual Studio 2026 and the **.NET desktop development** workload
- .NET 10 SDK
- Internet access for the first build (NuGet restores the test packages)

## How to run
1. Open `IoTDeviceMonitor.sln` in Visual Studio 2026.
2. In Solution Explorer, right-click **IoTDeviceMonitor** and choose **Set as Startup Project**.
3. Choose **Build > Build Solution** (Ctrl+Shift+B).
4. Press **Ctrl+F5** to run.

## Project structure
```
IoTDeviceMonitor.sln
IoTDeviceMonitor/
  Program.cs      creates the objects and starts the menu
  Models/         Device, SensorDevice, GatewayDevice, enums, LoadResult
  Interfaces/     IDeviceRepository, ILogger, ISortStrategy
  Services/       DeviceManager, DeviceFactory, Logger
  Data/           FileManager (JSON repository)
  Sorting/        DeviceSorter and the three sort strategies
  Reports/        ReportGenerator
  UI/             ConsoleMenu, ConsoleInput
  Utilities/      InputValidator, AppPaths
IoTDeviceMonitor.Tests/   xUnit tests
data/             devices.json, activity_log.txt, reports/
Documentation/    UML diagrams and screenshots
```

## Design

### OOP principles
- **Encapsulation:** device properties have private setters and change only through validating methods.
- **Inheritance:** `SensorDevice` and `GatewayDevice` derive from the abstract `Device`.
- **Polymorphism:** `GetHealthAlert()`, `GetDetail()` and `IsCritical()` behave differently for each device type.
- **Interfaces:** storage, logging and sort order can each be swapped without changing `DeviceManager`.

![Class diagram](Documentation/UML/class-diagram.png)

![Sequence diagram: add a device](Documentation/UML/sequence-add-device.png)

### Data structures
- `List<Device>` stores the records: ordered, resizable and sortable.
- `HashSet<string>` finds duplicate IDs and IP addresses when a file is loaded.
- `Dictionary<DeviceStatus, int>` counts devices by status for the report.

### Algorithms
| Algorithm | Where | Time |
| --- | --- | --- |
| Linear search by ID, IP or name | `DeviceManager` | O(n) comparisons |
| Insertion sort | `DeviceSorter.InsertionSort` | O(n) best, O(n²) average and worst |
| Built-in `List.Sort` (introsort) | `DeviceSorter.BuiltInSort` | O(n log n) |

### Design patterns
- **Repository:** `IDeviceRepository` / `FileManager` hide how data is stored.
- **Factory:** `DeviceFactory` chooses which device class to create.
- **Strategy:** each `ISortStrategy` class is one way of ordering devices.

### Design decisions
- IP addresses must be unique, because two devices on one network cannot share an address.
- New devices start as Offline until confirmed.
- Data is saved after every change as well as from the menu and on exit.

## JSON and logging
Files live in the `data` folder beside the solution. Each JSON record has a `type` field so it loads as the correct class. Saving writes a temporary file first and keeps the previous version as `devices.json.bak`. A damaged file is renamed rather than overwritten, and the backup is restored if it is valid. `activity_log.txt` records timestamped actions and errors.

## Running the tests
Open **Test > Test Explorer**, then click **Run All Tests**.
