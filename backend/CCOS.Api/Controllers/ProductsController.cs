using CCOS.Data.Entities;
using CCOS.Repositories;
using CCOS.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CCOS.Api.Controllers;

/// <summary>
/// Product endpoints from docs/Jira-Archive/CAR-1_Product_CRUD_Design.md. Customers only get active
/// merchandise; the officer list asks for inactive products too.
/// Access (CAR-69): browsing is open to everyone, member prices only go to current members, and
/// the officer list plus create, update, reactivate and remove need the Officer policy
/// (401 when not signed in, 403 when signed in but not an officer).
/// Photos (CAR-111): anyone can view a product's uploaded photo, only officers can upload or replace it.
/// </summary>
[ApiController]
[Route("api/products")]
public class ProductsController(
    ProductRepository products,
    ProductImageRepository productImages,
    IAuthorizationService authorization) : ControllerBase
{
    // The photo upload limit: 5 MB (ProductPhotoRules.MaxBytes) plus a little room for the form
    // wrapping, so an oversized photo gets our friendly message instead of the server cutting
    // the request off. Attributes need a fixed number, so it's spelled out here.
    private const int PhotoRequestLimitBytes = (5 * 1024 * 1024) + (64 * 1024);

    /// <summary>
    /// GET /api/products: active merchandise for browsing.
    /// GET /api/products?includeInactive=true: all merchandise for the officer product list,
    /// with full member prices. Officers only (401 / 403 otherwise).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> List(
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        // Officer view: everything, including deactivated products, with member prices.
        if (includeInactive)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Challenge();
            }

            if (!(await authorization.AuthorizeAsync(User, ClubPolicies.Officer)).Succeeded)
            {
                return Forbid();
            }

            var all = await products.ListAllMerchandiseAsync(cancellationToken);
            IReadOnlyDictionary<int, DateTime> allPhotoTimes = await ListPhotoTimesAsync(all, cancellationToken);
            return Ok(all.Select(product => ToDto(product, includeMemberPrice: true, PhotoTimeFor(product, allPhotoTimes))).ToList());
        }

        // Customer view: active products only.
        var items = await products.ListActiveMerchandiseAsync(cancellationToken);
        var includeMemberPrice = await CanSeeMemberPriceAsync();
        IReadOnlyDictionary<int, DateTime> photoTimes = await ListPhotoTimesAsync(items, cancellationToken);
        return Ok(items.Select(product => ToDto(product, includeMemberPrice, PhotoTimeFor(product, photoTimes))).ToList());
    }

    /// <summary>
    /// GET /api/products/{id}: one active product, or 404.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> Get(int id, CancellationToken cancellationToken)
    {
        var product = await products.FindActiveMerchandiseAsync(id, cancellationToken);

        // Missing, inactive, or a ticket type: all look the same to the caller (404).
        if (product is null)
        {
            return NotFound();
        }

        ProductImage? image = await productImages.FindAsync(id, cancellationToken);
        return ToDto(product, await CanSeeMemberPriceAsync(), image?.UpdatedAtUtc);
    }

    /// <summary>
    /// GET /api/products/{id}/photo: the photo an officer uploaded for this product, or 404 when
    /// there isn't one (the website then falls back to the name-matched merch photos).
    /// Open to everyone, the same as browsing. Removed products keep their photo so the officer
    /// list can still show it.
    /// </summary>
    [HttpGet("{id:int}/photo")]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        ProductImage? image = await productImages.FindAsync(id, cancellationToken);

        if (image is null)
        {
            return NotFound();
        }

        return File(image.Content, image.ContentType);
    }

    /// <summary>
    /// PUT /api/products/{id}/photo: upload or replace a product's photo. Officers only.
    /// Send the file as multipart form data in a field named "photo". JPEG, PNG or WebP up to 5 MB
    /// (ProductPhotoRules). Answers 204 when saved, 400 with a message on the photo field when
    /// the file breaks a rule, and 404 when there's no such product.
    /// </summary>
    [HttpPut("{id:int}/photo")]
    [Authorize(Policy = ClubPolicies.Officer)]
    [RequestSizeLimit(PhotoRequestLimitBytes)]
    public async Task<IActionResult> UploadPhoto(
        int id,
        // The parameter name is the form field name, "photo" (ProductPhotoRules.FormFieldName).
        [FromForm] IFormFile? photo,
        CancellationToken cancellationToken)
    {
        // No file in the form at all.
        if (photo is null)
        {
            return PhotoProblem(ProductPhotoRules.EmptyMessage);
        }

        // Check the size before reading it, so a huge file never gets loaded.
        if (photo.Length > ProductPhotoRules.MaxBytes)
        {
            return PhotoProblem(ProductPhotoRules.TooBigMessage);
        }

        byte[] content;
        using (MemoryStream buffer = new())
        {
            await photo.CopyToAsync(buffer, cancellationToken);
            content = buffer.ToArray();
        }

        // Empty file, too big, or not really a picture.
        string? problem = ProductPhotoRules.FindProblem(content);
        if (problem is not null)
        {
            return PhotoProblem(problem);
        }

        // The type comes from the file's own bytes, never from what the browser claimed.
        string contentType = ProductPhotoRules.DetectContentType(content)!;

        ProductImage? saved = await productImages.SaveAsync(id, content, contentType, cancellationToken);
        return saved is null ? NotFound() : NoContent();
    }

    /// <summary>
    /// POST /api/products: CREATE a new product. Officers only.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = ClubPolicies.Officer)]
    public async Task<ActionResult<ProductDto>> Create(
        [FromBody] CreateProductRequest input,
        CancellationToken cancellationToken)
    {
        var product = await products.CreateAsync(
            input.Category,
            input.Name,
            input.Description,
            input.Price,
            input.MemberPrice,
            input.StockQuantity,
            cancellationToken);

        return CreatedAtAction(
            nameof(Get),
            new { id = product.ProductId },
            ToDto(product, includeMemberPrice: true));
    }

    /// <summary>
    /// PUT /api/products/{id}: UPDATE an existing product including IsActive. Officers only.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = ClubPolicies.Officer)]
    public async Task<ActionResult<ProductDto>> Update(
        int id,
        [FromBody] UpdateProductRequest input,
        CancellationToken cancellationToken)
    {
        var product = await products.UpdateAsync(
            id,
            input.Category,
            input.Name,
            input.Description,
            input.Price,
            input.MemberPrice,
            input.StockQuantity,
            input.IsActive,
            cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        ProductImage? image = await productImages.FindAsync(id, cancellationToken);
        return ToDto(product, includeMemberPrice: true, image?.UpdatedAtUtc);
    }

    /// <summary>
    /// PATCH /api/products/{id}/reactivate: reactivate a soft-deleted product. Officers only.
    /// </summary>
    [HttpPatch("{id:int}/reactivate")]
    [Authorize(Policy = ClubPolicies.Officer)]
    public async Task<IActionResult> Reactivate(int id, CancellationToken cancellationToken)
    {
        var success = await products.ReactivateAsync(id, cancellationToken);
        return success ? NoContent() : NotFound();
    }

    /// <summary>
    /// DELETE /api/products/{id}: SOFT-DELETE a product (IsActive = false).
    /// Rows are never removed per acceptance criteria. Officers only.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = ClubPolicies.Officer)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var success = await products.SoftDeleteAsync(id, cancellationToken);
        return success ? NoContent() : NotFound();
    }

    /// <summary>
    /// Per the CAR-1 design, only a signed-in customer who is a current member (dues paid
    /// through today) gets member pricing: the Member policy, checked against the database on
    /// every request (CAR-69). Guests, expired members and visitors who aren't signed in get null.
    /// </summary>
    private async Task<bool> CanSeeMemberPriceAsync() =>
        User.Identity?.IsAuthenticated == true
        && (await authorization.AuthorizeAsync(User, ClubPolicies.Member)).Succeeded;

    /// <summary>
    /// A 400 answer with the photo message filed under the form field's name ("photo"), the same
    /// shape as other validation errors, so the website can show it next to the photo box.
    /// </summary>
    private ActionResult PhotoProblem(string message)
    {
        // Same key as the form field, so the answer looks the same whether or not a file came in.
        ModelState.AddModelError(ProductPhotoRules.FormFieldName, message);
        return ValidationProblem(ModelState);
    }

    /// <summary>
    /// Looks up which of these products have an uploaded photo, and when it was uploaded.
    /// </summary>
    private Task<IReadOnlyDictionary<int, DateTime>> ListPhotoTimesAsync(
        IReadOnlyList<Product> productList,
        CancellationToken cancellationToken)
    {
        int[] productIds = productList.Select(product => product.ProductId).ToArray();
        return productImages.ListUpdatedTimesAsync(productIds, cancellationToken);
    }

    /// <summary>The upload time for this product's photo, or null when it has none.</summary>
    private static DateTime? PhotoTimeFor(Product product, IReadOnlyDictionary<int, DateTime> photoTimes) =>
        photoTimes.TryGetValue(product.ProductId, out DateTime uploadedAt) ? uploadedAt : null;

    /// <summary>
    /// Turns a database Product into the shape sent over the wire. The member price is left
    /// out (null) when includeMemberPrice is false. photoUpdatedAtUtc is null when the product
    /// has no uploaded photo.
    /// </summary>
    private static ProductDto ToDto(Product product, bool includeMemberPrice, DateTime? photoUpdatedAtUtc = null) => new(
        product.ProductId,
        product.Category,
        product.Name,
        product.Description,
        product.Price,
        includeMemberPrice ? product.MemberPrice : null,
        product.StockQuantity,
        product.IsActive,
        photoUpdatedAtUtc)
    {
        RemovedByName = product.RemovedByName,
        RemovedAtUtc = product.RemovedAtUtc,
    };
}
