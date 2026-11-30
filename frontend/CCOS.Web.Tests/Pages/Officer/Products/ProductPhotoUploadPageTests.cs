using System.Net;
using CCOS.Shared;
using CCOS.Web.Pages.Officer.Products;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Contrib.HttpClient;

namespace CCOS.Web.Tests.Pages.Officer.Products;

/// <summary>
/// CAR-111: picking a photo on Create and Edit product. The photo is checked on the website
/// first, then sent to the API after the product itself saves.
/// </summary>
public class ProductPhotoUploadPageTests
{
    // ---------- Shared setup ----------

    private const string ApiAddress = "http://localhost";
    private const int ProductId = 7;

    // A tiny file that starts like a real JPEG.
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    private readonly Mock<HttpMessageHandler> _handlerMock = new();
    private readonly ProductsApiClient _productsApi;

    public ProductPhotoUploadPageTests()
    {
        HttpClient httpClient = _handlerMock.CreateClient();
        httpClient.BaseAddress = new Uri(ApiAddress);
        _productsApi = new ProductsApiClient(httpClient);
    }

    /// <summary>A form-ready product with the given photo picked.</summary>
    private static ProductInput MakeInput(IFormFile? photo) => new()
    {
        Category = "Swag",
        Name = "Club Lanyard",
        Description = "Keeps your badge handy",
        Price = 5m,
        MemberPrice = 4m,
        StockQuantity = 20,
        Photo = photo
    };

    /// <summary>A file the way the browser would send it from the photo box.</summary>
    private static FormFile MakeFile(byte[] content, string fileName) =>
        new(new MemoryStream(content), 0, content.Length, "Input.Photo", fileName);

    /// <summary>Real TempData, so the tests can read back the messages the pages leave.</summary>
    private static TempDataDictionary MakeTempData() =>
        new(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

    /// <summary>The product the API answers with after a create or update.</summary>
    private static ProductDto SavedProduct() =>
        new(ProductId, "Swag", "Club Lanyard", "Keeps your badge handy", 5m, 4m, 20, true);

    private CreateModel MakeCreateModel(IFormFile? photo) =>
        new(_productsApi, Mock.Of<ILogger<CreateModel>>())
        {
            Input = MakeInput(photo),
            TempData = MakeTempData()
        };

    private EditModel MakeEditModel(IFormFile? photo) =>
        new(_productsApi, Mock.Of<ILogger<EditModel>>())
        {
            Input = MakeInput(photo),
            TempData = MakeTempData(),
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };

    private void SetupCreateWorks() =>
        _handlerMock.SetupRequest(HttpMethod.Post, $"{ApiAddress}/api/products")
            .ReturnsJsonResponse(HttpStatusCode.Created, SavedProduct());

    private void SetupUpdateWorks() =>
        _handlerMock.SetupRequest(HttpMethod.Put, $"{ApiAddress}/api/products/{ProductId}")
            .ReturnsJsonResponse(HttpStatusCode.OK, SavedProduct());

    private void SetupPhotoUpload(HttpStatusCode statusCode) =>
        _handlerMock.SetupRequest(HttpMethod.Put, $"{ApiAddress}/api/products/{ProductId}/photo")
            .ReturnsResponse(statusCode);

    private void VerifyPhotoUploads(Times times) =>
        _handlerMock.VerifyRequest(HttpMethod.Put, $"{ApiAddress}/api/products/{ProductId}/photo", times);

    // ---------- Create product ----------

    [Fact]
    public async Task Create_WithPhoto_SavesTheProductThenUploadsThePhoto()
    {
        SetupCreateWorks();
        SetupPhotoUpload(HttpStatusCode.NoContent);
        CreateModel model = MakeCreateModel(MakeFile(JpegBytes, "lanyard.jpg"));

        IActionResult result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<RedirectToPageResult>(result);
        VerifyPhotoUploads(Times.Once());
        Assert.Null(model.TempData["ProductPhotoError"]);
    }

    [Fact]
    public async Task Create_WithoutPhoto_NeverCallsTheUpload()
    {
        SetupCreateWorks();
        CreateModel model = MakeCreateModel(photo: null);

        IActionResult result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<RedirectToPageResult>(result);
        VerifyPhotoUploads(Times.Never());
    }

    [Fact]
    public async Task Create_NotAPicture_ShowsThePhotoMessageAndSavesNothing()
    {
        CreateModel model = MakeCreateModel(MakeFile("not a photo"u8.ToArray(), "notes.jpg"));

        IActionResult result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(ProductPhotoRules.WrongTypeMessage, model.ModelState[ProductPhotoUpload.FieldKey]!.Errors[0].ErrorMessage);
        _handlerMock.VerifyAnyRequest(Times.Never());
    }

    [Fact]
    public async Task Create_PhotoTooBig_ShowsThePhotoMessageAndSavesNothing()
    {
        byte[] tooBig = new byte[ProductPhotoRules.MaxBytes + 1];
        JpegBytes.CopyTo(tooBig, 0);
        CreateModel model = MakeCreateModel(MakeFile(tooBig, "huge.jpg"));

        IActionResult result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(ProductPhotoRules.TooBigMessage, model.ModelState[ProductPhotoUpload.FieldKey]!.Errors[0].ErrorMessage);
        _handlerMock.VerifyAnyRequest(Times.Never());
    }

    [Fact]
    public async Task Create_PhotoUploadFails_StillGoesToTheListWithAPhotoMessage()
    {
        // The product saved, so the officer lands on the list and is told to add the photo from Edit.
        SetupCreateWorks();
        SetupPhotoUpload(HttpStatusCode.InternalServerError);
        CreateModel model = MakeCreateModel(MakeFile(JpegBytes, "lanyard.jpg"));

        IActionResult result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Club Lanyard was added successfully", model.TempData["ProductCreated"]);
        string? photoError = model.TempData["ProductPhotoError"] as string;
        Assert.NotNull(photoError);
        Assert.Contains("Open Edit", photoError);
    }

    // ---------- Edit product ----------

    [Fact]
    public async Task Edit_WithPhoto_SavesTheChangesThenReplacesThePhoto()
    {
        SetupUpdateWorks();
        SetupPhotoUpload(HttpStatusCode.NoContent);
        EditModel model = MakeEditModel(MakeFile(JpegBytes, "new-lanyard.jpg"));

        IActionResult result = await model.OnPostAsync(ProductId, CancellationToken.None);

        Assert.IsType<RedirectToPageResult>(result);
        VerifyPhotoUploads(Times.Once());
    }

    [Fact]
    public async Task Edit_WithoutPhoto_KeepsTheCurrentPhoto()
    {
        SetupUpdateWorks();
        EditModel model = MakeEditModel(photo: null);

        IActionResult result = await model.OnPostAsync(ProductId, CancellationToken.None);

        Assert.IsType<RedirectToPageResult>(result);
        VerifyPhotoUploads(Times.Never());
    }

    [Fact]
    public async Task Edit_NotAPicture_ShowsThePhotoMessageAndSavesNothing()
    {
        EditModel model = MakeEditModel(MakeFile("not a photo"u8.ToArray(), "notes.png"));

        IActionResult result = await model.OnPostAsync(ProductId, CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(ProductPhotoRules.WrongTypeMessage, model.ModelState[ProductPhotoUpload.FieldKey]!.Errors[0].ErrorMessage);
        _handlerMock.VerifyAnyRequest(Times.Never());
    }

    [Fact]
    public async Task Edit_PhotoUploadFails_StaysOnTheFormWithAPhotoMessage()
    {
        SetupUpdateWorks();
        SetupPhotoUpload(HttpStatusCode.InternalServerError);
        EditModel model = MakeEditModel(MakeFile(JpegBytes, "new-lanyard.jpg"));

        IActionResult result = await model.OnPostAsync(ProductId, CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(EditModel.PhotoNotSavedMessage, model.ModelState[ProductPhotoUpload.FieldKey]!.Errors[0].ErrorMessage);
    }
}
