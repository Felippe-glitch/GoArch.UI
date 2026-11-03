using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;

namespace GoArchUI.Core.Domain.Tests.StorageObjects.Entity;

public class StorageObjectTests
{
    private static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UploaderId = Guid.CreateVersion7();

    private static StorageObject Create(long sizeBytes = 1024, string contentType = "image/webp", string extension = ".webp")
        => new("goarch-media", "previews", extension, contentType, sizeBytes, UploaderId, Now);

    [Fact]
    public void Constructor_GeneratesKeyFromPurposeDateAndId()
    {
        StorageObject storageObject = new("goarch-media", "Previews", ".WEBP", "Image/WebP", 1024, UploaderId, Now);

        Assert.Equal(7, storageObject.Id.Version);
        Assert.Equal($"previews/2026/10/{storageObject.Id}.webp", storageObject.ObjectKey);
        Assert.Equal("goarch-media", storageObject.Bucket);
        Assert.Equal("image/webp", storageObject.ContentType);
        Assert.Equal(1024, storageObject.SizeBytes);
        Assert.Equal(UploaderId, storageObject.UploadedBy);
        Assert.Equal(StorageObjectStatusEnum.Pending, storageObject.Status);
        Assert.Equal(Now, storageObject.CreatedAt);
        Assert.Null(storageObject.ConfirmedAt);
        Assert.Null(storageObject.Checksum);
    }

    [Fact]
    public void Constructor_PadsTheMonth()
    {
        StorageObject storageObject = new("goarch-media", "previews", ".png", "image/png", 1, UploaderId,
            new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.StartsWith("previews/2027/03/", storageObject.ObjectKey);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidSize_Fails(long size)
    {
        Assert.Throws<ArgumentException>(() => Create(sizeBytes: size));
    }

    [Theory]
    [InlineData("image/svg+xml")]
    [InlineData("text/html")]
    [InlineData("application/octet-stream")]
    public void Constructor_WithContentTypeOutsideTheList_Fails(string contentType)
    {
        Assert.Throws<ArgumentException>(() => Create(contentType: contentType));
    }

    [Theory]
    [InlineData("webp")]
    [InlineData("")]
    [InlineData("./../x")]
    [InlineData(".we/bp")]
    public void Constructor_WithInvalidExtension_Fails(string extension)
    {
        Assert.Throws<ArgumentException>(() => Create(extension: extension));
    }

    [Fact]
    public void Constructor_WithoutUploader_Fails()
    {
        Assert.Throws<ArgumentException>(() =>
            new StorageObject("goarch-media", "previews", ".png", "image/png", 1, Guid.Empty, Now));
    }

    [Fact]
    public void SetChecksum_StoresLowercaseHex()
    {
        StorageObject storageObject = Create();

        storageObject.SetChecksum(" " + new string('A', 64) + " ");

        Assert.Equal(new string('a', 64), storageObject.Checksum);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void SetChecksum_WithBlank_StoresNull(string? checksum)
    {
        StorageObject storageObject = Create();

        storageObject.SetChecksum(checksum);

        Assert.Null(storageObject.Checksum);
    }

    [Theory]
    [InlineData("not-a-sha256")]
    [InlineData("abc")]
    public void SetChecksum_WithInvalidHex_Fails(string checksum)
    {
        StorageObject storageObject = Create();

        Assert.Throws<ArgumentException>(() => storageObject.SetChecksum(checksum));
    }

    [Fact]
    public void SetStatus_DrivesIsReady()
    {
        StorageObject storageObject = Create();

        storageObject.SetStatus(StorageObjectStatusEnum.Ready);
        storageObject.SetConfirmedAt(Now.AddMinutes(1));

        Assert.True(storageObject.IsReady);
        Assert.Equal(Now.AddMinutes(1), storageObject.ConfirmedAt);
    }

    [Fact]
    public void SetStatus_RejectsUndefinedValue()
    {
        StorageObject storageObject = Create();

        Assert.Throws<ArgumentException>(() => storageObject.SetStatus((StorageObjectStatusEnum)99));
    }
}
