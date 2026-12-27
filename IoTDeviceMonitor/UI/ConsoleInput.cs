namespace IoTDeviceMonitor.UI;

// Small helper methods for reading from the keyboard.
public static class ConsoleInput
{
    public static string Read(string prompt)
    {
        Console.Write(prompt);
        string? line = Console.ReadLine();

        // ReadLine returns null if the input stream is closed (Ctrl+Z).
        if (line == null)
        {
            throw new EndOfStreamException();
        }

        return line.Trim();
    }

    // Repeats the question until the answer is valid.
    // Returns null if the user types "cancel".
    public static string? ReadValid(string prompt, Func<string, bool> isValid, string error)
    {
        while (true)
        {
            string value = Read(prompt);

            if (value.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Operation cancelled.");
                return null;
            }

            if (isValid(value))
            {
                return value;
            }

            Console.WriteLine($"Error: {error}");
        }
    }

    // Returns the chosen number, or null if the user types "cancel".
    public static int? ReadChoice(string prompt, int min, int max)
    {
        string? text = ReadValid(prompt,
            value => int.TryParse(value, out int number) && number >= min && number <= max,
            $"Enter a number from {min} to {max}.");

        return text == null ? null : int.Parse(text);
    }

    public static bool Confirm(string question)
    {
        return Read($"{question} (y/n): ").Equals("y", StringComparison.OrdinalIgnoreCase);
    }
}
