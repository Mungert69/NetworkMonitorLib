using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using NetworkMonitor.Objects.ServiceMessage;

namespace NetworkMonitor.Objects;

public static class BlogIntents
{
    public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "how-to",
        "comparison",
        "troubleshooting",
        "explainer",
        "evidence"
    };
}

public sealed class BlogBrief
{
    [JsonPropertyName("brief_id")]
    public string BriefId { get; set; } = "";
    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";
    [JsonPropertyName("published_at")]
    public string PublishedAt { get; set; } = "";
    [JsonPropertyName("last_verified")]
    public string LastVerified { get; set; } = "";
    [JsonPropertyName("target_query")]
    public string TargetQuery { get; set; } = "";
    [JsonPropertyName("intent")]
    public string Intent { get; set; } = "";
    [JsonPropertyName("topic_key")]
    public string TopicKey { get; set; } = "";
    [JsonPropertyName("working_title")]
    public string WorkingTitle { get; set; } = "";
    [JsonPropertyName("reader_job")]
    public string ReaderJob { get; set; } = "";
    [JsonPropertyName("cluster")]
    public string Cluster { get; set; } = "";
    [JsonPropertyName("must_cover")]
    public List<string> MustCover { get; set; } = new();
    [JsonPropertyName("must_not_claim")]
    public List<string> MustNotClaim { get; set; } = new();
    [JsonPropertyName("internal_notes")]
    public string InternalNotes { get; set; } = "";
    [JsonPropertyName("author")]
    public string Author { get; set; } = "Mahadeva";
    [JsonPropertyName("requested_by")]
    public string RequestedBy { get; set; } = "Owner";
}

public sealed class ContentCandidate
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Summary { get; set; } = "";
    public double Score { get; set; }
    public double LexicalScore { get; set; }
    public List<string> MatchReasons { get; set; } = new();
    public List<string> RelatedIds { get; set; } = new();
    public string Section { get; set; } = "";
    public string ChunkText { get; set; } = "";
    public int CharsIncluded { get; set; }
    public int CharsTotal { get; set; }
    public bool Truncated { get; set; }
}

public enum CoverageVerdict
{
    New,
    Adjacent,
    Owned
}

public sealed class CoveragePreflightResult
{
    public CoverageVerdict Verdict { get; set; } = CoverageVerdict.New;
    public string Summary { get; set; } = "";
    public List<string> Reasons { get; set; } = new();
    public List<ContentCandidate> Candidates { get; set; } = new();
    public double TopScore { get; set; }
    public double TopLexicalScore { get; set; }
}

public sealed class BlogGuidelineDocument
{
    public string FileName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
}

public sealed class BlogResearchPacket
{
    public BlogBrief Brief { get; set; } = new();
    public CoveragePreflightResult Preflight { get; set; } = new();
    public List<ContentCandidate> RelatedCandidates { get; set; } = new();
    public List<ContentCandidate> DoNotDuplicate { get; set; } = new();
    public List<ContentCandidate> Evidence { get; set; } = new();
    public List<BlogGuidelineDocument> Guidelines { get; set; } = new();
    public int EvidenceMaxCharsPerItem { get; set; }
    public int EvidenceTotalChars { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BlogAuthoringFaq
{
    [JsonPropertyName("question")]
    public string Question { get; set; } = "";
    [JsonPropertyName("answer")]
    public string Answer { get; set; } = "";
    [JsonPropertyName("anchor")]
    public string Anchor { get; set; } = "#common-questions";
}

public sealed class BlogAuthoringRelated
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";
}

public sealed class BlogAuthoringSource
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";
    [JsonPropertyName("url")]
    public string Url { get; set; } = "";
    [JsonPropertyName("publisher")]
    public string Publisher { get; set; } = "";
    [JsonPropertyName("date")]
    public string Date { get; set; } = "";
}

public sealed class BlogDraftDocument
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
    [JsonPropertyName("type")]
    public string Type { get; set; } = "blog";
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";
    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";
    [JsonPropertyName("url")]
    public string Url { get; set; } = "";
    [JsonPropertyName("summary")]
    public string Summary { get; set; } = "";
    [JsonPropertyName("body_format")]
    public string BodyFormat { get; set; } = "markdown";
    [JsonPropertyName("target_query")]
    public string TargetQuery { get; set; } = "";
    [JsonPropertyName("topic_key")]
    public string TopicKey { get; set; } = "";
    [JsonPropertyName("intent")]
    public string Intent { get; set; } = "";
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
    [JsonPropertyName("categories")]
    public List<string> Categories { get; set; } = new();
    [JsonPropertyName("faq")]
    public List<BlogAuthoringFaq> Faq { get; set; } = new();
    [JsonPropertyName("related")]
    public List<BlogAuthoringRelated> Related { get; set; } = new();
    [JsonPropertyName("sources")]
    public List<BlogAuthoringSource> Sources { get; set; } = new();
    [JsonPropertyName("author")]
    public string Author { get; set; } = "Mahadeva";
    [JsonPropertyName("published_at")]
    public string PublishedAt { get; set; } = "";
    [JsonPropertyName("last_verified")]
    public string LastVerified { get; set; } = "";
    [JsonPropertyName("tested_with")]
    public string TestedWith { get; set; } = "";
    [JsonPropertyName("status")]
    public string Status { get; set; } = "draft";
    [JsonPropertyName("image")]
    public string Image { get; set; } = "";
    [JsonPropertyName("platforms")]
    public List<string> Platforms { get; set; } = new();
    [JsonPropertyName("body")]
    public string Body { get; set; } = "";
}

public sealed class BlogAuthoringResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string Status { get; set; } = "blocked";
    public BlogDraftDocument? Draft { get; set; }
    public BlogReviewRecord? Review { get; set; }
    public string DraftPath { get; set; } = "";
    public string ReviewPath { get; set; } = "";
    public CoveragePreflightResult? Preflight { get; set; }
}

public sealed class BlogGateResult
{
    public string Status { get; set; } = "pass";
    public bool Passed { get; set; } = true;
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<ContentCandidate> Matches { get; set; } = new();
}

public sealed class BlogReviewRecord
{
    public string BriefId { get; set; } = "";
    public string Slug { get; set; } = "";
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public CoveragePreflightResult Preflight { get; set; } = new();
    public BlogGateResult QualityGate { get; set; } = new();
    public BlogGateResult DuplicateGate { get; set; } = new();
    public List<string> RelatedIds { get; set; } = new();
    public bool RequiresHumanReview { get; set; } = true;
    public string ApprovalStatus { get; set; } = "pending_review";
    public int RepairAttemptsUsed { get; set; }
    public List<BlogRepairAttempt> RepairAttempts { get; set; } = new();
    public int EvidenceMaxCharsPerItem { get; set; }
    public int EvidenceTotalChars { get; set; }
    public List<BlogEvidenceUsage> EvidenceUsage { get; set; } = new();
}

public sealed class BlogEvidenceUsage
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public int IncludedChars { get; set; }
    public int TotalChars { get; set; }
    public bool Truncated { get; set; }
    public int OmittedChars => Math.Max(0, TotalChars - IncludedChars);
}

public sealed class BlogRepairAttempt
{
    public int Attempt { get; set; }
    public List<string> Errors { get; set; } = new();
    public bool Repaired { get; set; }
    public string Message { get; set; } = "";
}

public sealed class BlogAuthoringOptions
{
    public string ContentRoot { get; set; } = "";
    public string ContentIndexPath { get; set; } = "";
    public string StateRoot { get; set; } = "";
    public string GuidelinesPath { get; set; } = "";
    public double OwnedSemanticThreshold { get; set; } = 0.90;
    public double AdjacentSemanticThreshold { get; set; } = 0.72;
    public double DuplicateBlockSemanticThreshold { get; set; } = 0.88;
    public double DuplicateReviewSemanticThreshold { get; set; } = 0.72;
    public double DuplicateShingleThreshold { get; set; } = 0.35;
    public double ReviewShingleThreshold { get; set; } = 0.20;
    public int PreflightCandidateCount { get; set; } = 10;
    public int RelatedCandidateCount { get; set; } = 8;
    public int EvidenceMaxCharsPerItem { get; set; } = 20000;
    public int EvidenceTotalChars { get; set; } = 80000;
    public int MaxRepairAttempts { get; set; } = 2;
    public bool ImageGenerationEnabled { get; set; }
    public string BlogImageRoot { get; set; } = "";
    public string ImageUrlPrefix { get; set; } = "/blogpics/apipicgen";
    public string ImageGenerationServiceId { get; set; } = "blogmonitor";
    public int ImageGenerationTimeoutSeconds { get; set; } = 180;
}

public static class BlogAuthoringOperations
{
    public const string Preflight = "preflight";
    public const string Draft = "draft";
    public const string Check = "check";
    public const string Approve = "approve";
}

public static class BlogAuthoringSearchOperations
{
    public const string Search = "search";
    public const string Snapshot = "snapshot";
}

/// <summary>
/// Dedicated RabbitMQ contract between blog authoring (Data) and Search.
/// This path is intentionally separate from QueryIndexRequest so existing
/// Search consumers and response shapes remain unchanged.
/// </summary>
public sealed class BlogAuthoringSearchRequest : IBackendSignedMessage
{
    public string Operation { get; set; } = BlogAuthoringSearchOperations.Search;
    public string QueryText { get; set; } = "";
    public int TopK { get; set; } = 10;
    public string ContentType { get; set; } = "";
    public string MessageID { get; set; } = "";
    public string AppID { get; set; } = "data";
    public string ResponseExchange { get; set; } = "blogAuthoringSearchResult";
    public string RoutingKey { get; set; } = "";
    public string BackendSignature { get; set; } = "";
}

public sealed class BlogAuthoringSearchHit
{
    public string Id { get; set; } = "";
    public string DocId { get; set; } = "";
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Section { get; set; } = "";
    public string ChunkText { get; set; } = "";
    public double Score { get; set; }
    public List<string> RelatedIds { get; set; } = new();
}

public sealed class BlogAuthoringContentRecord
{
    public string Id { get; set; } = "";
    public string DocId { get; set; } = "";
    public string RecordType { get; set; } = "";
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Url { get; set; } = "";
    public string Section { get; set; } = "";
    public string Anchor { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Body { get; set; } = "";
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public string PublishedAt { get; set; } = "";
    public string LastVerified { get; set; } = "";
    public List<string> Tags { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public List<string> RelatedIds { get; set; } = new();
}

public sealed class BlogAuthoringSearchResult : IBackendSignedMessage
{
    public string MessageID { get; set; } = "";
    public string AppID { get; set; } = "data";
    public string Operation { get; set; } = "";
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public List<BlogAuthoringSearchHit> Results { get; set; } = new();
    public List<BlogAuthoringContentRecord> Records { get; set; } = new();
    public string BackendSignature { get; set; } = "";
}

/// <summary>
/// Signed RabbitMQ request for blog authoring operations. Published by an
/// admin/editor trigger to the Data service; the Data service returns a
/// signed BlogAuthoringReply on ResponseExchange.
/// </summary>
public sealed class BlogAuthoringRequest : IBackendSignedMessage
{
    public string Operation { get; set; } = "";
    public BlogBrief? Brief { get; set; }
    public BlogDraftDocument? Draft { get; set; }
    public string Slug { get; set; } = "";
    public bool OverrideOwned { get; set; }
    public string OverrideReason { get; set; } = "";
    public bool OverwriteExisting { get; set; }
    public int EvidenceMaxCharsPerItem { get; set; }
    public int EvidenceTotalChars { get; set; }
    public string MessageID { get; set; } = "";
    public string AppID { get; set; } = "admin";
    public string ResponseExchange { get; set; } = "blogAuthoringResult";
    public string BackendSignature { get; set; } = "";
}

/// <summary>
/// Signed RabbitMQ reply from the blog authoring contract. The payload is a
/// thin transport envelope around the authoring result/review evidence.
/// </summary>
public sealed class BlogAuthoringReply : IBackendSignedMessage
{
    public string MessageID { get; set; } = "";
    public bool Success { get; set; }
    public string Status { get; set; } = "";
    public string Message { get; set; } = "";
    public CoveragePreflightResult? Preflight { get; set; }
    public BlogReviewRecord? Review { get; set; }
    public BlogDraftDocument? Draft { get; set; }
    public string DraftPath { get; set; } = "";
    public string ReviewPath { get; set; } = "";
    public string BackendSignature { get; set; } = "";
}
