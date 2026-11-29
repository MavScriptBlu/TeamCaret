using CCOS.Shared;

namespace CCOS.Web.Services;

/// <summary>Calls the officer order endpoints in CCOS.Api.</summary>
public sealed class OrdersApiClient(HttpClient http)
{
    public Task<IReadOnlyList<OfficerOrderDto>> ListAsync(CancellationToken cancellationToken) =>
        ListAsync(null, cancellationToken);

    public Task<IReadOnlyList<OfficerOrderDto>> ListAsync(string? status) =>
        ListAsync(status, CancellationToken.None);

    public async Task<IReadOnlyList<OfficerOrderDto>> ListAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        string path = string.IsNullOrEmpty(status)
            ? "api/orders"
            : $"api/orders?status={Uri.EscapeDataString(status)}";

        return await http.GetFromJsonAsync<List<OfficerOrderDto>>(path, cancellationToken) ?? [];
    }

    public Task<HttpResponseMessage> ChangeStatusAsync(
        int orderId,
        ChangeOrderStatusRequest request,
        CancellationToken cancellationToken = default) =>
        http.PutAsJsonAsync($"api/orders/{orderId}/status", request, cancellationToken);
}
