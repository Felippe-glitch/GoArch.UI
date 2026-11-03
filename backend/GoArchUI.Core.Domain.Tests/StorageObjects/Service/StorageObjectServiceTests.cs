using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;
using GoArchUI.Core.Domain.StorageObjects.Repository;
using GoArchUI.Core.Domain.StorageObjects.Service;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.StorageObjects.Service;

public class StorageObjectServiceTests
{
    private static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UploaderId = Guid.CreateVersion7();

    private readonly IStorageObjectRepository _repository = Substitute.For<IStorageObjectRepository>();
    private readonly StorageObjectService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public StorageObjectServiceTests()
    {
        _repository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<StorageObject>(null!));

        _service = new StorageObjectService(_repository);
    }

    private StorageObject GivenPending(long sizeBytes = 1024)
    {
        StorageObject storageObject = new("goarch-media", "previews", ".webp", "image/webp", sizeBytes, UploaderId, Now);
        _repository.GetAsync(storageObject.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(storageObject));
        return storageObject;
    }

    [Fact]
    public async Task Create_InsertsPendingObject()
    {
        StorageObject storageObject = await _service.Create(new CreateStorageObjectCommand
        {
            Bucket = "goarch-media",
            Purpose = "previews",
            Extension = ".png",
            ContentType = "image/png",
            SizeBytes = 10,
            UploadedBy = UploaderId,
        }, Now, Ct);

        await _repository.Received(1).InsertAsync(storageObject, Arg.Any<CancellationToken>());
        Assert.Equal(StorageObjectStatusEnum.Pending, storageObject.Status);
        Assert.Equal($"previews/2026/10/{storageObject.Id}.png", storageObject.ObjectKey);
    }

    private static CreateStorageObjectCommand Upload(string contentType, string extension, long sizeBytes, string purpose = "previews") => new()
    {
        Bucket = "goarch-media",
        Purpose = purpose,
        Extension = extension,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        UploadedBy = UploaderId,
    };

    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/jpeg", ".jpeg")]
    [InlineData("video/webm", ".webm")]
    public async Task Create_WithExtensionOfTheContentType_Inserts(string contentType, string extension)
    {
        StorageObject storageObject = await _service.Create(Upload(contentType, extension, 10), Now, Ct);

        await _repository.Received(1).InsertAsync(storageObject, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("image/png", ".jpg")]
    [InlineData("video/mp4", ".png")]
    [InlineData("image/webp", ".exe")]
    public async Task Create_WithExtensionOfAnotherType_ThrowsBusinessRule(string contentType, string extension)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(Upload(contentType, extension, 10), Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<StorageObject>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ForAnUnknownPurpose_ThrowsBusinessRule()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(Upload("image/png", ".png", 10, purpose: "avatars"), Now, Ct));
    }

    [Fact]
    public async Task Create_ImageOverTheLimit_ThrowsBusinessRule()
    {
        await _service.Create(Upload("image/png", ".png", StorageObjectService.MaxImageBytes), Now, Ct);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.Create(Upload("image/png", ".png", StorageObjectService.MaxImageBytes + 1), Now, Ct));
    }

    [Fact]
    public async Task Create_VideoOverTheImageLimit_IsAllowedUpToTheVideoLimit()
    {
        await _service.Create(Upload("video/mp4", ".mp4", StorageObjectService.MaxVideoBytes), Now, Ct);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.Create(Upload("video/mp4", ".mp4", StorageObjectService.MaxVideoBytes + 1), Now, Ct));
    }

    [Fact]
    public async Task Create_WithContentTypeOutsideTheList_ThrowsArgument()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.Create(new CreateStorageObjectCommand
        {
            Bucket = "goarch-media",
            Purpose = "previews",
            Extension = ".svg",
            ContentType = "image/svg+xml",
            SizeBytes = 10,
            UploadedBy = UploaderId,
        }, Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<StorageObject>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_WithDeclaredSize_MarksReady()
    {
        StorageObject storageObject = GivenPending();

        await _service.Confirm(storageObject.Id, 1024, "image/webp", new string('A', 64), Now.AddMinutes(1), Ct);

        Assert.Equal(StorageObjectStatusEnum.Ready, storageObject.Status);
        Assert.True(storageObject.IsReady);
        Assert.Equal(Now.AddMinutes(1), storageObject.ConfirmedAt);
        Assert.Equal(new string('a', 64), storageObject.Checksum);
    }

    [Fact]
    public async Task Confirm_WithDifferentSize_ThrowsBusinessRule()
    {
        StorageObject storageObject = GivenPending();

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Confirm(storageObject.Id, 1025, "image/webp", null, Now, Ct));
        Assert.Equal(StorageObjectStatusEnum.Pending, storageObject.Status);
        Assert.Null(storageObject.ConfirmedAt);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData(null)]
    public async Task Confirm_WithDifferentContentType_ThrowsBusinessRule(string? contentType)
    {
        StorageObject storageObject = GivenPending();

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Confirm(storageObject.Id, 1024, contentType, null, Now, Ct));
        Assert.Equal(StorageObjectStatusEnum.Pending, storageObject.Status);
    }

    [Fact]
    public async Task Confirm_ComparesContentTypeIgnoringCase()
    {
        StorageObject storageObject = GivenPending();

        await _service.Confirm(storageObject.Id, 1024, "Image/WebP", null, Now, Ct);

        Assert.True(storageObject.IsReady);
    }

    [Fact]
    public async Task Confirm_WithInvalidChecksum_ThrowsArgument()
    {
        StorageObject storageObject = GivenPending();

        await Assert.ThrowsAsync<ArgumentException>(() => _service.Confirm(storageObject.Id, 1024, "image/webp", "not-a-sha256", Now, Ct));
        Assert.Equal(StorageObjectStatusEnum.Pending, storageObject.Status);
    }

    [Fact]
    public async Task Confirm_IsIdempotent()
    {
        StorageObject storageObject = GivenPending();
        await _service.Confirm(storageObject.Id, 1024, "image/webp", null, Now, Ct);

        await _service.Confirm(storageObject.Id, 9999, "video/mp4", "ignored", Now.AddHours(1), Ct);

        Assert.Equal(StorageObjectStatusEnum.Ready, storageObject.Status);
        Assert.Equal(Now, storageObject.ConfirmedAt);
        Assert.Null(storageObject.Checksum);
    }

    [Fact]
    public async Task Confirm_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Confirm(Guid.CreateVersion7(), 1, "image/webp", null, Now, Ct));
    }

    [Fact]
    public async Task Delete_RemovesTheRow()
    {
        StorageObject storageObject = GivenPending();

        await _service.Delete(storageObject.Id, Ct);

        await _repository.Received(1).DeleteAsync(storageObject, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Delete(Guid.CreateVersion7(), Ct));
    }
}
