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
    public Task<ProductImage?> FindAsync(int productId, CancellationToken cancellationToken = default)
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
        CancellationToken cancellationToken = default)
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
        CancellationToken cancellationToken = default)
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
        // PostgreSQL keeps whole seconds, so drop the fraction here too. That way the time we hand
        // back matches what's saved, and the website's photo link stays the same between page loads.
        DateTime now = DateTime.UtcNow;
        image.UpdatedAtUtc = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

        await db.SaveChangesAsync(cancellationToken);
        return image;
    }
}
