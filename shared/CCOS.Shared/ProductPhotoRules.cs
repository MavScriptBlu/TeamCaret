namespace CCOS.Shared;

/// <summary>
/// The rules for an uploaded product photo (CAR-111), shared so the website and the API check
/// the exact same thing: JPEG, PNG or WebP only, 5 MB at most.
/// The file type comes from the first few bytes of the file itself, not from its name or what
/// the browser says, so a renamed .exe can't sneak in as "photo.jpg".
/// </summary>
public static class ProductPhotoRules
{
    /// <summary>The biggest photo we take: 5 MB, which fits a normal phone picture.</summary>
    public static int MaxBytes { get; } = 5 * 1024 * 1024;

    /// <summary>The form field name the API expects the file under.</summary>
    public static string FormFieldName { get; } = "photo";

    /// <summary>What an officer sees when the file is too big.</summary>
    public static string TooBigMessage { get; } = "The photo is too big. Pick one that's 5 MB or smaller.";

    /// <summary>What an officer sees when the file isn't a JPEG, PNG or WebP picture.</summary>
    public static string WrongTypeMessage { get; } = "That file isn't a JPEG, PNG or WebP picture. Pick a photo file.";

    /// <summary>What an officer sees when the upload is empty.</summary>
    public static string EmptyMessage { get; } = "The photo file is empty. Pick a photo file.";

    // ---------- File signatures ----------
    // Every picture format starts with its own "signature" bytes. These are the ones we take.
    private static readonly byte[] JpegStart = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] RiffStart = "RIFF"u8.ToArray();
    private static readonly byte[] WebpMarker = "WEBP"u8.ToArray();

    /// <summary>
    /// Works out the picture type from the file's first bytes. Returns "image/jpeg",
    /// "image/png" or "image/webp", or null when it's anything else.
    /// </summary>
    /// <param name="fileBytes">The start of the file (the whole file is fine too).</param>
    public static string? DetectContentType(ReadOnlySpan<byte> fileBytes)
    {
        if (fileBytes.StartsWith(JpegStart))
        {
            return "image/jpeg";
        }

        if (fileBytes.StartsWith(PngStart))
        {
            return "image/png";
        }

        // WebP is "RIFF", four bytes of size, then "WEBP".
        if (fileBytes.Length >= 12 && fileBytes.StartsWith(RiffStart) && fileBytes.Slice(8, 4).SequenceEqual(WebpMarker))
        {
            return "image/webp";
        }

        return null;
    }

    /// <summary>
    /// Checks a whole uploaded file. Returns the message to show the officer when it breaks a
    /// rule, or null when the photo is good to save.
    /// </summary>
    /// <param name="fileBytes">The full uploaded file.</param>
    public static string? FindProblem(ReadOnlySpan<byte> fileBytes)
    {
        if (fileBytes.IsEmpty)
        {
            return EmptyMessage;
        }

        if (fileBytes.Length > MaxBytes)
        {
            return TooBigMessage;
        }

        return DetectContentType(fileBytes) is null ? WrongTypeMessage : null;
    }
}
