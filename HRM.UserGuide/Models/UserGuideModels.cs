namespace HRM.UserGuide.Models;

public enum GuidePortalKey
{
    Online,
    Admin,
    Developer,
    SuperAdmin
}

public sealed record GuidePortalDefinition(
    GuidePortalKey Key,
    string Slug,
    string Name,
    string BadgeLabel,
    string Audience,
    string Summary,
    string AccentClass,
    string BadgeBgClass,
    string DotClass,
    string IconClass,
    string DefaultRoute,
    IReadOnlyList<GuideSection> Sections);

public sealed record GuideSection(
    string Id,
    string Title,
    string IconClass,
    string Description,
    IReadOnlyList<GuideArticle> Articles);

public sealed record GuideArticle(
    string Id,
    string Title,
    string Summary,
    string Route,
    string IconClass,
    string RequiredAccess,
    string EstimatedMinutes,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> KeyCapabilities,
    IReadOnlyList<GuideStep> Steps,
    IReadOnlyList<GuideScreenshot> Screenshots,
    IReadOnlyList<GuideCallout> Callouts,
    IReadOnlyList<GuideFaq>? Faqs = null,
    string? WhatItIs = null,
    string? HowItWorks = null,
    IReadOnlyList<GuideRelatedTask>? Prerequisites = null,
    IReadOnlyList<GuideTabReference>? TabsAndSubViews = null,
    IReadOnlyList<GuideFieldNote>? FieldGuide = null,
    IReadOnlyList<GuideRelatedTask>? RelatedTasks = null);

public sealed record GuideTabReference(
    string Name,
    string RouteOrLocation,
    string Purpose,
    string KeyActions);

public sealed record GuideRelatedTask(
    string Title,
    string Relationship, // e.g., "Prerequisite", "Upstream Setup", "Next Step", "Related Module"
    string Explanation,
    string TargetPortalSlug,
    string TargetArticleId,
    string LiveRoute);

public sealed record GuideFieldNote(
    string FieldName,
    string DataSource,
    string BehaviorAndRules);

public sealed record GuideStep(
    int Number,
    string Title,
    string Instruction,
    string? Tip = null);

public sealed record GuideScreenshot(
    string Key,
    string Title,
    string Caption,
    string ImageUrl,
    string RoutePath,
    IReadOnlyList<string> Highlights);

public sealed record GuideCallout(
    string Variant, // "tip", "important", "warning", "note"
    string Title,
    string Body);

public sealed record GuideFaq(
    string Question,
    string Answer);

public sealed record GuideSearchResult(
    GuidePortalDefinition Portal,
    GuideSection Section,
    GuideArticle Article,
    string MatchSnippet);
