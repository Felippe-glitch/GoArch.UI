using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Repository;
using Microsoft.Extensions.Options;

namespace GoArchUI.Core.App.Common.Storage;

public class MediaLinkFactory(IOptions<StorageSettings> storageOptions, IStorageObjectRepository storageObjectRepository) : IMediaLinkFactory
{
    private readonly string _publicBaseUrl = storageOptions.Value.PublicBaseUrl;

    public MediaLinks ForKeys() => new(_publicBaseUrl);

    public async Task<MediaLinks> ForObjectsAsync(IEnumerable<Guid?> storageObjectIds, CancellationToken cancellationToken)
    {
        List<Guid> ids = (storageObjectIds ?? []).OfType<Guid>().Distinct().ToList();
        IReadOnlyList<StorageObject> objects = ids.Count == 0 ? [] : await storageObjectRepository.GetByIdsAsync(ids, cancellationToken);

        return new MediaLinks(_publicBaseUrl, objects);
    }
}
