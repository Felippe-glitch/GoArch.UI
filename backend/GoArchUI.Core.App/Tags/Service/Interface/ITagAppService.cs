using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Tags.DataTransfer.Request;
using GoArchUI.Core.App.Tags.DataTransfer.Response;

namespace GoArchUI.Core.App.Tags.Service.Interface;

public interface ITagAppService
{
    Task<TagResponse> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken);
}
