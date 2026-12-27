namespace IoTDeviceMonitor.Utilities;

// Finds the "data" folder next to the .sln file, so the JSON, log and report
// files are included when the solution folder is zipped for submission.
public static class AppPaths
{
    public static string GetDataFolder()
    {
        // The program runs from bin\Debug\net10.0, so walk upwards to find the solution.
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (folder != null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "IoTDeviceMonitor.sln")))
            {
                return Path.Combine(folder.FullName, "data");
            }

            folder = folder.Parent;
        }

        // Running without the source code: keep the data beside the program.
        return Path.Combine(AppContext.BaseDirectory, "data");
    }
}
