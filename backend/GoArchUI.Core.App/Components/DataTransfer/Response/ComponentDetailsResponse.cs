using System;
using System.Collections.Generic;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>The public page of a component.</summary>
public record ComponentDetailsResponse
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; }
    public string License { get; init; } = string.Empty;
    public string AuthorUsername { get; init; } = string.Empty;
    public string AuthorDisplayName { get; init; } = string.Empty;
    public string AuthorAvatarUrl { get; init; }
    public IReadOnlyList<CatalogRefResponse> Tags { get; init; } = [];
    /// <summary>In the order the variants were created.</summary>
    public IReadOnlyList<ComponentVariantDetailsResponse> Variants { get; init; } = [];
    public DateTime UpdatedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
}
