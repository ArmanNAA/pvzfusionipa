using System;

internal static class ModeItemFilter
{
    public static bool Matches(string query, params string[] values)
    {
        if (string.IsNullOrEmpty(query)) return true;
        foreach (string value in values)
            if (value != null && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        return false;
    }
}
