using System.Globalization;
using System.Text;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Reports;

// Builds the system health report and exports it as TXT and CSV files.
public class ReportGenerator
{
    private readonly string _folder;

    public ReportGenerator(string folder)
    {
        _folder = folder;
    }

    public static string GetHealthRating(IReadOnlyList<Device> devices)
    {
        if (devices.Count == 0)
        {
            return "NO DATA";
        }

        int online = devices.Count(d => d.Status == DeviceStatus.Online);

        // Critical: any gateway is offline, or fewer than half the devices are online.
        if (devices.Any(d => d.IsCritical()) || online * 2 < devices.Count)
        {
            return "CRITICAL";
        }

        return online == devices.Count ? "HEALTHY" : "WARNING";
    }

    public string BuildReport(IReadOnlyList<Device> devices)
    {
        // A Dictionary maps each status to its count.
        var counts = new Dictionary<DeviceStatus, int>();

        foreach (DeviceStatus status in Enum.GetValues<DeviceStatus>())
        {
            counts[status] = 0;
        }

        foreach (Device device in devices)
        {
            counts[device.Status]++;
        }

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var report = new StringBuilder();
        report.AppendLine("========== SYSTEM HEALTH REPORT ==========");
        report.AppendLine($"Generated      : {now}");
        report.AppendLine($"Total devices  : {devices.Count}");

        foreach (KeyValuePair<DeviceStatus, int> pair in counts)
        {
            report.AppendLine($"{pair.Key,-15}: {pair.Value}");
        }

        int percentOnline = devices.Count == 0 ? 0 : counts[DeviceStatus.Online] * 100 / devices.Count;
        report.AppendLine($"Percent Online : {percentOnline}% (rounded down)");
        report.AppendLine($"Sensors        : {devices.Count(d => d is SensorDevice)}");
        report.AppendLine($"Gateways       : {devices.Count(d => d is GatewayDevice)}");
        report.AppendLine($"Overall health : {GetHealthRating(devices)}");
        report.AppendLine();
        report.AppendLine("Alerts:");

        int alerts = 0;

        foreach (Device device in devices)
        {
            // Polymorphism: each subclass writes its own alert.
            string? alert = device.GetHealthAlert();

            if (alert != null)
            {
                report.AppendLine($" - {alert}");
                alerts++;
            }
        }

        if (alerts == 0)
        {
            report.AppendLine(" - None");
        }

        return report.ToString();
    }

    public static string BuildCsv(IReadOnlyList<Device> devices)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Id,Name,IpAddress,Status,Type,Detail,LastUpdated");

        foreach (Device d in devices)
        {
            string updated = d.LastUpdated.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            csv.AppendLine(string.Join(",", Escape(d.Id), Escape(d.Name), Escape(d.IpAddress),
                d.Status.ToString(), d.GetTypeName(), Escape(d.GetDetail()), updated));
        }

        return csv.ToString();
    }

    // Writes both files and returns their paths.
    public (string TextPath, string CsvPath) Export(IReadOnlyList<Device> devices)
    {
        Directory.CreateDirectory(_folder);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string textPath = Path.Combine(_folder, $"health-report-{stamp}.txt");
        string csvPath = Path.Combine(_folder, $"devices-{stamp}.csv");

        File.WriteAllText(textPath, BuildReport(devices));
        File.WriteAllText(csvPath, BuildCsv(devices));

        return (textPath, csvPath);
    }

    // Quotes values containing commas or quotes. A leading apostrophe stops
    // a spreadsheet from treating a value as a formula.
    private static string Escape(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0]))
        {
            value = "'" + value;
        }

        if (value.Contains(',') || value.Contains('"'))
        {
            value = "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }
}
