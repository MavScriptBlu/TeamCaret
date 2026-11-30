using CCOS.Shared;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CCOS.Web.Pages.Officer.Products;

/// <summary>
/// A photo the officer picked on Create or Edit product, already checked and read into memory (CAR-111).
/// </summary>
/// <param name="Content">The picture file's bytes.</param>
/// <param name="FileName">The name the file had on the officer's computer.</param>
/// <param name="ContentType">The real picture type, read from the file itself.</param>
public sealed record ProductPhotoUpload(byte[] Content, string FileName, string ContentType)
{
    /// <summary>The form field the photo error shows under, matching asp-for="Photo" in _ProductForm.</summary>
    public static string FieldKey { get; } = $"{nameof(CreateModel.Input)}.{nameof(ProductInput.Photo)}";

    /// <summary>
    /// Checks the picked photo with the same rules the API uses, so a bad file gets its message
    /// on the form before anything is saved. Returns null when no photo was picked or when the
    /// photo has a problem; a problem also goes into modelState under the photo field.
    /// </summary>
    /// <param name="photo">The uploaded file from the form, or null.</param>
    /// <param name="modelState">Where to put the error message.</param>
    public static async Task<ProductPhotoUpload?> ReadAsync(
        IFormFile? photo,
        ModelStateDictionary modelState,
        CancellationToken cancellationToken)
    {
        // Nothing picked: keep the current photo (or none on a new product).
        if (photo is null)
        {
            return null;
        }

        // Check the size first, so a huge file never gets read in.
        if (photo.Length > ProductPhotoRules.MaxBytes)
        {
            modelState.AddModelError(FieldKey, ProductPhotoRules.TooBigMessage);
            return null;
        }

        byte[] content;
        using (MemoryStream buffer = new())
        {
            await photo.CopyToAsync(buffer, cancellationToken);
            content = buffer.ToArray();
        }

        // Empty, too big, or not really a JPEG, PNG or WebP picture.
        string? problem = ProductPhotoRules.FindProblem(content);
        if (problem is not null)
        {
            modelState.AddModelError(FieldKey, problem);
            return null;
        }

        // The type comes from the file's own bytes, not from what the browser said it was.
        string contentType = ProductPhotoRules.DetectContentType(content)!;
        return new ProductPhotoUpload(content, Path.GetFileName(photo.FileName), contentType);
    }
}
