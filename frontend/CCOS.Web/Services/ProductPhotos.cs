using System.Text;
using CCOS.Shared;

namespace CCOS.Web.Services;

/// <summary>
/// One merch photo the website can show: where the file lives under wwwroot and what it shows
/// (the alt text for screen readers).
/// </summary>
/// <param name="Path">The file's path from the site root, like "~/Images/Merch/club-hoodie.jpg".</param>
/// <param name="AltText">What the photo shows, read out by screen readers.</param>
public sealed record ProductPhoto(string Path, string AltText);

/// <summary>
/// Picks the photos for a product (CAR-111). The order is:
/// 1. the photo an officer uploaded on Create or Edit product,
/// 2. the merch photos in the repo, matched on words in the name ("Club Hoodie" gets the hoodie photo),
/// 3. nothing, so the page keeps the placeholder icon.
/// </summary>
public static class ProductPhotos
{
    // ---------- The photo files ----------
    // All of these live in wwwroot/Images/Merch.

    /// <summary>The folded club hoodie.</summary>
    public static readonly ProductPhoto Hoodie = new("~/Images/Merch/club-hoodie.jpg", "Folded gray Cyber Cougars hoodie with the club logo on the front");

    /// <summary>Close up of the logo patch on a shirt.</summary>
    public static readonly ProductPhoto LogoCloseup = new("~/Images/Merch/logo-closeup.jpg", "Close up of the Cyber Cougars logo on a gray shirt");

    /// <summary>A stack of club stickers.</summary>
    public static readonly ProductPhoto Stickers = new("~/Images/Merch/sticker-pack.jpg", "Stack of round Cyber Cougars logo stickers");

    /// <summary>The embossed club notebook.</summary>
    public static readonly ProductPhoto Notebook = new("~/Images/Merch/club-notebook.jpg", "Black notebook with the Cyber Cougars logo pressed into the cover");

    /// <summary>The club tumbler.</summary>
    public static readonly ProductPhoto Tumbler = new("~/Images/Merch/club-tumbler.jpg", "Steel tumbler with the Cyber Cougars logo");

    /// <summary>The club trucker hat.</summary>
    public static readonly ProductPhoto Hat = new("~/Images/Merch/club-hat.jpg", "Black and maroon Cyber Cougars trucker hat");

    /// <summary>Every piece of club merch laid out together, used as the banner on the Merch page.</summary>
    public static readonly ProductPhoto Lineup = new("~/Images/Merch/merch-lineup.jpg", "Cyber Cougars hoodie, hat, tumbler, stickers, notebook and pen laid out on a desk");

    // ---------- Name words to photos ----------
    // Checked top to bottom and the first match wins, so "Sweatshirt" hits the hoodie
    // before it can hit "shirt". The first photo in each list is the main one.
    private static readonly PhotoRule[] Rules =
    [
        new PhotoRule(["hoodie", "hoody", "sweatshirt", "crewneck"], [Hoodie, LogoCloseup]),
        new PhotoRule(["shirt", "tee", "tshirt"], [LogoCloseup]),
        new PhotoRule(["sticker", "stickers", "decal", "decals"], [Stickers]),
        new PhotoRule(["notebook", "notepad", "journal"], [Notebook]),
        new PhotoRule(["tumbler", "bottle", "cup"], [Tumbler]),
        new PhotoRule(["hat", "cap", "beanie"], [Hat]),
    ];

    // ---------- Uploaded photos (CAR-111) ----------

    /// <summary>
    /// The photos for a product, main photo first. An uploaded photo wins over the name-matched
    /// ones. Empty when there's no upload and nothing in the name matches.
    /// </summary>
    /// <param name="product">The product from the API.</param>
    public static IReadOnlyList<ProductPhoto> ForProduct(ProductDto product)
    {
        ProductPhoto? uploadedPhoto = UploadedFor(product);

        return uploadedPhoto is not null ? [uploadedPhoto] : ForProduct(product.Name);
    }

    /// <summary>
    /// The main photo for a product card or the officer list, or null when the product has none.
    /// </summary>
    /// <param name="product">The product from the API.</param>
    public static ProductPhoto? MainFor(ProductDto product)
    {
        IReadOnlyList<ProductPhoto> photos = ForProduct(product);

        return photos.Count > 0 ? photos[0] : null;
    }

    /// <summary>
    /// The uploaded photo for a product, or null when an officer hasn't uploaded one.
    /// The upload time goes on the end of the address, so a replaced photo shows right away
    /// instead of the old one the browser saved.
    /// </summary>
    /// <param name="product">The product from the API.</param>
    public static ProductPhoto? UploadedFor(ProductDto product)
    {
        if (product.PhotoUpdatedAtUtc is not DateTime uploadedAt)
        {
            return null;
        }

        return new ProductPhoto(
            $"~/Products/Photo/{product.ProductId}?v={uploadedAt.Ticks}",
            $"Photo of {product.Name}");
    }

    // ---------- Name-matched photos ----------

    /// <summary>
    /// The name-matched photos for a product, main photo first. Empty when nothing in the name matches.
    /// </summary>
    /// <param name="productName">The product name, like "Club Hoodie".</param>
    public static IReadOnlyList<ProductPhoto> ForProduct(string? productName)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            return [];
        }

        // Split on anything that isn't a letter, so "T-Shirt" turns into "t" and "shirt".
        HashSet<string> nameWords = SplitIntoWords(productName);

        // First rule with a matching word wins. No match means no photos.
        PhotoRule? matchingRule = Array.Find(Rules, rule => Array.Exists(rule.Words, word => nameWords.Contains(word)));

        return matchingRule?.Photos ?? [];
    }

    /// <summary>
    /// The main name-matched photo for a product, or null when nothing in the name matches.
    /// </summary>
    /// <param name="productName">The product name, like "Club Hoodie".</param>
    public static ProductPhoto? MainFor(string? productName)
    {
        IReadOnlyList<ProductPhoto> photos = ForProduct(productName);

        return photos.Count > 0 ? photos[0] : null;
    }

    /// <summary>One line of the lookup: if the name has any of these words, use these photos.</summary>
    /// <param name="Words">Lowercase words to look for in the product name.</param>
    /// <param name="Photos">The photos to use, main photo first.</param>
    private sealed record PhotoRule(string[] Words, ProductPhoto[] Photos);

    /// <summary>Lowercase words in a name, with dashes, spaces and numbers dropped.
    /// EventImages uses it too, so both lookups split names the same way.</summary>
    internal static HashSet<string> SplitIntoWords(string productName)
    {
        HashSet<string> words = new(StringComparer.OrdinalIgnoreCase);
        StringBuilder currentWord = new();

        foreach (char letter in productName)
        {
            if (char.IsLetter(letter))
            {
                currentWord.Append(char.ToLowerInvariant(letter));
                continue;
            }

            if (currentWord.Length > 0)
            {
                words.Add(currentWord.ToString());
                currentWord.Clear();
            }
        }

        // The last word doesn't have a space after it, so save it here.
        if (currentWord.Length > 0)
        {
            words.Add(currentWord.ToString());
        }

        return words;
    }
}
