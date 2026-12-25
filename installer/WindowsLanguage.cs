using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;

// Shared by the two .NET Framework entry points, including pre-extraction errors.
internal static class WindowsLanguage
{
    internal static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "JellyfinVlcBridge", "ui-language.json");

    internal static string ReadPreference(string path = null)
    {
        path = path ?? FilePath;
        try
        {
            if (!File.Exists(path)) return "auto";
            var saved = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
            object value;
            if (saved != null && saved.TryGetValue("language", out value))
            {
                string choice = value as string;
                if (Supported(choice)) return choice;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (InvalidOperationException) { }
        catch (ArgumentException) { }
        return "auto";
    }

    private static bool Supported(string value)
    {
        return value == "en" || value == "fr" || value == "es";
    }

    internal static string Resolve(string preference)
    {
        if (Supported(preference)) return preference;
        string system = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Supported(system) ? system : "en";
    }
}
