using System;
using System.Collections.Generic;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;
using GoArchUI.Core.Domain.Components.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>The author's view of a component: the whole aggregate, file contents included, for editing.</summary>
public record ComponentResponse
{
    public Guid Id { get; init; }
    public Guid AuthorId { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; }
    public string License { get; init; } = string.Empty;
    public ComponentStatusEnum Status { get; init; }
    /// <summary>Why the last review rejected it.</summary>
    public string ReviewNote { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
    public IReadOnlyList<ComponentVariantResponse> Variants { get; init; } = [];
    public IReadOnlyList<Guid> TagIds { get; init; } = [];
}
