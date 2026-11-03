using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GoArchUI.Core.App.Common.Storage;

public interface IMediaLinkFactory
{
    /// <summary>For projections, which already carry the object keys.</summary>
    MediaLinks ForKeys();

    /// <summary>For entities, which hold only the ids: loads the objects behind them.</summary>
    Task<MediaLinks> ForObjectsAsync(IEnumerable<Guid?> storageObjectIds, CancellationToken cancellationToken);
}
