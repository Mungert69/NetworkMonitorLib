using NetworkMonitor.Objects;
using System;
using System.Text;
using System.Text.Json;

namespace NetworkMonitor.Utils.Helpers;

public class PrintPropertiesAsJson
{
    private static string NormalizeJsonFragment(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return string.Empty;
        var fragment = json.Trim();
        if (fragment.StartsWith("{")) fragment = fragment.Substring(1);
        if (fragment.EndsWith("}")) fragment = fragment.Substring(0, fragment.Length - 1);
        return fragment.Trim().Trim(',').Trim();
    }

    public static string MergeJsonStrings(string? jsonString1, string? jsonString2)
    {
        if (String.IsNullOrEmpty(jsonString1) && String.IsNullOrEmpty(jsonString2)) return "";
        if (String.IsNullOrEmpty(jsonString1)) return jsonString2 ?? "";
        if (String.IsNullOrEmpty(jsonString2)) return jsonString1 ?? "";

        var part1 = NormalizeJsonFragment(jsonString1);
        var part2 = NormalizeJsonFragment(jsonString2);

        if (string.IsNullOrEmpty(part1) && string.IsNullOrEmpty(part2)) return "{}";
        if (string.IsNullOrEmpty(part1)) return "{" + part2 + "}";
        if (string.IsNullOrEmpty(part2)) return "{" + part1 + "}";
        // Preserve legacy ordering semantics: second JSON fragment first, then first fragment.
        return "{" + part2 + ", " + part1 + "}";
    }

    public static string MergeJsonStrings(string? jsonString1, string? jsonString2, string? jsonString3)
    {
        if (string.IsNullOrEmpty(jsonString1) && string.IsNullOrEmpty(jsonString2) && string.IsNullOrEmpty(jsonString3)) return "{}";
        if (string.IsNullOrEmpty(jsonString1)) return MergeJsonStrings(jsonString2, jsonString3);
        if (string.IsNullOrEmpty(jsonString2)) return MergeJsonStrings(jsonString1, jsonString3);
        if (string.IsNullOrEmpty(jsonString3)) return MergeJsonStrings(jsonString1, jsonString2);

        var merged12 = MergeJsonStrings(jsonString1, jsonString2);
        return MergeJsonStrings(merged12, jsonString3);
    }

    public static string PrintMessageIDProperties(string messageID)
    {
        StringBuilder output = new StringBuilder();

        output.Append("{");

        output.Append("\"message_id\" : \"").Append(messageID).Append("\"");

        output.Append("}");

        return output.ToString();
    }

    public static string PrintTSResultObjProperties<TData, SData>(TResultObj<TData, SData> resultObj)
    {
        return JsonSerializer.Serialize(new
        {
            message = resultObj?.Message ?? string.Empty,
            success = resultObj?.Success ?? false
        });

    }
    public static string PrintTResultObjProperties<TData>(TResultObj<TData> resultObj)
    {
        return JsonSerializer.Serialize(new
        {
            message = resultObj?.Message ?? string.Empty,
            success = resultObj?.Success ?? false
        });

    }
    public static string PrintResultObjProperties(ResultObj resultObj)
    {
        return JsonSerializer.Serialize(new
        {
            message = resultObj?.Message ?? string.Empty,
            success = resultObj?.Success ?? false
        });
    }
    public static string PrintUserInfoPropertiesWithDate(UserInfo user, bool isUserLoggedIn, string currentTime, bool detail, bool includeAccountTokenInfo = true)
    {
        StringBuilder output = new StringBuilder();

        output.Append("{");

        output.Append("\"current_time\" : \"").Append(currentTime).Append("\", ");
        output.Append("\"logged_in\" : ").Append(isUserLoggedIn.ToString().ToLower()).Append(", ");

        if (isUserLoggedIn) output.Append("\"email\" : \"").Append(user.Email).Append("\", ");


        if (detail && isUserLoggedIn)
        {
            if (!string.IsNullOrEmpty(user.Name)) output.Append("\"name\" : \"").Append(user.Name).Append("\", ");
            output.Append("\"account_type\" : \"").Append(user.AccountType).Append("\", ");
            output.Append("\"email_verified\" : \"").Append(user.Email_verified.ToString().ToLowerInvariant()).Append("\", ");
            output.Append("\"disabled_email_alerts\" : ").Append(user.DisableEmail.ToString().ToLowerInvariant()).Append(", ");
            output.Append("\"host_limit\" : ").Append(user.HostLimit).Append(", ");
            if (includeAccountTokenInfo)
            {
                // TokensUsed is actually remaining tokens and can go negative
                // after overspend. Never present a negative balance.
                output.Append("\"turbo_llm_tokens\" : ").Append(Math.Max(0, user.TokensUsed)).Append(", ");
            }
        }
        if (output.Length >= 2 && output.ToString(output.Length - 2, 2) == ", ")
        {
            output.Length -= 2;
        }
        output.Append("}");
        return output.ToString();

    }
    public static string PrintUserInfoProperties(UserInfo user, bool isUserLoggedIn, TimeZoneInfo clientTimeZone, bool detail, bool includeAccountTokenInfo = true)
    {
        var currentTime = StringUtils.GetFormattedDateTime(DateTime.UtcNow, clientTimeZone);
        return PrintUserInfoPropertiesWithDate(user, isUserLoggedIn, currentTime, detail, includeAccountTokenInfo);
    }

    public static string PrintMonitorPingInfoDateRangeProperties(MonitorPingInfo monitorPingInfo, TimeZoneInfo clientTimeZone)
    {
        StringBuilder output = new StringBuilder();

        output.Append("{");
        StringUtils.AppendFormattedDateTime(output, monitorPingInfo.DateStarted, clientTimeZone, "date_started");
        StringUtils.AppendFormattedDateTime(output, monitorPingInfo.DateEnded, clientTimeZone, "date_ended");
        if (output.Length >= 2 && output.ToString(output.Length - 2, 2) == ", ")
        {
            output.Length -= 2;
        }
        output.Append("}");

        return output.ToString();
    }
    public static string PrintMonitorPingInfoProperties(MonitorPingInfo monitorPingInfo, bool detail) =>
        JsonSerializer.Serialize(LlmMeasurementRowProjector.Project(monitorPingInfo, detail));

    public static string PrintMonitorIPProperties(MonitorIP monitorIP, bool detail)
    {
        StringBuilder output = new StringBuilder();

        output.Append("{");
        output.Append("\"address\" : \"").Append(monitorIP.Address).Append("\", ");
        output.Append("\"id\" : ").Append(monitorIP.ID).Append(", ");
        output.Append("\"low_threshold\" : ").Append(JsonSerializer.Serialize(monitorIP.LowThreshold)).Append(", ");
        output.Append("\"high_threshold\" : ").Append(JsonSerializer.Serialize(monitorIP.HighThreshold)).Append(", ");
        if (!string.IsNullOrEmpty(monitorIP.EditAuthKey)) output.Append("\"auth_key\" : \"").Append(monitorIP.EditAuthKey).Append("\", ");
        if (detail)
        {
            if (monitorIP.UserID == "default" && !string.IsNullOrEmpty(monitorIP.AddUserEmail) && monitorIP.AddUserEmail != "hidden") output.Append("\"email\" : \"").Append(monitorIP.AddUserEmail).Append("\", ");
            output.Append("\"endpoint\" : \"").Append(monitorIP.EndPointType).Append("\", ");
            if (monitorIP.Port != 0) output.Append("\"port\" : ").Append(monitorIP.Port).Append(", ");
            output.Append("\"timeout\" : ").Append(monitorIP.Timeout).Append(", ");
            if (monitorIP.SkipCycles.HasValue) output.Append("\"skip_cycles\" : ").Append(monitorIP.SkipCycles.Value).Append(", ");
            if (!monitorIP.Enabled) output.Append("\"enabled\" : ").Append(monitorIP.Enabled.ToString().ToLowerInvariant()).Append(", ");
            output.Append("\"agent_location\" : \"").Append(monitorIP.AgentLocation).Append("\", ");
            if (!string.IsNullOrEmpty(monitorIP.Username)) output.Append("\"username\" : \"").Append(monitorIP.Username).Append("\", ");
            if (!string.IsNullOrEmpty(monitorIP.Password)) output.Append("\"password\" : \"").Append(MaskSecret(monitorIP.Password)).Append("\", ");
            var selectedArgs = string.IsNullOrWhiteSpace(monitorIP.Args) ? monitorIP.Username : monitorIP.Args;
            if (monitorIP.EndPointType == "blebroadcast")
            {
                var selectedMetric = NetworkMonitor.Connection.BleMetricCatalogue.MetricFromArgs(selectedArgs);
                if (selectedMetric != null) output.Append("\"metric\" : ").Append(JsonSerializer.Serialize(selectedMetric)).Append(", ");
                var definition = NetworkMonitor.Connection.EndpointMeasurementDefaults.Get(monitorIP.EndPointType, selectedArgs);
                output.Append("\"unit\" : ").Append(JsonSerializer.Serialize(definition.Unit)).Append(", ");
            }
            if (!string.IsNullOrEmpty(monitorIP.Args)) output.Append("\"args\" : \"").Append(monitorIP.Args).Append("\", ");

        }
        if (output.Length >= 2 && output.ToString(output.Length - 2, 2) == ", ")
        {
            output.Length -= 2;
        }
        output.Append("}");
        return output.ToString();
    }

    private static string MaskSecret(string value)
    {
        return string.IsNullOrEmpty(value) ? "" : "****";
    }

    public static string PrintAgentLocation(string agentLocation)
    {
        StringBuilder output = new StringBuilder();

        output.Append("{");
        output.Append("\"agent_location\" : \"").Append(agentLocation).Append("\"");
        output.Append("}");
        return output.ToString();
    }

    public static string PrintAgentProperties(ProcessorObj processorObj, bool detail, string llmRunnerType)
    {

        StringBuilder output = new StringBuilder();

        output.Append("{");
        output.Append("\"agent_location\" : \"").Append(processorObj.Location).Append("\", ");
        output.Append("\"is_active\" : ").Append(processorObj.IsActive ? "true" : "false").Append(", ");
        if (processorObj.LastSeenAtUtc.HasValue)
        {
            var lastSeenUtc = processorObj.LastSeenAtUtc.Value.Kind == DateTimeKind.Utc
                ? processorObj.LastSeenAtUtc.Value
                : DateTime.SpecifyKind(processorObj.LastSeenAtUtc.Value, DateTimeKind.Utc);
            output.Append("\"last_seen_at_utc\" : \"")
                .Append(lastSeenUtc.ToString("O"))
                .Append("\", ");
        }
        else
        {
            output.Append("\"last_seen_at_utc\" : null, ");
        }

        if (detail)
        {
            output.Append("\"available_functions\" : ").Append(processorObj.AvailableFunctionsJson(llmRunnerType)).Append(", ");
            output.Append("\"agent_id\" : \"").Append(processorObj.AppID).Append("\", ");
            output.Append("\"enabled\" : ").Append(processorObj.IsEnabled.ToString().ToLowerInvariant()).Append(", ");
            output.Append("\"load\" : ").Append(processorObj.Load).Append(", ");
            output.Append("\"max_load\" : \"").Append(processorObj.MaxLoad).Append("\", ");
            output.Append("\"send_agent_down_alert\" : ").Append(processorObj.SendAgentDownAlert.ToString().ToLowerInvariant()).Append(", ");
            output.Append("\"disabled_endpoints\" : ").Append(processorObj.DisabledEndPointTypesJson).Append(", ");
            output.Append("\"enabled_endpoints\" : ").Append(processorObj.EnabledEndPointTypesJson).Append(", ");

        }
        if (output.Length >= 2 && output.ToString(output.Length - 2, 2) == ", ")
        {
            output.Length -= 2;
        }
        output.Append("}");
        return output.ToString();
    }

}
