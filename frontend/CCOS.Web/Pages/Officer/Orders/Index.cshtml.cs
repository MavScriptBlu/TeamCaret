using System.Globalization;
using System.Net;
using System.Text.Json;
using CCOS.Shared;
using CCOS.Web.Pages.Events;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages.Officer.Orders;

/// <summary>The officer order list. The /Officer folder is protected by the Officer policy.</summary>
public sealed class IndexModel(OrdersApiClient ordersApi, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    public IReadOnlyList<OfficerOrderDto> Orders { get; private set; } = [];
    public bool LoadFailed { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Status = NormalizeStatus(Status);

        try
        {
            Orders = await ordersApi.ListAsync(Status, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "Couldn't load orders from CCOS.Api.");
            LoadFailed = true;
        }
    }

    public Task<IActionResult> OnPostPayAsync(
        int id,
        string? status,
        uint? rowVersion,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, OrderStatuses.Paid, status, rowVersion, cancellationToken);

    public Task<IActionResult> OnPostPickupAsync(
        int id,
        string? status,
        uint? rowVersion,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, OrderStatuses.PickedUp, status, rowVersion, cancellationToken);

    public Task<IActionResult> OnPostCancelAsync(
        int id,
        string? status,
        uint? rowVersion,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, OrderStatuses.Canceled, status, rowVersion, cancellationToken);

    public static string FormatOrderDate(DateTime orderDateUtc) =>
        ClubTime.ToClubTime(orderDateUtc).ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

    private async Task<IActionResult> ChangeStatusAsync(
        int id,
        string nextStatus,
        string? status,
        uint? rowVersion,
        CancellationToken cancellationToken)
    {
        string? filter = NormalizeStatus(status);
        if (id <= 0 || rowVersion is null)
        {
            TempData["OrderError"] = "The order could not be identified. Refresh the list and try again.";
            return RedirectToList(filter);
        }

        try
        {
            using HttpResponseMessage response = await ordersApi.ChangeStatusAsync(
                id,
                new ChangeOrderStatusRequest(nextStatus, rowVersion),
                cancellationToken);
            HandleStatusResponse(response, id, nextStatus);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "The order API could not be reached while changing order {OrderId} to {Status}", id, nextStatus);
            TempData["OrderError"] = "The orders API could not be reached. Please try again later.";
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "The order API request timed out while changing order {OrderId} to {Status}", id, nextStatus);
            TempData["OrderError"] = "The orders API request timed out. Please try again later.";
        }

        return RedirectToList(filter);
    }

    private void HandleStatusResponse(HttpResponseMessage response, int orderId, string nextStatus)
    {
        if (response.IsSuccessStatusCode)
        {
            TempData["OrderMessage"] = SuccessMessageFor(nextStatus);
            return;
        }

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            logger.LogInformation("Order {OrderId} status change to {Status} conflicted.", orderId, nextStatus);
            TempData["OrderError"] = "This order changed or that status change is not allowed. Refresh the list and try again.";
            return;
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            TempData["OrderError"] = "That order could not be found. Refresh the list and try again.";
            return;
        }

        logger.LogWarning("Failed to change order {OrderId} to {Status}. Status code: {StatusCode}", orderId, nextStatus, response.StatusCode);
        TempData["OrderError"] = "The order could not be updated. Please try again.";
    }

    private static string SuccessMessageFor(string status)
    {
        if (status == OrderStatuses.Paid)
        {
            return "Order marked as paid.";
        }

        if (status == OrderStatuses.PickedUp)
        {
            return "Order marked as picked up.";
        }

        if (status == OrderStatuses.Canceled)
        {
            return "Order canceled. Merchandise stock and event seats were returned; no payment refund was issued.";
        }

        throw new InvalidOperationException($"Unhandled order status: {status}.");
    }

    private IActionResult RedirectToList(string? status) =>
        RedirectToPage("/Officer/Orders/Index", new { status });

    private static string? NormalizeStatus(string? status) =>
        status == OrderStatuses.Pending
        || status == OrderStatuses.Paid
        || status == OrderStatuses.PickedUp
        || status == OrderStatuses.Canceled
            ? status
            : null;
}
