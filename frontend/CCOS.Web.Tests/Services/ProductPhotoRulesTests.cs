using CCOS.Shared;

namespace CCOS.Web.Tests.Services;

/// <summary>CAR-111: the file type and size checks the website and the API both use.</summary>
public class ProductPhotoRulesTests
{
    // The first bytes of each picture type. Real files start with these.
    private static readonly byte[] JpegStart = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] WebpStart = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();

    [Fact]
    public void DetectContentType_KnowsJpegPngAndWebp()
    {
        Assert.Equal("image/jpeg", ProductPhotoRules.DetectContentType(JpegStart));
        Assert.Equal("image/png", ProductPhotoRules.DetectContentType(PngStart));
        Assert.Equal("image/webp", ProductPhotoRules.DetectContentType(WebpStart));
    }

    [Fact]
    public void DetectContentType_TextRenamedToJpg_IsNotAPicture()
    {
        byte[] notAPicture = "just some text, not a photo"u8.ToArray();

        Assert.Null(ProductPhotoRules.DetectContentType(notAPicture));
        Assert.Equal(ProductPhotoRules.WrongTypeMessage, ProductPhotoRules.FindProblem(notAPicture));
    }

    [Fact]
    public void FindProblem_EmptyFile_SaysItsEmpty()
    {
        Assert.Equal(ProductPhotoRules.EmptyMessage, ProductPhotoRules.FindProblem([]));
    }

    [Fact]
    public void FindProblem_OverFiveMegabytes_SaysItsTooBig()
    {
        byte[] tooBig = new byte[ProductPhotoRules.MaxBytes + 1];
        JpegStart.CopyTo(tooBig, 0);

        Assert.Equal(ProductPhotoRules.TooBigMessage, ProductPhotoRules.FindProblem(tooBig));
    }

    [Fact]
    public void FindProblem_ExactlyFiveMegabytes_IsFine()
    {
        byte[] justRight = new byte[ProductPhotoRules.MaxBytes];
        PngStart.CopyTo(justRight, 0);

        Assert.Null(ProductPhotoRules.FindProblem(justRight));
    }
}
