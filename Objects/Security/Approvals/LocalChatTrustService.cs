namespace NetworkMonitor.Security;

/// <summary>
/// In-process trust state shared between the built-in MAUI chat and the local agent.
/// It is only mutable from local UI code and is never populated from Rabbit/backend payloads.
/// </summary>
public interface ILocalChatTrustService
{
    bool IsHighSessionActive { get; }
    DateTimeOffset? ExpiresAt { get; }

    void ActivateHighSession(TimeSpan? lifetime = null);
    void DeactivateHighSession();
    void RegisterChatSession(string? sessionId);
    void UnregisterChatSession(string? sessionId);
    bool VerifyRequest(string? requestSessionId);
}

public sealed class InMemoryLocalChatTrustService : ILocalChatTrustService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(15);

    private readonly object _lock = new();
    private readonly HashSet<string> _chatSessionIds = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public InMemoryLocalChatTrustService(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool IsHighSessionActive
    {
        get
        {
            lock (_lock)
            {
                PruneLocked();
                return _expiresAt > _timeProvider.GetUtcNow();
            }
        }
    }

    public DateTimeOffset? ExpiresAt
    {
        get
        {
            lock (_lock)
            {
                PruneLocked();
                return _expiresAt > _timeProvider.GetUtcNow() ? _expiresAt : null;
            }
        }
    }

    public void ActivateHighSession(TimeSpan? lifetime = null)
    {
        var duration = lifetime.GetValueOrDefault(DefaultLifetime);
        if (duration <= TimeSpan.Zero) duration = DefaultLifetime;
        lock (_lock)
        {
            _expiresAt = _timeProvider.GetUtcNow().Add(duration);
        }
    }

    public void DeactivateHighSession()
    {
        lock (_lock)
        {
            _expiresAt = DateTimeOffset.MinValue;
            _chatSessionIds.Clear();
        }
    }

    public void RegisterChatSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return;
        lock (_lock)
        {
            PruneLocked();
            _chatSessionIds.Add(sessionId.Trim());
        }
    }

    public void UnregisterChatSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return;
        lock (_lock)
        {
            _chatSessionIds.Remove(sessionId.Trim());
        }
    }

    public bool VerifyRequest(string? requestSessionId)
    {
        if (string.IsNullOrWhiteSpace(requestSessionId)) return false;

        lock (_lock)
        {
            PruneLocked();
            if (_expiresAt <= _timeProvider.GetUtcNow()) return false;

            var requestId = requestSessionId.Trim();
            foreach (var chatSessionId in _chatSessionIds)
            {
                if (string.Equals(requestId, chatSessionId, StringComparison.Ordinal) ||
                    requestId.StartsWith(chatSessionId + "_", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }

    private void PruneLocked()
    {
        if (_expiresAt != DateTimeOffset.MinValue && _expiresAt <= _timeProvider.GetUtcNow())
        {
            _expiresAt = DateTimeOffset.MinValue;
            _chatSessionIds.Clear();
        }
    }
}
