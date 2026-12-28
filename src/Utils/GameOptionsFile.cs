using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CmlLib.Core.Utils;

public class GameOptionsFile
{
    public const int MaxOptionFileLength = 1024 * 1024;

    private static readonly char[] InvalidKeyCharacters = [':', '\r', '\n'];
    private static readonly char[] LineBreakCharacters = ['\r', '\n'];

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

    public string this[string key] => GetRawString(key);
    public IReadOnlyList<KeyValuePair<string, string?>> Entries => options.AsReadOnly();

    private readonly List<KeyValuePair<string, string?>> options = new();

    private int FindOptionIndex(string key)
    {
        if (key == null)
            throw new ArgumentNullException(nameof(key));

        // A null value marks a line without a colon. An empty string is a valid value.
        return options.FindLastIndex(entry => entry.Value != null && entry.Key == key);
    }

    public bool ContainsKey(string key)
    {
        return FindOptionIndex(key) >= 0;
    }

    /// <summary>Removes all occurrences of the option, preserving lines without a colon.</summary>
    public bool Remove(string key)
    {
        if (key == null)
            throw new ArgumentNullException(nameof(key));

        return options.RemoveAll(entry => entry.Value != null && entry.Key == key) > 0;
    }

    public string GetRawString(string key)
    {
        var index = FindOptionIndex(key);
        if (index < 0)
            throw new KeyNotFoundException($"The given key '{key}' was not present in the collection.");

        return options[index].Value!;
    }

    public string? GetJsonString(string key)
    {
        using var document = JsonDocument.Parse(GetRawString(key));
        return document.RootElement.GetString();
    }

    public string[] GetStringArray(string key)
    {
        using var document = JsonDocument.Parse(GetRawString(key));
        return document.RootElement
            .EnumerateArray()
            .Select(x => x.GetString() ?? throw new JsonException())
            .ToArray();
    }

    public int GetValueAsInt(string key)
    {
        return int.Parse(GetRawString(key), CultureInfo.InvariantCulture);
    }

    public double GetValueAsDouble(string key)
    {
        return double.Parse(GetRawString(key), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    public bool GetValueAsBool(string key)
    {
        return bool.Parse(GetRawString(key));
    }

    public void SetRawValue(string key, string value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));
        if (value.IndexOfAny(LineBreakCharacters) >= 0)
            throw new ArgumentException("Raw option values cannot contain line breaks.", nameof(value));

        var index = FindOptionIndex(key);
        if (key.IndexOfAny(InvalidKeyCharacters) >= 0)
            throw new ArgumentException("Option keys cannot contain colons or line breaks.", nameof(key));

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
