using CCOS.Web.Services;

namespace CCOS.Web.Tests.Services;

/// <summary>Which merch photo a product gets from its name.</summary>
public class ProductPhotosTests
{
    // ---------- Each sample product gets its photo ----------

    [Theory]
    [InlineData("Club Hoodie", "~/Images/Merch/club-hoodie.jpg")]
    [InlineData("Club T-Shirt", "~/Images/Merch/logo-closeup.jpg")]
    [InlineData("Sticker Pack", "~/Images/Merch/sticker-pack.jpg")]
    [InlineData("Club Notebook", "~/Images/Merch/club-notebook.jpg")]
    [InlineData("Club Tumbler", "~/Images/Merch/club-tumbler.jpg")]
    [InlineData("Club Hat", "~/Images/Merch/club-hat.jpg")]
    public void MainFor_KnownMerch_ReturnsItsPhoto(string productName, string expectedPath)
    {
        ProductPhoto? photo = ProductPhotos.MainFor(productName);

        Assert.NotNull(photo);
        Assert.Equal(expectedPath, photo.Path);
        Assert.False(string.IsNullOrWhiteSpace(photo.AltText));
    }

    // ---------- Matching rules ----------

    [Fact]
    public void MainFor_Sweatshirt_GetsTheHoodieNotTheShirt()
    {
        // "Sweatshirt" ends in "shirt", but the hoodie rule is checked first on purpose.
        ProductPhoto? photo = ProductPhotos.MainFor("Cyber Cougars Sweatshirt");

        Assert.Equal(ProductPhotos.Hoodie, photo);
    }

    [Fact]
    public void MainFor_DifferentCase_StillMatches()
    {
        // Officers type names however they want, so case shouldn't matter.
        ProductPhoto? photo = ProductPhotos.MainFor("TRUCKER HAT");

        Assert.Equal(ProductPhotos.Hat, photo);
    }

    [Fact]
    public void MainFor_WordInsideAnotherWord_DoesNotMatch()
    {
        // "hat" is inside "Chatbot" but it's not a hat, so no photo.
        ProductPhoto? photo = ProductPhotos.MainFor("Chatbot Workshop");

        Assert.Null(photo);
    }

    [Theory]
    [InlineData("Study Guide")]
    [InlineData("General")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ForProduct_NoMatchingWord_ReturnsNoPhotos(string? productName)
    {
        IReadOnlyList<ProductPhoto> photos = ProductPhotos.ForProduct(productName);

        Assert.Empty(photos);
    }

    [Fact]
    public void ForProduct_Hoodie_AlsoGetsTheLogoCloseup()
    {
        // The details page shows the extra photos under the main one.
        IReadOnlyList<ProductPhoto> photos = ProductPhotos.ForProduct("Club Hoodie");
        ProductPhoto[] expectedPhotos = [ProductPhotos.Hoodie, ProductPhotos.LogoCloseup];

        Assert.Equal(expectedPhotos, photos);
    }

    // ---------- The files are really there ----------

    [Fact]
    public void EveryPhoto_FileExistsInWwwroot()
    {
        // Catches a typo in a path or a photo that got renamed without updating the code.
        string webRoot = FindWebRoot();
        ProductPhoto[] everyPhoto =
        [
            ProductPhotos.Hoodie,
            ProductPhotos.LogoCloseup,
            ProductPhotos.Stickers,
            ProductPhotos.Notebook,
            ProductPhotos.Tumbler,
            ProductPhotos.Hat,
            ProductPhotos.Lineup,
        ];

        foreach (ProductPhoto photo in everyPhoto)
        {
            string relativePath = photo.Path.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            string fullPath = Path.Combine(webRoot, relativePath);

            Assert.True(File.Exists(fullPath), $"Missing photo file: {fullPath}");
        }
    }

    /// <summary>Walks up from the test output folder until it finds the website's wwwroot.</summary>
    private static string FindWebRoot()
    {
        string? folderPath = AppContext.BaseDirectory;

        while (!string.IsNullOrEmpty(folderPath))
        {
            string candidate = Path.Combine(folderPath, "frontend", "CCOS.Web", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            // Up one folder. This turns null once we pass the top of the drive.
            folderPath = Path.GetDirectoryName(folderPath);
        }

        throw new DirectoryNotFoundException("Couldn't find frontend/CCOS.Web/wwwroot from the test folder.");
    }
}
