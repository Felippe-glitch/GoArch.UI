using System;
using System.Collections.Generic;
using System.Linq;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using Mapster;
using MapsterMapper;

namespace GoArchUI.Core.App.Common.Storage;

/// <summary>
/// Turns storage keys into public URLs while Mapster maps a response. Profiles read it through
/// <see cref="Current"/>, so they stay static while the base URL comes from configuration; a response
/// carrying media must be mapped with <see cref="Map{TSource, TDestination}"/>, or the mapping throws.
/// </summary>
public sealed class MediaLinks
{
    private const string ParameterName = nameof(MediaLinks);

    private readonly string _publicBaseUrl;
    private readonly Dictionary<Guid, StorageObject> _objects;

    public MediaLinks(string publicBaseUrl, IEnumerable<StorageObject> objects = null)
    {
        _publicBaseUrl = (publicBaseUrl ?? string.Empty).TrimEnd('/');
        _objects = (objects ?? []).ToDictionary(o => o.Id);
    }

    public static MediaLinks Current
        => MapContext.Current?.Parameters.TryGetValue(ParameterName, out object links) == true
            ? (MediaLinks)links
            : throw new InvalidOperationException($"Responses with media must be mapped through {nameof(MediaLinks)}.{nameof(Map)}.");

    public string UrlFor(string objectKey) => objectKey is null ? null : $"{_publicBaseUrl}/{objectKey}";

    /// <summary>Null for embeds (no stored object) and for objects not handed to the constructor.</summary>
    public string UrlFor(Guid? storageObjectId) => Find(storageObjectId) is { } storageObject ? UrlFor(storageObject.ObjectKey) : null;

    public string ContentTypeOf(Guid? storageObjectId) => Find(storageObjectId)?.ContentType;

    public TDestination Map<TSource, TDestination>(IMapper mapper, TSource source)
        => mapper.From(source).AddParameters(ParameterName, this).AdaptToType<TDestination>();

    private StorageObject Find(Guid? storageObjectId)
        => storageObjectId is Guid id ? _objects.GetValueOrDefault(id) : null;
}
