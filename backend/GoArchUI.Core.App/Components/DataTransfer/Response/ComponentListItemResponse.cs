using System;
using System.Collections.Generic;
using GoArchUI.Core.Domain.Components.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>A component in a listing. Carries no file contents.</summary>
public record ComponentListItemResponse
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public ComponentStatusEnum Status { get; init; }
    public string AuthorUsername { get; init; } = string.Empty;
    public string AuthorAvatarUrl { get; init; }
    /// <summary>One per variant, in the order the variants were created.</summary>
    public IReadOnlyList<CatalogRefResponse> Technologies { get; init; } = [];
    public IReadOnlyList<CatalogRefResponse> Tags { get; init; } = [];
    /// <summary>
    /// Storage key of the cover: the first image preview (lowest sort order) of the first variant
    /// that has one. Turned into a URL by the API, which knows the bucket's public address.
    /// </summary>
    public string CoverObjectKey { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
}
