using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CmlLib.Core.Utils;

public class GameOptionsFile
{
    public const int MaxOptionFileLength = 1024 * 1024;

    public static GameOptionsFile ReadFrom(
        string filepath,
        long maxOptionFileLength = MaxOptionFileLength)
    {
        return ReadFrom(filepath, Encoding.UTF8, maxOptionFileLength);
    }

    public static GameOptionsFile ReadFrom(
        string filepath,
        Encoding encoding,
        long maxOptionFileLength = MaxOptionFileLength)
    {
        if (maxOptionFileLength < 0)
            throw new ArgumentOutOfRangeException(nameof(maxOptionFileLength));

        var fileinfo = new FileInfo(filepath);
        if (fileinfo.Length > maxOptionFileLength)
            throw new IOException("File is too big");

        var optionFile = new GameOptionsFile();

        using (var fs = fileinfo.OpenRead())
        using (var reader = new StreamReader(fs, encoding))
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                optionFile.options.Add(ParseLine(line));
            }
        }

        return optionFile;
    }

    private static KeyValuePair<string, string?> ParseLine(string line)
    {
        var separatorIndex = line.IndexOf(':');
        if (separatorIndex < 0)
            return new(line, null);

        var key = line.Substring(0, separatorIndex);
        var value = line.Substring(separatorIndex + 1);

        return new(key, value);
    }

    public string? this[string key] => GetRawString(key);
    public IReadOnlyList<KeyValuePair<string, string?>> Entries => options.AsReadOnly();

    private readonly List<KeyValuePair<string, string?>> options = new();

    private int FindOptionIndex(string key)
    {
        if (key == null)
            throw new ArgumentNullException(nameof(key));

        // Preserve duplicate lines, but use the last occurrence for lookups and edits.
        return options.FindLastIndex(entry => entry.Key == key);
    }

    public bool ContainsKey(string key)
    {
        return FindOptionIndex(key) >= 0;
    }

    public string? GetRawString(string key)
    {
        var index = FindOptionIndex(key);
        if (index < 0)
            throw new KeyNotFoundException($"The given key '{key}' was not present in the collection.");

        return options[index].Value;
    }

    public string? GetStringAsJsonString(string key)
    {
        string? value = GetRawString(key);
        if (value == null)
            return null;

        using var document = JsonDocument.Parse(value);
        return document.RootElement.GetString();
    }

    public string[]? GetStringArray(string key)
    {
        string? value = GetRawString(key);
        if (value == null)
            return null;
        
        using var document = JsonDocument.Parse(value);
        return document.RootElement
            .EnumerateArray()
            .Select(x => x.GetString() ?? throw new JsonException())
            .ToArray();
    }

    public int GetValueAsInt(string key)
    {
        string? value = GetRawString(key);
        if (value == null)
            return 0;
        
        return int.Parse(value, CultureInfo.InvariantCulture);
    }

    public double GetValueAsDouble(string key)
    {
        string? value = GetRawString(key);
        if (value == null)
            return 0;
        
        return double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    public bool GetValueAsBool(string key)
    {
        string? value = GetRawString(key);
        if (value == null)
            return false;
         
        return bool.Parse(value);
    }

    public void SetRawValue(string key, string value)
    {
        var index = FindOptionIndex(key);
        var entry = new KeyValuePair<string, string?>(key, value);
        if (index < 0)
            options.Add(entry);
        else
            options[index] = entry;
    }

    public void SetJsonString(string key, string value)
    {
        SetRawValue(key, JsonValue.Create(value).ToJsonString());
    }

    public void SetValue(string key, int value)
    {
        SetRawValue(key, value.ToString(CultureInfo.InvariantCulture));
    }

    public void SetValue(string key, double value)
    {
        SetRawValue(key, value.ToString(CultureInfo.InvariantCulture));
    }

    public void SetValue(string key, bool value)
    {
        SetRawValue(key, value.ToString().ToLowerInvariant());
    }

    public void SetValue(string key, string[] array)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (var item in array)
                writer.WriteStringValue(item ?? string.Empty);
            writer.WriteEndArray();
        }

        SetRawValue(key, Encoding.UTF8.GetString(stream.ToArray()));
    }

    public void SaveTo(string path)
    {
        // IMPORTANT: UTF8 with BOM could not be recognized by minecraft
        SaveTo(path, new UTF8Encoding(false));
    }

    public void SaveTo(string path, Encoding encoding)
    {
        using (var fs = File.Create(path))
        using (var writer = new StreamWriter(fs, encoding))
        {
            foreach (KeyValuePair<string, string?> keyvalue in options)
            {
                if (keyvalue.Value == null)
                    writer.WriteLine(keyvalue.Key);
                else
                {
                    var line = ToKeyValueString(keyvalue.Key, keyvalue.Value);
                    writer.WriteLine(line);
                }
            }
        }
    }

    private static string ToKeyValueString(string key, string value)
    {
        return key + ":" + value;
    }
}
