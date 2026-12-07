using System.Net;
using System.Text.Json;
using CCOS.Shared;
using CCOS.Web.Extensions;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages.Officer.Products;

/// <summary>
/// Page model for "/Officer/Products/Create" page. Shows the blank product form, checks
/// what the officer typed, and sends the new product to CCOS.Api.
/// Officer-only: locked by AuthorizeFolder("/Officer") in Program.cs (CAR-69).
/// </summary>
public class CreateModel(ProductsApiClient productsApi, ILogger<CreateModel> logger) : PageModel
{
    /// <summary>The values typed into the form. Filled in automatically when the form is posted.</summary>
    [BindProperty]
    public ProductInput Input { get; set; } = new();

    /// <summary>Shows the blank form. Nothing to load.</summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Runs when the form is submitted. Redisplays the form with messages if the input is invalid
    /// or the API call fails, and goes back to the product list when the product was created.
    /// </summary>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Check the photo first (CAR-111), so a bad file shows its message before anything is saved.
        ProductPhotoUpload? photo = await ProductPhotoUpload.ReadAsync(Input.Photo, ModelState, cancellationToken);

        // Stop here and redisplay the form with the validation messages (see ProductInput).
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // The Required rules on ProductInput guarantee these numbers have values, so ! and .Value are safe.
        CreateProductRequest request = new CreateProductRequest(
            Input.Category,
            Input.Name,
            Input.Description,
            Input.Price!.Value,
            Input.MemberPrice!.Value,
            Input.StockQuantity!.Value);

        // The new product's id, so the photo can go up after it's saved.
        int? newProductId;

        try
        {
            // Send the new product to the API.
            using var response = await productsApi.CreateAsync(request, cancellationToken);

            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
            {
                await ModelState.AddApiValidationErrorsAsync(
                    response,
                    nameof(Input),
                    "The product could not be saved. Please check the values and try again.",
                    cancellationToken);

                return Page();
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to create product. Status code: {StatusCode}", response.StatusCode);

                ModelState.AddModelError(string.Empty, "The product could not be created. Please try again");

                return Page();
            }

            // Only read the answer when there's a photo to send, since that's the one thing it's used for.
            newProductId = photo is null ? null : await ReadNewProductIdAsync(response, cancellationToken);
        }
        // The API is down or unreachable.
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "The product API could not be reached");

            ModelState.AddModelError(string.Empty, "The product API could not be reached. Please try again later");

            return Page();
        }

        // The API took too long. (A visitor closing the page is not treated as an error.)
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "The product API request timed out");

            ModelState.AddModelError(string.Empty, "The product API request timed out. Please try again later");

            return Page();
        }

        // TempData lives for one more page load, so the list page can show this "success" message.
        TempData["ProductCreated"] = $"{Input.Name} was added successfully";

        // The product is saved either way. If the photo doesn't make it, say so on the list
        // page so the officer can add it from Edit.
        if (photo is not null && !await TryUploadPhotoAsync(newProductId, photo, cancellationToken))
        {
            TempData["ProductPhotoError"] = $"{Input.Name} was added, but its photo didn't upload. Open Edit to add the photo again.";
        }

        return RedirectToPage("/Officer/Products/Index");
    }

    /// <summary>
    /// The id of the product the API just created, read from its 201 answer. Null when the
    /// answer can't be read, which only means the photo can't be attached.
    /// </summary>
    private async Task<int?> ReadNewProductIdAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            ProductDto? created = await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken);
            return created?.ProductId;
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "The product API's create answer couldn't be read");
            return null;
        }
    }

    /// <summary>
    /// Sends the photo for the product that was just created. True when the API saved it.
    /// Never throws: a photo problem shouldn't hide that the product itself was created.
    /// </summary>
    private async Task<bool> TryUploadPhotoAsync(int? productId, ProductPhotoUpload photo, CancellationToken cancellationToken)
    {
        // The create answer didn't say which product it made, so there's nothing to attach the photo to.
        if (productId is not int id)
        {
            logger.LogWarning("The new product's id was missing, so its photo wasn't uploaded");
            return false;
        }

        try
        {
            using HttpResponseMessage response = await productsApi.UploadPhotoAsync(id, photo.Content, photo.FileName, photo.ContentType, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Photo upload for new product {ProductId} failed. Status code: {StatusCode}", id, response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "The product API could not be reached to upload the photo for product {ProductId}", id);
            return false;
        }
    }
}
