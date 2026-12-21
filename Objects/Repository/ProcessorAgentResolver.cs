using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkMonitor.Objects.Repository
{
    /// <summary>
    /// Provides persisted last-seen timestamps for processors. Implementations
    /// query the database rather than relying on processor-state broadcasts.
    /// </summary>
    public interface IProcessorActivityLookup
    {
        Task<IReadOnlyDictionary<string, DateTime?>> GetLastSeenAsync(
            IReadOnlyCollection<string> appIds,
            CancellationToken cancellationToken = default);
    }

    public sealed record ProcessorActivityInfo(
        DateTime? LastSeenAtUtc,
        bool IsActive,
        string LastSeenDescription);

    public sealed class AgentResolutionResult
    {
        public bool Success { get; init; }
        public string AgentId { get; init; } = "";
        public string Message { get; init; } = "";
    }

    /// <summary>
    /// Resolves processors using the in-memory topology/capability state plus
    /// LastSeenAtUtc read fresh from the database when a live operation requires
    /// an active agent. User-owned agents are preferred over shared system agents.
    /// Endpoint/config resolution does not require activity because host changes
    /// are stored centrally and applied when the agent reconnects.
    /// </summary>
    public interface IProcessorAgentResolver
    {
        Task<AgentResolutionResult> ResolveCommandAgentAsync(
            string command,
            string? agentLocation,
            string? userId,
            bool requireOwned = false,
            bool requireActive = true,
            string? displayCommand = null,
            CancellationToken cancellationToken = default);

        Task<AgentResolutionResult> ResolveEndpointAgentAsync(
            string endpoint,
            string? agentLocation,
            string? userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<string, ProcessorActivityInfo>> GetActivityAsync(
            IEnumerable<string> appIds,
            CancellationToken cancellationToken = default);

        Task<ProcessorActivityInfo> GetActivityAsync(
            string appId,
            CancellationToken cancellationToken = default);
    }

    public class ProcessorAgentResolver : IProcessorAgentResolver
    {
        public const int DefaultActiveWindowMinutes = 10;

        private readonly IProcessorState _processorState;
        private readonly IProcessorActivityLookup _activityLookup;
        private readonly TimeSpan _activeWindow;
        private readonly TimeProvider _timeProvider;

        public ProcessorAgentResolver(
            IProcessorState processorState,
            IProcessorActivityLookup activityLookup,
            int activeWindowMinutes = DefaultActiveWindowMinutes,
            TimeProvider? timeProvider = null)
        {
            _processorState = processorState ?? throw new ArgumentNullException(nameof(processorState));
            _activityLookup = activityLookup ?? throw new ArgumentNullException(nameof(activityLookup));
            _activeWindow = TimeSpan.FromMinutes(activeWindowMinutes > 0 ? activeWindowMinutes : DefaultActiveWindowMinutes);
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public TimeSpan ActiveWindow => _activeWindow;

        public async Task<AgentResolutionResult> ResolveCommandAgentAsync(
            string command,
            string? agentLocation,
            string? userId,
            bool requireOwned = false,
            bool requireActive = true,
            string? displayCommand = null,
            CancellationToken cancellationToken = default)
        {
            var processors = _processorState.GetProcessorListAll(false);
            var activity = requireActive
                ? await GetActivityForProcessorsAsync(processors, cancellationToken).ConfigureAwait(false)
                : new Dictionary<string, ProcessorActivityInfo>(StringComparer.OrdinalIgnoreCase);
            string messageCommand = string.IsNullOrWhiteSpace(displayCommand) ? command : displayCommand!;
            return requireOwned
                ? ResolveOwnedCommand(command, messageCommand, agentLocation, userId, processors, activity, requireActive)
                : ResolveGeneralCommand(command, messageCommand, agentLocation, userId, processors, activity, requireActive);
        }

        public Task<AgentResolutionResult> ResolveEndpointAgentAsync(
            string endpoint,
            string? agentLocation,
            string? userId,
            CancellationToken cancellationToken = default)
        {
            // Host configuration is stored centrally and delivered when an agent
            // reconnects, so endpoint selection must not require the agent to be
            // active. Capability/access/load checks still apply.
            var processors = _processorState.GetProcessorListAll(false);

            if (!string.IsNullOrWhiteSpace(agentLocation))
            {
                var selected = FindByLocation(processors, agentLocation);
                if (selected == null)
                {
                    return Task.FromResult(Failure(string.Format(PlanFeedbackConstants.AgentNotFoundForLocation, agentLocation)));
                }
                if (selected.IsPrivate && !IsOwnedBy(selected, userId))
                {
                    return Task.FromResult(Failure(string.Format(PlanFeedbackConstants.AgentNotOwned, AppConstants.FrontendUrl)));
                }
                if (!selected.IsEnabled)
                {
                    return Task.FromResult(Failure(string.Format(PlanFeedbackConstants.AgentNotEnabled, AppConstants.FrontendUrl)));
                }
                if (selected.Load >= selected.MaxLoad)
                {
                    return Task.FromResult(Failure(string.Format(PlanFeedbackConstants.AgentOverMaxLoad, AppConstants.FrontendUrl)));
                }
                if (IsEndpointDisabled(selected, endpoint))
                {
                    return Task.FromResult(Failure(string.Format(
                        PlanFeedbackConstants.EndpointNotAvailableForAgentLocation,
                        endpoint,
                        agentLocation,
                        AppConstants.FrontendUrl)));
                }
                return Task.FromResult(Success(selected.AppID));
            }

            var candidates = processors
                .Where(p => IsAccessible(p, userId)
                    && p.IsEnabled
                    && p.Load < p.MaxLoad
                    && !IsEndpointDisabled(p, endpoint))
                .OrderByDescending(p => IsOwnedBy(p, userId))
                .ThenBy(p => p.Load)
                .ThenBy(p => p.AppID, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (candidates.Count == 0)
            {
                return Task.FromResult(Failure(string.Format(
                    PlanFeedbackConstants.NoProcessorForEndpoint,
                    endpoint,
                    AppConstants.FrontendUrl)));
            }

            var chosen = candidates[0];
            _processorState.AddLoad(chosen.AppID);
            return Task.FromResult(Success(chosen.AppID));
        }

        public async Task<IReadOnlyDictionary<string, ProcessorActivityInfo>> GetActivityAsync(
            IEnumerable<string> appIds,
            CancellationToken cancellationToken = default)
        {
            var ids = appIds?
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<string>();
            if (ids.Count == 0)
            {
                return new Dictionary<string, ProcessorActivityInfo>(StringComparer.OrdinalIgnoreCase);
            }

            var lastSeen = await _activityLookup.GetLastSeenAsync(ids, cancellationToken).ConfigureAwait(false);
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var result = new Dictionary<string, ProcessorActivityInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in ids)
            {
                DateTime? seen = lastSeen != null && lastSeen.TryGetValue(id, out var value) ? value : null;
                result[id] = BuildActivity(seen, now);
            }
            return result;
        }

        public async Task<ProcessorActivityInfo> GetActivityAsync(
            string appId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(appId))
            {
                return BuildActivity(null, _timeProvider.GetUtcNow().UtcDateTime);
            }
            var map = await GetActivityAsync(new[] { appId }, cancellationToken).ConfigureAwait(false);
            return map.TryGetValue(appId, out var info)
                ? info
                : BuildActivity(null, _timeProvider.GetUtcNow().UtcDateTime);
        }

        private async Task<Dictionary<string, ProcessorActivityInfo>> GetActivityForProcessorsAsync(
            List<ProcessorObj> processors,
            CancellationToken cancellationToken)
        {
            var map = await GetActivityAsync(processors.Select(p => p.AppID), cancellationToken).ConfigureAwait(false);
            return new Dictionary<string, ProcessorActivityInfo>(map, StringComparer.OrdinalIgnoreCase);
        }

        private AgentResolutionResult ResolveGeneralCommand(
            string command,
            string displayCommand,
            string? agentLocation,
            string? userId,
            List<ProcessorObj> processors,
            Dictionary<string, ProcessorActivityInfo> activity,
            bool requireActive)
        {
            if (!string.IsNullOrWhiteSpace(agentLocation))
            {
                var selected = FindByLocation(processors, agentLocation);
                if (selected == null)
                {
                    return Failure(string.Format(PlanFeedbackConstants.AgentNotFoundForLocation, agentLocation));
                }
                if (selected.IsPrivate && !IsOwnedBy(selected, userId))
                {
                    return Failure(string.Format(PlanFeedbackConstants.AgentNotOwned, AppConstants.FrontendUrl));
                }
                if (!selected.IsEnabled)
                {
                    return Failure(string.Format(PlanFeedbackConstants.AgentNotEnabled, AppConstants.FrontendUrl));
                }
                if (selected.Load >= selected.MaxLoad)
                {
                    return Failure(string.Format(PlanFeedbackConstants.AgentOverMaxLoad, AppConstants.FrontendUrl));
                }
                if (requireActive)
                {
                    var selectedActivity = ActivityFor(activity, selected.AppID);
                    if (!selectedActivity.IsActive)
                    {
                        return Failure(OfflineMessage(selected.Location, null, selectedActivity));
                    }
                }
                if (!IsCommandDisabled(selected, command))
                {
                    return Success(selected.AppID);
                }

                var fallback = SelectCommandCandidate(processors, activity, command, userId, requireActive);
                if (fallback == null)
                {
                    return Failure(string.Format(
                        selected.IsPrivate
                            ? PlanFeedbackConstants.AgentCannotRunCommand
                            : PlanFeedbackConstants.SystemAgentUnavailableForCommand,
                        displayCommand,
                        AppConstants.FrontendUrl));
                }

                var replacementLocation = _processorState.LocationFromID(fallback.AppID);
                return new AgentResolutionResult
                {
                    Success = true,
                    AgentId = fallback.AppID,
                    Message = string.Format(
                        PlanFeedbackConstants.AgentLocationSwapped,
                        agentLocation,
                        displayCommand,
                        replacementLocation)
                };
            }

            var candidate = SelectCommandCandidate(processors, activity, command, userId, requireActive);
            if (candidate == null)
            {
                return Failure(string.Format(
                    PlanFeedbackConstants.NoAccessibleAgentForCommand,
                    displayCommand,
                    AppConstants.FrontendUrl));
            }
            return Success(candidate.AppID);
        }

        private AgentResolutionResult ResolveOwnedCommand(
            string command,
            string displayCommand,
            string? agentLocation,
            string? userId,
            List<ProcessorObj> processors,
            Dictionary<string, ProcessorActivityInfo> activity,
            bool requireActive)
        {
            if (string.IsNullOrWhiteSpace(agentLocation))
            {
                return Failure(PlanFeedbackConstants.AgentLocationRequired);
            }

            var selected = FindByLocation(processors, agentLocation);
            if (selected == null)
            {
                return Failure(string.Format(PlanFeedbackConstants.AgentNotFoundForLocation, agentLocation));
            }
            if (!IsOwnedBy(selected, userId))
            {
                return Failure(string.Format(PlanFeedbackConstants.AgentNotOwned, AppConstants.FrontendUrl));
            }
            if (!selected.IsPrivate)
            {
                return Failure(string.Format(PlanFeedbackConstants.SystemAgentUnavailableForCommand, AppConstants.FrontendUrl));
            }
            if (!selected.IsEnabled)
            {
                return Failure(string.Format(PlanFeedbackConstants.AgentNotEnabled, AppConstants.FrontendUrl));
            }
            if (selected.Load >= selected.MaxLoad)
            {
                return Failure(string.Format(PlanFeedbackConstants.AgentOverMaxLoad, AppConstants.FrontendUrl));
            }
            if (requireActive)
            {
                var selectedActivity = ActivityFor(activity, selected.AppID);
                if (!selectedActivity.IsActive)
                {
                    return Failure(OfflineMessage(selected.Location, null, selectedActivity));
                }
            }
            if (IsCommandDisabled(selected, command))
            {
                return Failure(string.Format(
                    PlanFeedbackConstants.AgentCannotRunCommand,
                    displayCommand,
                    AppConstants.FrontendUrl));
            }
            return Success(selected.AppID);
        }

        private ProcessorObj? SelectCommandCandidate(
            List<ProcessorObj> processors,
            Dictionary<string, ProcessorActivityInfo> activity,
            string command,
            string? userId,
            bool requireActive)
        {
            return processors
                .Where(p => IsAccessible(p, userId)
                    && p.IsEnabled
                    && p.Load < p.MaxLoad
                    && !IsCommandDisabled(p, command)
                    && (!requireActive || ActivityFor(activity, p.AppID).IsActive))
                .OrderByDescending(p => IsOwnedBy(p, userId))
                .ThenBy(p => p.Load)
                .ThenBy(p => p.AppID, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }

        private static ProcessorObj? FindByLocation(List<ProcessorObj> processors, string agentLocation)
        {
            return processors.FirstOrDefault(p =>
                string.Equals(p.Location, agentLocation, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsAccessible(ProcessorObj processor, string? userId)
        {
            if (!processor.IsPrivate)
            {
                return true;
            }
            return IsOwnedBy(processor, userId);
        }

        private static bool IsOwnedBy(ProcessorObj processor, string? userId)
        {
            return !string.IsNullOrWhiteSpace(userId)
                && !string.Equals(userId, "default", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(processor.Owner)
                && string.Equals(processor.Owner, userId, StringComparison.Ordinal);
        }

        private static bool IsCommandDisabled(ProcessorObj processor, string command)
        {
            return processor.DisabledCommands != null
                && processor.DisabledCommands.Contains(command, StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsEndpointDisabled(ProcessorObj processor, string endpoint)
        {
            return processor.DisabledEndPointTypes != null
                && processor.DisabledEndPointTypes.Contains(endpoint, StringComparer.OrdinalIgnoreCase);
        }

        private ProcessorActivityInfo ActivityFor(
            Dictionary<string, ProcessorActivityInfo> map,
            string appId)
        {
            return map.TryGetValue(appId, out var info)
                ? info
                : BuildActivity(null, _timeProvider.GetUtcNow().UtcDateTime);
        }

        private ProcessorActivityInfo BuildActivity(DateTime? lastSeenAtUtc, DateTime nowUtc)
        {
            bool isActive = lastSeenAtUtc.HasValue
                && lastSeenAtUtc.Value >= nowUtc.Subtract(_activeWindow);
            return new ProcessorActivityInfo(
                lastSeenAtUtc,
                isActive,
                DescribeLastSeen(lastSeenAtUtc, nowUtc));
        }

        private static string DescribeLastSeen(DateTime? lastSeenAtUtc, DateTime nowUtc)
        {
            if (!lastSeenAtUtc.HasValue)
            {
                return "";
            }
            var elapsed = nowUtc - lastSeenAtUtc.Value;
            if (elapsed < TimeSpan.Zero)
            {
                elapsed = TimeSpan.Zero;
            }
            if (elapsed < TimeSpan.FromMinutes(1))
            {
                return "less than a minute ago";
            }
            if (elapsed < TimeSpan.FromHours(1))
            {
                int minutes = Math.Max(1, (int)elapsed.TotalMinutes);
                return minutes == 1 ? "1 minute ago" : $"{minutes} minutes ago";
            }
            if (elapsed < TimeSpan.FromDays(1))
            {
                int hours = Math.Max(1, (int)elapsed.TotalHours);
                return hours == 1 ? "1 hour ago" : $"{hours} hours ago";
            }
            int days = Math.Max(1, (int)elapsed.TotalDays);
            return days == 1 ? "1 day ago" : $"{days} days ago";
        }

        public static string OfflineMessage(string? location, string? appId, ProcessorActivityInfo activity)
        {
            string identity = !string.IsNullOrWhiteSpace(location) ? location! : (appId ?? "");
            if (!activity.LastSeenAtUtc.HasValue)
            {
                return string.Format(
                    !string.IsNullOrWhiteSpace(location)
                        ? PlanFeedbackConstants.AgentNeverSeen
                        : PlanFeedbackConstants.AgentNeverSeenById,
                    identity);
            }
            return string.Format(
                !string.IsNullOrWhiteSpace(location)
                    ? PlanFeedbackConstants.AgentOfflineForLocation
                    : PlanFeedbackConstants.AgentOfflineForAgentId,
                identity,
                activity.LastSeenDescription);
        }

        private static AgentResolutionResult Success(string agentId) => new()
        {
            Success = true,
            AgentId = agentId,
            Message = ""
        };

        private static AgentResolutionResult Failure(string message) => new()
        {
            Success = false,
            AgentId = "",
            Message = message
        };
    }
}
