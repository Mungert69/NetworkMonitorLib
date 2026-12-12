using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using NetworkMonitor.Objects.ServiceMessage;

namespace NetworkMonitor.Objects;

public class BlogPostInput
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("focus")] public string Focus { get; set; } = "";
    [JsonPropertyName("cluster")] public string Cluster { get; set; } = "";
    [JsonPropertyName("source_markdown")] public string? SourceMarkdown { get; set; }
    [JsonPropertyName("date")] public DateTime? Date { get; set; }
    [JsonPropertyName("categories")] public List<string> Categories { get; set; } = new();
}

public class BlogPostLink
{
    [JsonPropertyName("url")] public string Url { get; set; } = "";
    [JsonPropertyName("anchor")] public string Anchor { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
}

public class BlogPostCta
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("url")] public string Url { get; set; } = "";
}

public class BlogPostDraft
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "review";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("date")] public string Date { get; set; } = "";
    [JsonPropertyName("lastmod")] public string Lastmod { get; set; } = "";
    [JsonPropertyName("author")] public string Author { get; set; } = "Mahadeva";
    [JsonPropertyName("image")] public string Image { get; set; } = "";
    [JsonPropertyName("categories")] public List<string> Categories { get; set; } = new();
    [JsonPropertyName("questions")] public List<string> Questions { get; set; } = new();
    [JsonPropertyName("answers")] public List<string> Answers { get; set; } = new();
    [JsonPropertyName("markdown")] public string Markdown { get; set; } = "";
    [JsonPropertyName("links_added")] public List<BlogPostLink> LinksAdded { get; set; } = new();
    [JsonPropertyName("cta")] public BlogPostCta? Cta { get; set; }
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
}

public class BlogPostValidationResult
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "review";
    [JsonPropertyName("errors")] public List<string> Errors { get; set; } = new();
    [JsonPropertyName("warnings")] public List<string> Warnings { get; set; } = new();
}

public sealed class BlogProcessRequest : IBackendSignedMessage
{
    [JsonPropertyName("post_id")] public int PostId { get; set; }
    [JsonPropertyName("mode")] public string Mode { get; set; } = "generate";
    [JsonPropertyName("approved_by")] public string ApprovedBy { get; set; } = "";
    [JsonPropertyName("backend_signature")] public string BackendSignature { get; set; } = string.Empty;
}
