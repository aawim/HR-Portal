using System;
using System.Collections.Generic;

namespace HRM.Models;

public static class HelpdeskTicketStatuses
{
    public const string BotActive = "BotActive";
    public const string WaitingForAgent = "WaitingForAgent";
    public const string AgentAssigned = "AgentAssigned";
    public const string Resolved = "Resolved";
}

public static class HelpdeskSenderTypes
{
    public const string User = "User";
    public const string Bot = "Bot";
    public const string Agent = "Agent";
    public const string System = "System";
}

public sealed class HelpdeskTicket
{
    public long Id { get; set; }
    public string TicketNumber { get; set; } = "";
    public int OrganisationId { get; set; }
    public int RequesterUserId { get; set; }
    public string Subject { get; set; } = "";
    public string Category { get; set; } = "General";
    public string Status { get; set; } = HelpdeskTicketStatuses.BotActive;
    public string Priority { get; set; } = "Normal";
    public int? AssignedAgentUserId { get; set; }
    public string? EscalationReason { get; set; }
    public int BotUnresolvedTurns { get; set; }
    public int? Rating { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? EscalatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public long RequesterLastReadMessageId { get; set; }
    public long AgentLastReadMessageId { get; set; }

    public ICollection<HelpdeskMessage> Messages { get; set; } = new List<HelpdeskMessage>();
}

public sealed class HelpdeskMessage
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public string SenderType { get; set; } = HelpdeskSenderTypes.User;
    public int? SenderUserId { get; set; }
    public string SenderName { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsInternalNote { get; set; }
    public int? MatchedArticleId { get; set; }
    public decimal? Confidence { get; set; }
    public DateTime SentAtUtc { get; set; }

    public HelpdeskTicket Ticket { get; set; } = null!;
}

public static class HelpdeskScopeModes
{
    public const string Global = "Global";
    public const string SelectedOrganisations = "SelectedOrganisations";
}

public sealed class HelpdeskArticle
{
    public int Id { get; set; }
    public string Category { get; set; } = "General";
    public string Title { get; set; } = "";
    public string Keywords { get; set; } = "";
    public string Answer { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public static class HelpdeskBotResourceStatuses
{
    public const string Uploaded = "Uploaded";
    public const string Processing = "Processing";
    public const string Indexed = "Indexed";
    public const string Published = "Published";
    public const string Failed = "Failed";
    public const string Archived = "Archived";
}

public sealed class HelpdeskBotResource
{
    public int Id { get; set; }
    public int? OrganisationId { get; set; }
    public string Title { get; set; } = "";
    public string ContentType { get; set; } = "text/markdown";
    public string Status { get; set; } = HelpdeskBotResourceStatuses.Uploaded;
    public string SourceText { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string? Version { get; set; }
    public bool IsVerified { get; set; }
    public string? ProcessingError { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? IndexedAtUtc { get; set; }
    public ICollection<HelpdeskBotResourceChunk> Chunks { get; set; } = new List<HelpdeskBotResourceChunk>();
}

public sealed class HelpdeskBotResourceChunk
{
    public long Id { get; set; }
    public int ResourceId { get; set; }
    public int Sequence { get; set; }
    public string Heading { get; set; } = "";
    public string Keywords { get; set; } = "";
    public string Content { get; set; } = "";
    public HelpdeskBotResource Resource { get; set; } = null!;
}

public sealed class HelpdeskSettings
{
    public int Id { get; set; } = 1;
    public bool IsEnabled { get; set; } = true;
    public string ScopeMode { get; set; } = HelpdeskScopeModes.Global;
    public int? UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class HelpdeskOrganisationAccess
{
    public int OrganisationId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int? UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class HelpdeskAttachment
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public long MessageId { get; set; }
    public int UploadedByUserId { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSizeBytes { get; set; }
    public byte[] Content { get; set; } = [];
    public bool IsImage { get; set; }
    public DateTime UploadedAtUtc { get; set; }

    public HelpdeskTicket Ticket { get; set; } = null!;
    public HelpdeskMessage Message { get; set; } = null!;
}
