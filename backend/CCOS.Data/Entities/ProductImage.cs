namespace CCOS.Data.Entities;

/// <summary>
/// The photo an officer uploaded for a product (CAR-111). It lives in its own table so the
/// product lists never drag the picture bytes along. One photo per product: uploading again
/// replaces it. Products without a row here fall back to the name-matched merch photos on the website.
/// </summary>
public class ProductImage
{
    /// <summary>The product this photo belongs to. It's also this row's key, so there's only ever one.</summary>
    public int ProductId { get; set; }

    /// <summary>The picture file itself, exactly as it was uploaded.</summary>
    public byte[] Content { get; set; } = null!;

    /// <summary>What kind of picture it is, like "image/jpeg". Sent back to the browser with the file.</summary>
    public string ContentType { get; set; } = null!;

    /// <summary>When the photo was last uploaded (UTC). The website adds it to the photo link so browsers grab the new one.</summary>
    public DateTime UpdatedAtUtc { get; set; }
}
