using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

public interface IUserGuideCatalog
{
    IReadOnlyList<GuidePortalDefinition> Portals { get; }
    GuidePortalDefinition GetPortal(GuidePortalKey key);
    GuidePortalDefinition GetPortalBySlug(string? slug);
    (GuidePortalDefinition Portal, GuideSection Section, GuideArticle Article)? FindArticle(string? portalSlug, string? articleId);
    IReadOnlyList<GuideSearchResult> Search(string query, GuidePortalKey? restrictToPortal = null);
    IReadOnlyList<GuideScreenshot> GetAllScreenshots(GuidePortalKey? portal = null);
    int TotalArticleCount { get; }
    int TotalTabCount { get; }
    int TotalScreenshotCount { get; }
}

public sealed class UserGuideCatalog : IUserGuideCatalog
{
    private readonly IReadOnlyList<GuidePortalDefinition> _portals;

    public UserGuideCatalog()
    {
        _portals =
        [
            OnlineGuideContent.Build(),
            AdminGuideContent.Build(),
            DeveloperGuideContent.Build(),
            SuperAdminGuideContent.Build()
        ];
    }

    public IReadOnlyList<GuidePortalDefinition> Portals => _portals;

    public int TotalArticleCount => _portals.Sum(p => p.Sections.Sum(s => s.Articles.Count));

    public int TotalTabCount => _portals.Sum(p => p.Sections.Sum(s => s.Articles.Sum(a => a.TabsAndSubViews?.Count ?? 0)));

    public int TotalScreenshotCount => _portals.Sum(p => p.Sections.Sum(s => s.Articles.Sum(a => a.Screenshots.Count)));

    public GuidePortalDefinition GetPortal(GuidePortalKey key) =>
        _portals.First(p => p.Key == key);

    public GuidePortalDefinition GetPortalBySlug(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return _portals[0];

        var normalized = slug.Trim().ToLowerInvariant();
        return normalized switch
        {
            "online" or "employee" or "self" => GetPortal(GuidePortalKey.Online),
            "admin" or "hr" => GetPortal(GuidePortalKey.Admin),
            "dev" or "developer" => GetPortal(GuidePortalKey.Developer),
            "superadmin" or "super" or "platform" => GetPortal(GuidePortalKey.SuperAdmin),
            _ => _portals[0]
        };
    }

    public (GuidePortalDefinition Portal, GuideSection Section, GuideArticle Article)? FindArticle(string? portalSlug, string? articleId)
    {
        if (string.IsNullOrWhiteSpace(articleId))
            return null;

        var id = articleId.Trim();
        IEnumerable<GuidePortalDefinition> scope = string.IsNullOrWhiteSpace(portalSlug)
            ? _portals
            : [GetPortalBySlug(portalSlug), .. _portals.Where(p => !p.Slug.Equals(portalSlug, StringComparison.OrdinalIgnoreCase))];

        foreach (var portal in scope)
        {
            foreach (var section in portal.Sections)
            {
                var article = section.Articles.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (article is not null)
                    return (portal, section, article);
            }
        }

        return null;
    }

    public IReadOnlyList<GuideSearchResult> Search(string query, GuidePortalKey? restrictToPortal = null)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0)
            return [];

        var results = new List<(int Score, GuideSearchResult Result)>();
        var portals = restrictToPortal.HasValue
            ? _portals.Where(p => p.Key == restrictToPortal.Value)
            : _portals;

        foreach (var portal in portals)
        {
            foreach (var section in portal.Sections)
            {
                foreach (var article in section.Articles)
                {
                    var score = 0;
                    string? snippet = null;

                    foreach (var term in terms)
                    {
                        if (article.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 12;
                            snippet ??= article.Summary;
                        }
                        if (article.Tags.Any(t => t.Contains(term, StringComparison.OrdinalIgnoreCase)))
                        {
                            score += 8;
                            snippet ??= article.Summary;
                        }
                        if (article.Route.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 7;
                            snippet ??= $"Route: {article.Route}";
                        }
                        if (article.TabsAndSubViews is not null)
                        {
                            var tab = article.TabsAndSubViews.FirstOrDefault(t =>
                                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                t.Purpose.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                t.RouteOrLocation.Contains(term, StringComparison.OrdinalIgnoreCase));
                            if (tab is not null)
                            {
                                score += 7;
                                snippet ??= $"Tab/View: {tab.Name} ({tab.RouteOrLocation}) — {tab.Purpose}";
                            }
                        }
                        if (article.FieldGuide is not null)
                        {
                            var field = article.FieldGuide.FirstOrDefault(f =>
                                f.FieldName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                f.DataSource.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                f.BehaviorAndRules.Contains(term, StringComparison.OrdinalIgnoreCase));
                            if (field is not null)
                            {
                                score += 6;
                                snippet ??= $"Field: {field.FieldName} — {field.DataSource}";
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(article.WhatItIs) &&
                            article.WhatItIs.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 5;
                            snippet ??= article.WhatItIs;
                        }
                        if (!string.IsNullOrWhiteSpace(article.HowItWorks) &&
                            article.HowItWorks.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 5;
                            snippet ??= article.HowItWorks;
                        }
                        if (article.Summary.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 5;
                            snippet ??= article.Summary;
                        }
                        var matchingStep = article.Steps.FirstOrDefault(s =>
                            s.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                            s.Instruction.Contains(term, StringComparison.OrdinalIgnoreCase));
                        if (matchingStep is not null)
                        {
                            score += 4;
                            snippet ??= $"Step {matchingStep.Number}: {matchingStep.Title} — {matchingStep.Instruction}";
                        }
                        if (article.Prerequisites is not null)
                        {
                            var prereq = article.Prerequisites.FirstOrDefault(p =>
                                p.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                p.Explanation.Contains(term, StringComparison.OrdinalIgnoreCase));
                            if (prereq is not null)
                            {
                                score += 4;
                                snippet ??= $"Prerequisite: {prereq.Title} — {prereq.Explanation}";
                            }
                        }
                    }

                    if (score > 0)
                    {
                        results.Add((score, new GuideSearchResult(portal, section, article, snippet ?? article.Summary)));
                    }
                }
            }
        }

        return results
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Result.Portal.Key)
            .Select(r => r.Result)
            .ToList();
    }

    public IReadOnlyList<GuideScreenshot> GetAllScreenshots(GuidePortalKey? portal = null)
    {
        var portals = portal.HasValue ? _portals.Where(p => p.Key == portal.Value) : _portals;
        return portals
            .SelectMany(p => p.Sections)
            .SelectMany(s => s.Articles)
            .SelectMany(a => a.Screenshots)
            .ToList();
    }
}
