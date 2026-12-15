using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace CmlLib.Core.Utils;

public class GameOptionsFile : IEnumerable<KeyValuePair<string, string?>>
{
    public static readonly int MaxOptionFileLength = 1024 * 1024; // 1MB

    public static GameOptionsFile ReadFile(string filepath)
    {
        // Default Encoding : OS 
        return ReadFile(filepath, Encoding.Default);
    }

    public static GameOptionsFile ReadFile(string filepath, Encoding encoding)
    {
        var fileinfo = new FileInfo(filepath);
        if (fileinfo.Length > MaxOptionFileLength)
            throw new IOException("File is too big");

        var optionFile = new GameOptionsFile { FilePath = filepath };

        using (var fs = fileinfo.OpenRead())
        using (var reader = new StreamReader(fs, encoding))
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (!line.Contains(":"))
                    optionFile.options.Add(new KeyValuePair<string, string?>(line, null));
                else
                {
                    var keyvalue = FromKeyValueString(line);
                    optionFile.options.Add(new KeyValuePair<string, string?>(keyvalue.Key, keyvalue.Value));
                }
            }
        }

        return optionFile;
    }
    
    public static KeyValuePair<string, string> FromKeyValueString(string keyvalue)
    {
        if (keyvalue == null)
            throw new ArgumentNullException(nameof(keyvalue));

        var separatorIndex = keyvalue.IndexOf(':');
        if (separatorIndex < 0)
            throw new ArgumentException(
                "The option must contain a ':' separator.", nameof(keyvalue));

        var key = keyvalue.Substring(0, separatorIndex);
        var value = keyvalue.Substring(separatorIndex + 1);

        return new KeyValuePair<string, string>(key, value);
    }

    public string? this[string key] => GetRawValue(key);
    public string? FilePath { get; private set; }
    private readonly List<KeyValuePair<string, string?>> options;

    public GameOptionsFile()
    {
        this.options = new List<KeyValuePair<string, string?>>();
    }
    
    public GameOptionsFile(Dictionary<string, string?> options)
    {
        this.options = options.ToList();
    }
    
    public GameOptionsFile(Dictionary<string, string?> options, string path)
        : this(options)
    {
        this.FilePath = path;
    }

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

    public string? GetRawValue(string key)
    {
        var index = FindOptionIndex(key);
        if (index < 0)
            throw new KeyNotFoundException($"The given key '{key}' was not present in the collection.");

        return options[index].Value;
    }

    public string? GetValueAsString(string key)
    {
        string? value = GetRawValue(key);
        if (value == null)
            return null;
        return value.Trim().Trim('\"');
    }

    public string[]? GetValueAsArray(string key)
    {
        string? value = GetRawValue(key);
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
        string? value = GetRawValue(key);
        if (value == null)
            return 0;
        
        return int.Parse(value, CultureInfo.InvariantCulture);
    }

    public double GetValueAsDouble(string key)
    {
        string? value = GetRawValue(key);
        if (value == null)
            return 0;
        
        return double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    public bool GetValueAsBool(string key)
    {
        string? value = GetRawValue(key);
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

    public void SetValue(string key, string value)
    {
        SetRawValue(key, handleEmpty(value));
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

    public void SetValue(string key, object obj)
    {
        var str = Convert.ToString(obj, CultureInfo.InvariantCulture);
        if (str == null)
            return;
        SetValue(key, str);
    }

    public void Save()
    {
        if (string.IsNullOrEmpty(FilePath))
            throw new InvalidOperationException("FilePath was null");
        
        Save(FilePath);
    }

    public void Save(string path)
    {
        // IMPORTANT: UTF8 with BOM could not be recognized by minecraft
        Save(path, new UTF8Encoding(false));
    }

    public void Save(Encoding encoding)
    {
        if (string.IsNullOrEmpty(FilePath))
            throw new InvalidOperationException("FilePath was null");
        
        Save(FilePath, encoding);
    }

    public void Save(string path, Encoding encoding)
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
    
    private static string handleEmpty(string value)
    {
        if (value.Contains(" "))
            value = "\"" + value + "\"";
        return value;
    }

    public IEnumerator<KeyValuePair<string, string?>> GetEnumerator()
    {
        return options.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
