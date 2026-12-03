using CCOS.Shared;
using CCOS.Web.Services;

namespace CCOS.Web.Tests.Services;

/// <summary>
/// CAR-111: which photo a product shows. The uploaded photo first, then the name-matched merch
/// photo, then nothing (the page shows the placeholder).
/// </summary>
public class ProductPhotoFallbackTests
{
    // One upload time to reuse, in UTC like the API sends.
    private static readonly DateTime UploadedAt = new(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc);

    /// <summary>A product as the API would send it, with or without an uploaded photo.</summary>
    private static ProductDto MakeProduct(string name, DateTime? photoUpdatedAtUtc) =>
        new(7, "Swag", name, null, 25m, 20m, 3, true, photoUpdatedAtUtc);

    [Fact]
    public void MainFor_UploadedPhoto_WinsOverTheNameMatchedOne()
    {
        // "Club Hoodie" has a name-matched photo, but the upload should still win.
        ProductPhoto? photo = ProductPhotos.MainFor(MakeProduct("Club Hoodie", UploadedAt));

        Assert.NotNull(photo);
        Assert.Equal($"~/Products/Photo/7?v={UploadedAt.Ticks}", photo.Path);
        Assert.Equal("Photo of Club Hoodie", photo.AltText);
    }

    [Fact]
    public void ForProduct_UploadedPhoto_IsTheOnlyPhoto()
    {
        IReadOnlyList<ProductPhoto> photos = ProductPhotos.ForProduct(MakeProduct("Club Hoodie", UploadedAt));

        Assert.Single(photos);
    }

    [Fact]
    public void MainFor_NoUpload_FallsBackToTheNameMatchedPhoto()
    {
        ProductPhoto? photo = ProductPhotos.MainFor(MakeProduct("Club Hoodie", null));

        Assert.NotNull(photo);
        Assert.Equal(ProductPhotos.Hoodie.Path, photo.Path);
    }

    [Fact]
    public void MainFor_NoUploadAndNoMatchingWord_IsNullSoThePlaceholderShows()
    {
        ProductPhoto? photo = ProductPhotos.MainFor(MakeProduct("Mystery Lanyard", null));

        Assert.Null(photo);
    }

    [Fact]
    public void MainFor_NewProductWithAnUpload_GetsItsPhotoWithoutAMatchingWord()
    {
        // This is the whole point of the ticket: new merch shows its real picture.
        ProductPhoto? photo = ProductPhotos.MainFor(MakeProduct("Mystery Lanyard", UploadedAt));

        Assert.NotNull(photo);
        Assert.StartsWith("~/Products/Photo/7", photo.Path);
    }

    [Fact]
    public void UploadedFor_ReplacedPhoto_GetsANewAddress()
    {
        // A new upload time means a new ?v=, so browsers don't keep showing the old picture.
        ProductPhoto? firstPhoto = ProductPhotos.UploadedFor(MakeProduct("Club Hat", UploadedAt));
        ProductPhoto? replacedPhoto = ProductPhotos.UploadedFor(MakeProduct("Club Hat", UploadedAt.AddMinutes(5)));

        Assert.NotNull(firstPhoto);
        Assert.NotNull(replacedPhoto);
        Assert.NotEqual(firstPhoto.Path, replacedPhoto.Path);
    }
}
