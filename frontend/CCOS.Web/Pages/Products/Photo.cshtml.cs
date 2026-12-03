using System.Text.Json;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages.Products;

/// <summary>
/// Product photo address (/Products/Photo/{id}) for CAR-111. Hands back the photo an officer
/// uploaded, straight from CCOS.Api, so img tags on the store, product page and officer list
/// can point at the website instead of the API. Open to everyone, like browsing the store.
/// </summary>
public class PhotoModel(ProductsApiClient productsApi, ILogger<PhotoModel> logger) : PageModel
{
    // How long browsers can keep the photo. Pages add ?v=upload time to the address, so a
    // replaced photo gets a new address and shows right away no matter how long this is.
    private const int CacheSeconds = 7 * 24 * 60 * 60;

    /// <summary>
    /// Sends the uploaded photo, or 404 when the product has none (the page then keeps the
    /// name-matched photo or placeholder). 503 when the API can't be reached.
    /// </summary>
    /// <param name="id">The product id from the URL.</param>
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        ProductPhotoFile? photo;
        try
        {
            photo = await productsApi.GetPhotoAsync(id, cancellationToken);
        }
        // Same "API is down" handling as the product page. A closed page isn't an error.
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "Couldn't load the photo for product {ProductId} from CCOS.Api.", id);
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = $"public, max-age={CacheSeconds}";
        return File(photo.Content, photo.ContentType);
    }
}
