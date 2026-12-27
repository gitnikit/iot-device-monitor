using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

public static class DeviceSorter
{
    // Manual insertion sort. Time: O(n^2) worst and average, O(n) if already sorted.
    // Extra memory: O(1).
    public static void InsertionSort(List<Device> devices, ISortStrategy strategy)
    {
        for (int i = 1; i < devices.Count; i++)
        {
            Device current = devices[i];
            int j = i - 1;

            // Shift larger items one place right to make room for "current".
            while (j >= 0 && strategy.Compare(devices[j], current) > 0)
            {
                devices[j + 1] = devices[j];
                j--;
            }

            devices[j + 1] = current;
        }
    }

    // Built-in sort, for comparison. .NET uses introsort: O(n log n).
    public static void BuiltInSort(List<Device> devices, ISortStrategy strategy)
    {
        devices.Sort(strategy);
    }
}
