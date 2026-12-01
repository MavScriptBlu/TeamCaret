using CCOS.Data;
using CCOS.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CCOS.Repositories;

/// <summary>
/// Reads and saves the officer-uploaded product photos (CAR-111). Photos sit in their own
/// ProductImages table, one per product, so loading a product list never pulls the picture bytes.
/// Only merchandise gets photos; ticket types are sold from event pages.
/// </summary>
public sealed class ProductImageRepository(AppDbContext db)
{
    /// <summary>
    /// The uploaded photo for a product, or null when it doesn't have one.
    /// </summary>
    /// <param name="productId">The product to look up.</param>
    public Task<ProductImage?> FindAsync(int productId, CancellationToken cancellationToken)
    {
        return db.ProductImages.AsNoTracking()
            .FirstOrDefaultAsync(image => image.ProductId == productId, cancellationToken);
    }

    /// <summary>
    /// When each of these products last got a photo uploaded, keyed by product id. Products
    /// with no uploaded photo are left out. Only the dates are read, never the picture bytes.
    /// </summary>
    /// <param name="productIds">The products on the page being built.</param>
    public async Task<IReadOnlyDictionary<int, DateTime>> ListUpdatedTimesAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        // Nothing to look up, so skip the trip to the database.
        if (productIds.Count == 0)
        {
            return new Dictionary<int, DateTime>();
        }

        return await db.ProductImages.AsNoTracking()
            .Where(image => productIds.Contains(image.ProductId))
            .ToDictionaryAsync(image => image.ProductId, image => image.UpdatedAtUtc, cancellationToken);
    }

    /// <summary>
    /// Saves a product's photo, replacing the old one if there was one. Returns the saved photo,
    /// or null when there's no merchandise product with that id (active or not).
    /// </summary>
    /// <param name="productId">The product the photo is for.</param>
    /// <param name="content">The picture file, already checked by ProductPhotoRules.</param>
    /// <param name="contentType">The picture type, like "image/jpeg".</param>
    public async Task<ProductImage?> SaveAsync(
        int productId,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken)
    {
        // Officers can give a removed product a photo too, so look past the IsActive filter.
        bool productExists = await db.Products
            .IgnoreQueryFilters()
            .AnyAsync(product => product.ProductId == productId && !(product is TicketType), cancellationToken);

        if (!productExists)
        {
            return null;
        }

        ProductImage? image = await db.ProductImages
            .FirstOrDefaultAsync(existing => existing.ProductId == productId, cancellationToken);

        // First photo for this product: start a new row. Otherwise the old row gets overwritten.
        if (image is null)
        {
            image = new ProductImage { ProductId = productId };
            db.ProductImages.Add(image);
        }

        image.Content = content;
        image.ContentType = contentType;
        image.UpdatedAtUtc = NextVersionTime(image.UpdatedAtUtc);

        await db.SaveChangesAsync(cancellationToken);
        return image;
    }

    /// <summary>
    /// Picks the upload time for a new save. The website puts this time in the photo link and
    /// browsers cache that link for days, so every save has to get a later time than the last one,
    /// even when an officer replaces a photo twice in a row.
    /// </summary>
    /// <param name="previousTime">The last save's time, or DateTime.MinValue for a first photo.</param>
    private static DateTime NextVersionTime(DateTime previousTime)
    {
        // PostgreSQL keeps microseconds, so drop anything smaller. That way the time we hand
        // back matches what's saved, and the photo link stays the same between page loads.
        long ticksPerMicrosecond = TimeSpan.TicksPerMillisecond / 1000;
        DateTime now = DateTime.UtcNow;
        DateTime trimmedNow = new DateTime(now.Ticks - (now.Ticks % ticksPerMicrosecond), DateTimeKind.Utc);

        // Clock didn't move past the last save (same microsecond, or the clock stepped back),
        // so nudge one microsecond past the old time instead of reusing it.
        if (trimmedNow <= previousTime)
        {
            return new DateTime(previousTime.Ticks + ticksPerMicrosecond, DateTimeKind.Utc);
        }

        return trimmedNow;
    }
}
