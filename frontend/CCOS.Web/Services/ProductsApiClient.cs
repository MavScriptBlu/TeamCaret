
/// <summary>
/// Provides methods for interacting with the product endpoints in the CCOS API.
/// </summary>
using System.Net;
using System.Net.Http.Headers;
using CCOS.Shared;

namespace CCOS.Web.Services;

/// <summary>
/// Calls the product endpoints in CCOS.Api (view → API client → Web API → repository → data).
/// The API address comes from Api:BaseUrl in appsettings.json.
/// </summary>
public sealed class ProductsApiClient(HttpClient http)
{
    /// <summary>
    /// Active merchandise from GET /api/products.
    /// </summary>
    public async Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await http.GetFromJsonAsync<List<ProductDto>>("api/products", cancellationToken) ?? [];
    }

    /// <summary>
    /// All merchandise, including inactive products, from GET /api/products?includeInactive=true.
    /// For the officer product list.
    /// </summary>
    public async Task<IReadOnlyList<ProductDto>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        return await http.GetFromJsonAsync<List<ProductDto>>("api/products?includeInactive=true", cancellationToken) ?? [];
    }

    /// <summary>
    /// One active product from GET /api/products/{id}, or null when there's no active product with that id.
    /// </summary>
    public async Task<ProductDto?> GetAsync(int productId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"api/products/{productId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken);
    }

    /// <summary>
    /// Sends a new product to POST /api/products. The caller checks the returned response
    /// (success or validation errors) and disposes it.
    /// </summary>
    public Task<HttpResponseMessage> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        return http.PostAsJsonAsync("api/products", request, cancellationToken);
    }

    /// <summary>
    /// Finds one product (active or not) in the officer list, or null when the id isn't there.
    /// </summary>
    public async Task<ProductDto?> GetForEditAsync(int productId, CancellationToken cancellationToken = default)
    {
        // There is no "get one including inactive" endpoint, so load the full officer list
        // and pick the product out of it. That also lets officers edit deactivated products.
        var products = await ListAllAsync(cancellationToken);

        return products.FirstOrDefault(product => product.ProductId == productId);
    }

    /// <summary>
    /// Sends updated product data to PUT /api/products/{id}. The caller checks the returned
    /// response and disposes it.
    /// </summary>
    public Task<HttpResponseMessage> UpdateAsync(int productId, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        return http.PutAsJsonAsync($"api/products/{productId}", request, cancellationToken);
    }

    /// <summary>
    /// Uploads or replaces a product's photo with PUT /api/products/{id}/photo (CAR-111).
    /// The file goes up as multipart form data in the "photo" field. The caller checks the
    /// returned response (204 saved, 400 bad file, 404 no product) and disposes it.
    /// </summary>
    /// <param name="productId">The product the photo belongs to.</param>
    /// <param name="content">The photo file's bytes.</param>
    /// <param name="fileName">The file's name, like "hoodie.jpg". Only used as a label.</param>
    /// <param name="contentType">The picture type, like "image/jpeg".</param>
    public async Task<HttpResponseMessage> UploadPhotoAsync(
        int productId,
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        using MultipartFormDataContent form = new();
        ByteArrayContent filePart = new(content);
        filePart.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        // The form owns filePart now and cleans it up with itself.
        form.Add(filePart, ProductPhotoRules.FormFieldName, fileName);

        return await http.PutAsync($"api/products/{productId}/photo", form, cancellationToken);
    }

    /// <summary>
    /// A product's uploaded photo from GET /api/products/{id}/photo, or null when it has none.
    /// </summary>
    /// <param name="productId">The product the photo belongs to.</param>
    public async Task<ProductPhotoFile?> GetPhotoAsync(int productId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync($"api/products/{productId}/photo", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        byte[] content = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        // The API always says the type, but fall back to a plain file type just in case.
        string contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return new ProductPhotoFile(content, contentType);
    }

    /// <summary>
    /// Sends a request to deactivate a product with DELETE /api/products/{id}; caller checks and disposes the response.
    /// </summary>
    public Task<HttpResponseMessage> DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        return http.DeleteAsync($"api/products/{productId}", cancellationToken);
    }
}

/// <summary>An uploaded product photo as it came back from the API.</summary>
/// <param name="Content">The picture file's bytes.</param>
/// <param name="ContentType">The picture type, like "image/png".</param>
public sealed record ProductPhotoFile(byte[] Content, string ContentType);
