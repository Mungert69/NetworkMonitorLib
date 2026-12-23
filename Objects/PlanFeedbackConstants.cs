namespace NetworkMonitor.Objects
{
    /// <summary>
    /// Central user-facing wording for account limits, permissions and history.
    /// Each entry keeps the previous wording in a comment so the old message can
    /// be restored quickly if needed.
    /// </summary>
    public static class PlanFeedbackConstants
    {
        /// <summary>
        /// Prefix used by retention-limited history status messages so the data
        /// layer can recognise them without depending on the full wording.
        /// </summary>
        public const string RetentionLimitedStatusMarker = "Response data older than";

        // Processor capability guidance messages. These keep the system-agent
        // restrictions data-driven (DisabledCommands/DisabledEndPointTypes) and
        // guide users to their own agent when shared agents cannot run a tool.
        public const string AgentLocationRequired = "Error : You must set agent_location";
        // Original: $" Error : There is no agent with agent_location {agentLocation} . You need to check what agents you have available before trying again."
        public const string AgentNotFoundForLocation =
            "Error : There is no agent with agent_location {0} . You need to check what agents you have available before trying again.";
        // Original: $" Error : You do not own this agent. Consider installing your own agent. Follow the instructions at {AppConstants.FrontendUrl}/download to download and install your own agent."
        public const string AgentNotOwned =
            "Error : You do not own this agent. Consider installing your own agent. Follow the instructions at {0}/download to download and install your own agent.";
        // Original: $" Error : The agent is not enabled. If you are unabled to re-enable the agent consider installing a new agent. Follow the instructions at {AppConstants.FrontendUrl}/download to download and install your own agent."
        public const string AgentNotEnabled =
            "Error : The agent is not enabled. If you are unable to re-enable the agent consider installing a new agent. Follow the instructions at {0}/download to download and install your own agent.";
        // Original: $" Error : The agent is over max load. Consider installing a new agent to share the load. Follow the instructions at {AppConstants.FrontendUrl}/download to download and install your own agent."
        public const string AgentOverMaxLoad =
            "Error : The agent is over max load. Consider installing a new agent to share the load. Follow the instructions at {0}/download to download and install your own agent.";
        // Original: $" Error : The agent is a system agent and is not avaiable for this command. Consider installing your own agent. Follow the instructions at {AppConstants.FrontendUrl}/download to download and install your own agent."
        public const string SystemAgentUnavailableForCommand =
            "Error : The agent is a system agent and is not available for this command. Consider installing your own agent. Follow the instructions at {0}/download to download and install your own agent.";
        // Original: $" Error : The agent is unabled to run the {command} command. Consider installing your own agent with the {command} command enabled. Follow the instructions at {AppConstants.FrontendUrl}/download to download and install your own agent."
        public const string AgentCannotRunCommand =
            "Error : The agent is unable to run the {0} command. Consider installing your own agent with the {0} command enabled. Follow the instructions at {1}/download to download and install your own agent.";
        // Original: $"Nether the requested agent {agentLocation} or any other agents are available to run {config.CommandName}"
        // Previous: "Error : No accessible agent can run {0}. This capability requires your own authorized agent. Install or authorize your own agent from {1}/download, select its agent_location, and try again."
        public const string NoAccessibleAgentForCommand =
            "Error : No active agent can run {0}. This capability requires your own authorized agent. Start or reconnect your agent, or install/authorize your own agent from {1}/download, select its agent_location, and try again.";
        // Previous: "Error - Failed to add Host - No active agent can run endpoint type {0}. Select your own agent with agent_location, or start/reconnect/install your own agent from {1}/download."
        // Previous: "Error - Failed to add Host - No system agent can run endpoint type {0}. Select your own agent with agent_location, or install/authorize your own agent from {1}/download."
        // Original: $" Error - Failed to add Host - All Processors are busy. Please contact support support@{AppConstants.AppDomain}"
        public const string NoProcessorForEndpoint =
            "Error - Failed to add Host - No available agent can run endpoint type {0}. Select a capable agent with agent_location, or install/authorize your own agent from {1}/download.";
        // Previous: literal in CmdFunctionHandler validate: " Warning : agent {agentLocation} could not run command {config.CommandName} so the agent location was swapped to {newAgentLocation} which can. "
        public const string AgentLocationSwapped =
            " Warning : agent {0} could not run command {1} so the agent location was swapped to {2} which can. ";
        public const string AgentOfflineForLocation =
            "Error : Agent \"{0}\" was last seen {1} and appears offline. Start or reconnect it, or select another active agent.";
        public const string AgentOfflineForAgentId =
            "Error - Agent ID {0} was last seen {1} and appears offline. Start or reconnect it, or select another active agent.";
        public const string AgentNeverSeen =
            "Error : Agent \"{0}\" has no recorded activity and appears offline. Start or reconnect it, or select another active agent.";
        public const string AgentNeverSeenById =
            "Error - Agent ID {0} has no recorded activity and appears offline. Start or reconnect it, or select another active agent.";
        // Original: $"Error - End Point Type {monitorIP.EndPointType} is not available to Agent ID {monitorIP.AppID} . Try a different Agent ID or a different End Point Type"
        public const string EndpointNotAvailableForAgentId =
            "Error - End Point Type {0} is not available to Agent ID {1}. Select an agent that supports {0}, or install/authorize your own agent from {2}/download.";
        // Original: $"Error - End Point Type {monitorIP.EndPointType} is not available to Agent Location {monitorIP.AgentLocation} . Try a different Agent Location or a different End Point Type"
        public const string EndpointNotAvailableForAgentLocation =
            "Error - End Point Type {0} is not available to Agent Location {1}. Select an agent location that supports {0}, or install/authorize your own agent from {2}/download.";

        // Original: "Error : User " + userInfo.Name + " has reached the host limit of " + userInfo.HostLimit + " . Upgrade your subscription for only $1 a month to monitor up to 100 hosts."
        public const string HostLimitReachedForUser =
            "Error : User {0} has reached the host limit of {1} . You can remove or hide hosts to stay within the limit.";

        // Original: "Error - User " + userInfo.Name + " has reached the host limit of " + hostLimit + " . You can either remove, hide hosts or upgrade your subscription to monitor more host."
        public const string HostLimitReachedForUserAddHost =
            "Error - User {0} has reached the host limit of {1} . You can remove or hide hosts to stay within the limit.";

        // Original: "Error - You are not logged and there is a host limit of " + hostLimit + " per email address. You can use a different email address. You can either remove or hide hosts, or login to monitor more hosts for free."
        public const string HostLimitReachedForDefaultUser =
            "Error - You are not logged in and there is a host limit of {0} per email address. You can use a different email address, or login to monitor more hosts.";

        // Original: $"User is null in CheckUserFuncPermissions. Contact support with details of this error"
        public const string UserNullPermissionCheck =
            "User is null in CheckUserFuncPermissions. Contact support with details of this error";

        // Original: $"There is no `{funcName}` function. You are trying to call a non existent function"
        public const string FunctionNotFound =
            "There is no `{0}` function. You are trying to call a non existent function";

        // Original: $"  Ask the user to login. Visit [Quantum Network Monitor]({AppConstants.FrontendUrl}/Dashboard/#assistant=open&openInNewTab)and click login top right. They will gain access to this function along with many other benefits."
        public const string LoginRequiredForAvailableFunction =
            " Ask the user to login. Visit [Quantum Network Monitor]({0}/Dashboard/#assistant=open&openInNewTab) and click login top right. They will gain access to this function.";

        // Original: $" If they wish to use this advanced feature they will need to [Login]({AppConstants.FrontendUrl}/Dashboard/#assistant=open&openInNewTab)and upgrade to the {lowestAccountType} plan. Upgrade your subscription to enjoy access to this function and many more benefits, Visit [Subscription](https://{frontendUrl}/subscription#openInNewTab))for details"
        public const string AdvancedFeatureLoginMessage =
            " If they wish to use this feature they will need to [Login]({0}/Dashboard/#assistant=open&openInNewTab) with an account that has access to it.";

        // Original: $" Error : could not find an account type or plan that has access to the functon {funcName}"
        public const string FunctionNotInAnyPlan =
            " Error : could not find an account type with access to the function {0}";

        // Original: $"For secuitry reasons users that are not logged in do not have access to `{funcName}` . {extraMessage}"
        public const string NotLoggedInFunctionMessage =
            "For security reasons users that are not logged in do not have access to `{0}` . {1}";

        // Original: $"User does not have access to the `{funcName}` function. Explain to the user they can upgrade their subscription to access this function and many more benefits. Visit [Subscription](https://{frontendUrl}/subscription#openInNewTab) for details."
        public const string FunctionAccessDeniedMessage =
            "User does not have access to the `{0}` function on their current account.";

        // Original: $"User has access to the `{funcName}` function"
        public const string FunctionAccessGrantedMessage =
            "User has access to the `{0}` function";

        // Original: $"This version of Network Monitor is limited to viewing data no older than {duration} . Upgrade your {user.AccountType} plan to view this data. Either install the Auth Network Monitor Plugin, login and upgrade your subscription or visit {AppConstants.FrontendUrl}/subscription, login and upgrade your subscription. You will then be able to view this data. Make sure to login with the same email address you have used to add hosts in this plugin. "
        public const string RetentionLimitedDefaultUser =
            "Response data older than {0} is not retained. Sign in with the same email address used to add these hosts to view your retained history.";

        // Original: $"Your subscription plan limits you viewing data no older than {duration}. Upgrade your {AccountType} plan to view this data. Call the api endpoint GetProductsAuth to get details of upgrade options. "
        public const string RetentionLimitedSignedInUser =
            "Response data older than {0} is not retained. Older history has been summarized to save space.";

        // Original: " Visit this subscription link to subcribe to this plan. {AppConstants.FrontendUrl}/subscription. First create an account by clicking Login. When you are logged in click your profile icon and then view subscription or revisit the subscription link {AppConstants.FrontendUrl}/subscription. Choose your subscription and follow instructions on stripe payment portal. When payment is complete you can return to chat gpt and install Auth Network Monitor to take advantage of your new subscription. Alternatively use the Quantum Network Monitor website to manage your hosts. Make sure to use the same email you have used in this plugin (Able Network Monitor) so any hosts you have added will be transfered to your Upgraded Account. Also make sure you disable this plugin (Able Network Monitor) if you install Auth Network Monitor."
        public const string NoPaidPlansProductInstructions =
            " There are no paid plans. All accounts use the Free plan. Visit the dashboard to manage your hosts.";

        // Original: " Follow the subscribe instrustions to subscribe to a plan. "
        public const string NoPaidPlansResultMessage =
            " There are no paid plans to subscribe to; all accounts use the Free plan.";

        // Original: $" You are currently subscribed to a {user.AccountType} plan. Follow the subscribe instructions to subscribe to a different plan."
        public const string CurrentAccountPlanMessage =
            " You are currently on the {0} plan.";

        // Original: $"The user logged in at {currentTime} with email {serviceObj.UserInfo.Email}. Users account type is {serviceObj.UserInfo.AccountType}. They have {serviceObj.UserInfo.TokensUsed} available tokens. Remind the user that upgrading accounts gives more tokens and access to more functions. See {AppConstants.FrontendUrl}/subscription for details."
        public const string LlmLoggedInUserInfo =
            "The user logged in at {0} with email {1}. Their account type is {2}. They have {3} available tokens.";

        // Original: "   - Guide users on upgrading their accounts for additional features.  "
        public const string LlmAccountManagementLine =
            "   - Help users understand their account settings and usage.  ";

        // Original: "If you need help with any of these tasks, just let me know! You can also visit {AppConstants.FrontendUrl}/subscription to upgrade your account and unlock more features."
        public const string LlmAssistantFooter =
            "If you need help with any of these tasks, just let me know!";

        // Original: $"Hello! Your free plan has temporarily paused monitoring on these hosts due to inactivity: {emailObj.ExtraMessage}. This helps us manage resources for active users.To keep your services running smoothly, please log in as soon as possible and reactivate monitoring. Consistent monitoring is important for security and customer satisfaction! <br></br><br></br>Instructions for re-enabling hosts:<br></br>Click Reactivate My Hosts below. This will take you to the Quantum Network Monitor Dashboard.<br></br>On the Quantum Network Monitor Dashboard Click the Login button, make sure to use this email address when logging in. You can login with Google, LinkedIn or create an email account<br></br>After you login you will see a list of your hosts {emailObj.ExtraMessage}. Tick enabled for all the hosts you want to enable<br></br>Click the save icon. Your hosts are now re-enabled. Your full alerting service is again active and you can rest assured your customers will always be served."
        public const string InactivityPausedEmailContent =
            "Hello! Monitoring has been temporarily paused on these hosts due to inactivity: {0}. This helps us manage resources for active users. To keep your services running smoothly, please log in as soon as possible and reactivate monitoring. Consistent monitoring is important for security and customer satisfaction! <br></br><br></br>Instructions for re-enabling hosts:<br></br>Click Reactivate My Hosts below. This will take you to the Quantum Network Monitor Dashboard.<br></br>On the Quantum Network Monitor Dashboard Click the Login button, make sure to use this email address when logging in. You can login with Google, LinkedIn or create an email account<br></br>After you login you will see a list of your hosts {0}. Tick enabled for all the hosts you want to enable<br></br>Click the save icon. Your hosts are now re-enabled. Your full alerting service is again active and you can rest assured your customers will always be served.<br></br><br></br>You can also keep monitoring automatically by setting up the Quantum Network Monitor Agent on your own device: {1}";
    }
}
