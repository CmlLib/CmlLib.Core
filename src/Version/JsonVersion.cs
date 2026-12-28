using System.Text.Json;
using CmlLib.Core.Files;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.ProcessBuilder;

namespace CmlLib.Core.Version;

public class JsonVersion : IVersion, IDisposable
{
    private readonly JsonVersionParserOptions _options;
    private readonly JsonDocument _json;
    private readonly JsonVersionDTO _model;

    public JsonVersion(JsonDocument jsonDocument, JsonVersionParserOptions options)
    {
        _options = options;
        _json = jsonDocument;
        _model = jsonDocument.RootElement.Deserialize(VersionJsonSerializerContext.Default.JsonVersionDTO) ??
            throw new ArgumentNullException();
        Id = _model.Id ?? throw new ArgumentException("Null Id");
    }

    public string Id { get; }
    public string MainJarId => getJarId();

    public string? InheritsFrom => _model.InheritsFrom;

    public IVersion? ParentVersion { get; set; }

    private AssetMetadata? _assetIndex;
    public AssetMetadata? AssetIndex => _assetIndex ??= getAssetIndex();

    private MFileMetadata? _client = null;
    public MFileMetadata? Client => _client ??= getClient();

    public JavaVersion? JavaVersion => _model.JavaVersion;

    private IReadOnlyCollection<MLibrary>? _libs = null;
    public IReadOnlyCollection<MLibrary> Libraries => _libs ??= getLibraries();

    public string? Jar => _model.Jar;

    private MLogFileMetadata? _logging;
    public MLogFileMetadata? Logging => _logging ??= getLogging();

    public string? MainClass => _model.MainClass;

    public string? MinecraftArguments => _model.MinecraftArguments;

    private bool _missingModernGameArguments;
    internal bool UsesLegacyGameArguments
    {
        get
        {
            if (string.IsNullOrEmpty(MinecraftArguments))
                return false;

            GetGameArguments(false);
            return _missingModernGameArguments;
        }
    }

    public DateTimeOffset ReleaseTime => _model.ReleaseTime;

    public string? Type => _model.Type;

    private IReadOnlyCollection<MArgument>? _gameArgs = null;
    private IReadOnlyCollection<MArgument>? _gameArgsForBase = null;
    public IReadOnlyCollection<MArgument> GetGameArguments(bool isBaseVersion)
    {
        if (isBaseVersion)
            return _gameArgsForBase ??= getGameArguments(true);
        else
            return _gameArgs ??= getGameArguments(false);
    }

    private IReadOnlyCollection<MArgument>? _jvmArgs = null;
    private IReadOnlyCollection<MArgument>? _jvmArgsForBase = null;
    public IReadOnlyCollection<MArgument> GetJvmArguments(bool isBaseVersion)
    {
        if (isBaseVersion)
            return _jvmArgsForBase ??= getJvmArguments(true);
        else
            return _jvmArgs ?? getJvmArguments(false);
    }

    private string getJarId()
    {
        var jar = this.GetInheritedProperty(v => v.Jar);
        if (string.IsNullOrEmpty(jar))
            return Id;
        else
            return jar;
    }

    private AssetMetadata? getAssetIndex()
    {
        if (string.IsNullOrEmpty(_model.AssetIndex?.Id))
        {
            if (string.IsNullOrEmpty(_model.Assets))
                return null;
            else
                return new AssetMetadata() { Id = _model.Assets };
        }
        else
            return _model.AssetIndex;
    }

    private MFileMetadata? getClient()
    {
        try
        {
            return _json.RootElement
                .GetProperty("downloads")
                .GetProperty(_options.Side)
                .Deserialize(VersionJsonSerializerContext.Default.MFileMetadata);
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
        catch (Exception)
        {
            if (!_options.SkipError)
                throw;
            return null;
        }
    }

    private IReadOnlyCollection<MLibrary> getLibraries()
    {
        if (!_json.RootElement.TryGetProperty("libraries", out var libProp))
            return [];

        if (_options.SkipError && libProp.ValueKind != JsonValueKind.Array)
            return [];

        var libList = new List<MLibrary>();
        foreach (var libJson in libProp.EnumerateArray())
        {
            try
            {
                var lib = JsonLibraryParser.Parse(libJson);
                if (lib != null)
                    libList.Add(lib);
            }
            catch (Exception) when (_options.SkipError)
            {
                continue;
            }
        }
        return libList;
    }

    private MLogFileMetadata? getLogging()
    {
        try
        {
            return _json.RootElement
                .GetProperty("logging")
                .GetProperty(_options.Side)
                .Deserialize(VersionJsonSerializerContext.Default.MLogFileMetadata);
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
        catch (Exception)
        {
            if (!_options.SkipError)
                throw;
            return null;
        }
    }

    private IReadOnlyCollection<MArgument> getGameArguments(bool isBaseVersion)
    {
        try
        {
            var prop = _json.RootElement
                .GetProperty("arguments")
                .GetProperty("game");
            var args = JsonArgumentParser.Parse(prop);
            _gameArgs = args;
            _gameArgsForBase = args;
        }
        catch (KeyNotFoundException)
        {
            var args = MinecraftArguments;
            _missingModernGameArguments = true;
            if (string.IsNullOrEmpty(args))
            {
                _gameArgs = Array.Empty<MArgument>();
                _gameArgsForBase = Array.Empty<MArgument>();
            }
            else
            {
                _gameArgs = args
                    .Split(' ')
                    .Select(arg => new MArgument(arg))
                    .ToArray();
                _gameArgsForBase = Array.Empty<MArgument>();
            }
        }
        catch (Exception)
        {
            if (!_options.SkipError)
                throw;
            _gameArgs = Array.Empty<MArgument>();
            _gameArgsForBase = Array.Empty<MArgument>();
        }

        return isBaseVersion ? _gameArgsForBase : _gameArgs;
    }

    private IReadOnlyCollection<MArgument> getJvmArguments(bool isBaseVersion)
    {
        try
        {
            var prop = _json.RootElement
                .GetProperty("arguments")
                .GetProperty("jvm");
            var args = JsonArgumentParser.Parse(prop);
            _jvmArgs = args;
            _jvmArgsForBase = args;
        }
        catch (KeyNotFoundException)
        {
            _jvmArgs = Array.Empty<MArgument>();
            _jvmArgsForBase = Array.Empty<MArgument>();
        }
        catch (Exception)
        {
            if (!_options.SkipError)
                throw;
            _jvmArgs = Array.Empty<MArgument>();
            _jvmArgsForBase = Array.Empty<MArgument>();
        }
        return isBaseVersion ? _jvmArgsForBase : _jvmArgs;
    }

    public string? GetProperty(string key)
    {
        if (_json.RootElement.TryGetProperty(key, out var prop))
            return prop.ToString();
        else
            return null;
    }

    public void Dispose()
    {
        _json.Dispose();
    }
}