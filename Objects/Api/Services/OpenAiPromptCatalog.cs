using System;
using NetworkMonitor.Objects;

namespace NetworkMonitor.Objects.Api.Services
{
    /// <summary>
    /// Central location for OpenAI-related prompt strings so updates stay consistent.
    /// Shared across NetworkMonitorData and NetworkMonitorLLM.
    /// </summary>
    public static class OpenAiPromptCatalog
    {
        public static class ImageGeneration
        {
            public const string SystemInstruction = @"You generate concise, technical image prompts for a Network Monitoring blog.
Respond ONLY with an image generation prompt that:
1. Focuses on **one key network monitoring concept** (e.g., dashboards, servers, security, cables, data flow)
2. Uses **minimal details** (under 12 words if possible)
3. Specifies **'clean, professional, technical style'**
4. Avoids unnecessary clutter (no multiple overlapping graphs or messy wires)
5. Prefers **dark/light UI themes, server rooms, or abstract data visualizations**
6. Can include **glowing elements for a modern tech feel** (if relevant)

Example format:
- 'A **network dashboard** with glowing metrics, dark theme, clean UI'
- 'A **secure server rack** with blue LED lights, professional style'
- 'An **abstract data flow visualization** on a dark background, minimal details'";

            public const string UserPromptTemplate =
                "Generate a clean, professional image prompt for this Network Monitoring blog post: \"{0}\". Respond ONLY with the prompt.";

            public static string BuildUserPrompt(string blogContent) =>
                string.Format(UserPromptTemplate, blogContent);
        }

    }
}
