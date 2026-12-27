namespace IoTDeviceMonitor.Utilities;

// All validation rules are kept in one place so the menu and the models agree.
public static class InputValidator
{
    public const int MaxIdLength = 20;
    public const int MaxNameLength = 50;

    // An ID may contain letters, digits and hyphens, for example SEN-001.
    public static bool IsValidId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > MaxIdLength)
        {
            return false;
        }

        return id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
    }

    public static bool IsValidName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && name.Trim().Length <= MaxNameLength
            && !name.Any(char.IsControl);
    }

    // IPv4 only. IPAddress.TryParse is not used because it also accepts
    // short forms such as "1", which a user would not expect to be valid.
    public static bool IsValidIpAddress(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return false;
        }

        string[] parts = ipAddress.Split('.');

        if (parts.Length != 4)
        {
            return false;
        }

        foreach (string part in parts)
        {
            if (part.Length == 0 || part.Length > 3 || !part.All(char.IsAsciiDigit))
            {
                return false;
            }

            // Leading zeros (such as 010) are rejected because they are ambiguous.
            if (part.Length > 1 && part[0] == '0')
            {
                return false;
            }

            if (int.Parse(part) > 255)
            {
                return false;
            }
        }

        return true;
    }
}
