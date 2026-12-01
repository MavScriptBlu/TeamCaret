using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Repositories;
using CCOS.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CCOS.Api.Tests;

/// <summary>
/// CAR-111: officers upload or replace a product's photo, everyone can view it, and the
/// product list says which products have one. Runs against an in-memory SQLite database.
/// </summary>
public sealed class ProductPhotoApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    // ---------- Tiny fake picture files ----------
    // Only the first bytes matter to the type check, so these are just the format signatures plus filler.
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    private readonly WebApplicationFactory<Program> _baseFactory;
    private WebApplicationFactory<Program> _factory = null!;
    private SqliteConnection _connection = null!;
    private int _activeProductId;
    private int _removedProductId;

    /// <summary>Gets the shared test server from xUnit.</summary>
    public ProductPhotoApiTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    /// <summary>Starts a fresh database with one active and one removed product before each test.</summary>
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            // Test mode makes the API skip its own database setup (see ProductsControllerTests).
            builder.UseSetting("Testing", "true");
            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            });
        });

        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await database.Database.EnsureCreatedAsync();

        Product activeProduct = new() { Category = "Apparel", Name = "Club Jacket", Price = 40m, MemberPrice = 35m, StockQuantity = 3, IsActive = true };
        Product removedProduct = new() { Category = "Apparel", Name = "Old Jacket", Price = 30m, MemberPrice = 25m, StockQuantity = 0, IsActive = false };
        database.Products.AddRange(activeProduct, removedProduct);
        await database.SaveChangesAsync();

        _activeProductId = activeProduct.ProductId;
        _removedProductId = removedProduct.ProductId;
    }

    /// <summary>Closes the in-memory database after each test.</summary>
    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _connection.CloseAsync();
        await _connection.DisposeAsync();
    }

    // ---------- Upload ----------

    [Fact]
    public async Task UploadPhoto_AsOfficer_SavesIt_AndAnyoneCanViewIt()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        using HttpResponseMessage upload = await UploadAsync(officer, _activeProductId, JpegBytes, "jacket.jpg");
        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);

        // A shopper who isn't signed in gets the same bytes back, marked as a JPEG.
        using HttpClient shopper = _factory.CreateClient();
        using HttpResponseMessage photo = await shopper.GetAsync($"/api/products/{_activeProductId}/photo");

        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/jpeg", photo.Content.Headers.ContentType?.MediaType);
        Assert.Equal(JpegBytes, await photo.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task UploadPhoto_Again_ReplacesTheOldOne()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        using HttpResponseMessage firstUpload = await UploadAsync(officer, _activeProductId, JpegBytes, "first.jpg");
        using HttpResponseMessage secondUpload = await UploadAsync(officer, _activeProductId, PngBytes, "second.png");
        Assert.Equal(HttpStatusCode.NoContent, secondUpload.StatusCode);

        using HttpResponseMessage photo = await officer.GetAsync($"/api/products/{_activeProductId}/photo");
        Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await photo.Content.ReadAsByteArrayAsync());

        // Still just one row: replacing never piles up old photos.
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await database.ProductImages.CountAsync(image => image.ProductId == _activeProductId));
    }

    [Fact]
    public async Task UploadPhoto_TwiceInARow_GetsANewVersionTimeEachTime()
    {
        // The website's photo link uses this time as its version and browsers cache it for days,
        // so a quick second upload must never reuse the first upload's time.
        using IServiceScope scope = _factory.Services.CreateScope();
        ProductImageRepository images = scope.ServiceProvider.GetRequiredService<ProductImageRepository>();

        ProductImage? first = await images.SaveAsync(_activeProductId, JpegBytes, "image/jpeg", CancellationToken.None);
        DateTime firstTime = first!.UpdatedAtUtc;
        ProductImage? second = await images.SaveAsync(_activeProductId, PngBytes, "image/png", CancellationToken.None);

        Assert.True(second!.UpdatedAtUtc > firstTime);

        // The time read back from the database matches what the save handed back.
        AppDbContext database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        ProductImage saved = await database.ProductImages.AsNoTracking()
            .SingleAsync(image => image.ProductId == _activeProductId);
        Assert.Equal(second.UpdatedAtUtc, saved.UpdatedAtUtc);
    }

    [Fact]
    public async Task UploadPhoto_ForRemovedProduct_StillWorks()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        using HttpResponseMessage upload = await UploadAsync(officer, _removedProductId, JpegBytes, "old.jpg");

        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_NotAPicture_Returns400WithPhotoMessage()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        // A text file renamed to .jpg: the bytes give it away.
        byte[] textBytes = "this is not a picture"u8.ToArray();
        using HttpResponseMessage upload = await UploadAsync(officer, _activeProductId, textBytes, "sneaky.jpg");

        await AssertPhotoProblemAsync(upload, ProductPhotoRules.WrongTypeMessage);
    }

    [Fact]
    public async Task UploadPhoto_TooBig_Returns400WithPhotoMessage()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        // A real JPEG start, then one byte over the limit.
        byte[] hugeBytes = new byte[ProductPhotoRules.MaxBytes + 1];
        JpegBytes.CopyTo(hugeBytes, 0);
        using HttpResponseMessage upload = await UploadAsync(officer, _activeProductId, hugeBytes, "huge.jpg");

        await AssertPhotoProblemAsync(upload, ProductPhotoRules.TooBigMessage);
    }

    [Fact]
    public async Task UploadPhoto_NoFile_Returns400WithPhotoMessage()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        using MultipartFormDataContent emptyForm = new();
        emptyForm.Add(new StringContent("nothing here"), "notes");
        using HttpResponseMessage upload = await officer.PutAsync($"/api/products/{_activeProductId}/photo", emptyForm);

        await AssertPhotoProblemAsync(upload, ProductPhotoRules.EmptyMessage);
    }

    [Fact]
    public async Task UploadPhoto_MissingProduct_Returns404()
    {
        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);

        using HttpResponseMessage upload = await UploadAsync(officer, 999, JpegBytes, "ghost.jpg");

        Assert.Equal(HttpStatusCode.NotFound, upload.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_NotSignedIn_Returns401()
    {
        using HttpClient shopper = _factory.CreateClient();

        using HttpResponseMessage upload = await UploadAsync(shopper, _activeProductId, JpegBytes, "jacket.jpg");

        Assert.Equal(HttpStatusCode.Unauthorized, upload.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_AsMember_Returns403()
    {
        using HttpClient member = _factory.CreateClient();
        await TestAccounts.SignInAsMemberAsync(member);

        using HttpResponseMessage upload = await UploadAsync(member, _activeProductId, JpegBytes, "jacket.jpg");

        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
    }

    // ---------- Viewing and the product list ----------

    [Fact]
    public async Task GetPhoto_NoUploadedPhoto_Returns404()
    {
        using HttpClient shopper = _factory.CreateClient();

        using HttpResponseMessage photo = await shopper.GetAsync($"/api/products/{_activeProductId}/photo");

        // 404 is the website's cue to fall back to the name-matched merch photos.
        Assert.Equal(HttpStatusCode.NotFound, photo.StatusCode);
    }

    [Fact]
    public async Task ListAndGet_SayWhenAProductHasAPhoto()
    {
        using HttpClient shopper = _factory.CreateClient();

        // Before any upload, nothing has a photo time.
        ProductDto? before = await shopper.GetFromJsonAsync<ProductDto>($"/api/products/{_activeProductId}");
        Assert.Null(before?.PhotoUpdatedAtUtc);

        using HttpClient officer = _factory.CreateClient();
        await TestAccounts.SignInAsOfficerAsync(_factory, officer);
        using HttpResponseMessage upload = await UploadAsync(officer, _activeProductId, JpegBytes, "jacket.jpg");

        // After the upload, both the list and the single product carry the time.
        List<ProductDto>? list = await shopper.GetFromJsonAsync<List<ProductDto>>("/api/products");
        ProductDto? after = await shopper.GetFromJsonAsync<ProductDto>($"/api/products/{_activeProductId}");

        Assert.NotNull(list);
        Assert.NotNull(list.Single(product => product.ProductId == _activeProductId).PhotoUpdatedAtUtc);
        Assert.NotNull(after?.PhotoUpdatedAtUtc);
    }

    // ---------- Helpers ----------

    /// <summary>Sends a file to PUT /api/products/{id}/photo the way the website does.</summary>
    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, int productId, byte[] fileBytes, string fileName)
    {
        MultipartFormDataContent form = new();
        ByteArrayContent file = new(fileBytes);

        // Claim JPEG every time: the API should trust the bytes, not this header.
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, ProductPhotoRules.FormFieldName, fileName);

        return client.PutAsync($"/api/products/{productId}/photo", form);
    }

    /// <summary>Checks for a 400 whose photo error is the expected message.</summary>
    private static async Task AssertPhotoProblemAsync(HttpResponseMessage response, string expectedMessage)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // Validation answers look like { "errors": { "photo": ["message"] } } (the API sends keys in camelCase).
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        string? photoMessage = body.GetProperty("errors").GetProperty("photo")[0].GetString();
        Assert.Equal(expectedMessage, photoMessage);
    }
}
