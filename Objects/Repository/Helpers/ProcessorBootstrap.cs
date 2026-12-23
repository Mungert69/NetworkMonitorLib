using System;

namespace NetworkMonitor.Objects.Repository.Helpers;

/// <summary>
/// Shared matching rules for unauthenticated processor bootstrap identities.
/// </summary>
public static class ProcessorBootstrap
{
    public const string BootstrapAppId = "usersetup";
    private const string PlaceholderAuthKey = "none";

    public static bool IsBootstrapPublisher(string? publisherUserId)
    {
        if (string.IsNullOrWhiteSpace(publisherUserId))
        {
            return false;
        }

        return string.Equals(publisherUserId.Trim(), BootstrapAppId, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBootstrapAppId(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return false;
        }

        string value = appId.Trim();
        return string.Equals(value, BootstrapAppId, StringComparison.OrdinalIgnoreCase) ||
            value.EndsWith("-" + BootstrapAppId, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBootstrapAuthKey(string? authKey)
    {
        return string.IsNullOrWhiteSpace(authKey) ||
            string.Equals(authKey.Trim(), PlaceholderAuthKey, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBootstrap(string? appId, string? authKey)
    {
        return IsBootstrapAppId(appId) || IsBootstrapAuthKey(authKey);
    }

    public static bool IsBootstrapPublisherForApp(string? publisherUserId, string? appId)
    {
        return IsBootstrapPublisher(publisherUserId) && IsBootstrapAppId(appId);
    }
}
