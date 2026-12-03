using System.Net;
using System.Net.Http.Headers;
using CCOS.Web.Pages.Products;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Contrib.HttpClient;

namespace CCOS.Web.Tests.Pages.Products;

/// <summary>CAR-111: /Products/Photo/{id} hands back the uploaded photo from the API.</summary>
public class PhotoModelTests
{
    private readonly Mock<HttpMessageHandler> _handlerMock = new();
    private readonly PhotoModel _model;

    public PhotoModelTests()
    {
        HttpClient httpClient = _handlerMock.CreateClient();
        httpClient.BaseAddress = new Uri("http://localhost");
        _model = new PhotoModel(new ProductsApiClient(httpClient), Mock.Of<ILogger<PhotoModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task OnGetAsync_UploadedPhoto_SendsTheFileWithItsType()
    {
        byte[] pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/products/7/photo")
            .ReturnsResponse(HttpStatusCode.OK, pngBytes, configure: response =>
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png"));

        IActionResult result = await _model.OnGetAsync(7, CancellationToken.None);

        FileContentResult file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(pngBytes, file.FileContents);
        Assert.Contains("max-age", _model.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task OnGetAsync_NoUploadedPhoto_Returns404()
    {
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/products/7/photo")
            .ReturnsResponse(HttpStatusCode.NotFound);

        IActionResult result = await _model.OnGetAsync(7, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task OnGetAsync_ApiDown_Returns503()
    {
        _handlerMock.SetupAnyRequest().ThrowsAsync(new HttpRequestException("API is down"));

        IActionResult result = await _model.OnGetAsync(7, CancellationToken.None);

        StatusCodeResult status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, status.StatusCode);
    }
}
