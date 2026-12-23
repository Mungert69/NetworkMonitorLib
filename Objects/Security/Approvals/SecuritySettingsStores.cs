using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NetworkMonitor.Security;

public interface ISecuritySettingsStore
{
    bool CanWrite { get; }
    Task<SecuritySettings> GetAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(Func<SecuritySettings, SecuritySettings> update, CancellationToken cancellationToken = default);
}

public sealed class JsonAppSettingsSecurityStore : ISecuritySettingsStore
{
    private readonly string _appSettingsPath;
    private readonly ILogger _logger;

    public JsonAppSettingsSecurityStore(string appSettingsPath, ILogger logger)
    {
        _appSettingsPath = AppSettingsJsonFile.GetPath(appSettingsPath);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool CanWrite => true;

    public async Task<SecuritySettings> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var root = await AppSettingsJsonFile.ReadAsync(_appSettingsPath, cancellationToken).ConfigureAwait(false);
            return Parse(root);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Unable to parse appsettings.json while reading Security settings.");
            return SecuritySettingsValidator.CreateInvalid("Security settings JSON is invalid.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to read Security settings from {Path}.", _appSettingsPath);
            return SecuritySettingsValidator.CreateInvalid("Security settings could not be read.");
        }
    }

    public async Task UpdateAsync(
        Func<SecuritySettings, SecuritySettings> update,
        CancellationToken cancellationToken = default)
    {
        if (update == null) throw new ArgumentNullException(nameof(update));

        await AppSettingsJsonFile.UpdateAsync(_appSettingsPath, root =>
        {
            var current = Parse(root);
            var updated = update(current) ?? current;
            updated.IsValid = true;
            updated.ValidationError = null;
            SecuritySettingsValidator.Normalize(updated, _logger, logWarnings: false);
            var node = JsonSerializer.SerializeToNode(updated, SecurityJson.Options) as JsonObject ?? new JsonObject();
            root["Security"] = node;
            return root;
        }, cancellationToken).ConfigureAwait(false);
    }

    internal static SecuritySettings Parse(JsonObject root)
    {
        if (!root.TryGetPropertyValue("Security", out var securityNode) || securityNode == null)
        {
            return new SecuritySettings { Level = SecurityLevel.None };
        }

        if (securityNode is not JsonObject)
        {
            return SecuritySettingsValidator.CreateInvalid("Security section must be a JSON object.");
        }

        try
        {
            var settings = securityNode.Deserialize<SecuritySettings>(SecurityJson.Options) ?? new SecuritySettings();
            SecuritySettingsValidator.Normalize(settings);
            return settings;
        }
        catch (JsonException ex)
        {
            return SecuritySettingsValidator.CreateInvalid($"Security section is invalid: {ex.Message}");
        }
        catch (NotSupportedException ex)
        {
            return SecuritySettingsValidator.CreateInvalid($"Security section is invalid: {ex.Message}");
        }
    }
}

public sealed class ReadOnlyConfigurationSecurityStore : ISecuritySettingsStore
{
    private readonly SecuritySettings _settings;

    public ReadOnlyConfigurationSecurityStore(IConfiguration configuration, ILogger logger)
    {
        if (configuration == null) throw new ArgumentNullException(nameof(configuration));
        _settings = BindFromConfiguration(configuration, logger ?? throw new ArgumentNullException(nameof(logger)));
    }

    public bool CanWrite => false;

    public Task<SecuritySettings> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_settings);

    public Task UpdateAsync(Func<SecuritySettings, SecuritySettings> update, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The configuration-backed security store is read-only.");

    private static SecuritySettings BindFromConfiguration(IConfiguration configuration, ILogger logger)
    {
        var section = configuration.GetSection("Security");
        if (!section.Exists())
        {
            return new SecuritySettings { Level = SecurityLevel.None };
        }

        try
        {
            var settings = section.Get<SecuritySettings>() ?? new SecuritySettings();
            SecuritySettingsValidator.Normalize(settings, logger);
            return settings;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Invalid Security configuration section.");
            return SecuritySettingsValidator.CreateInvalid($"Security configuration is invalid: {ex.Message}");
        }
    }
}
