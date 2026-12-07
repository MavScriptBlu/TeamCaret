using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CCOS.Repositories;

/// <summary>
/// Places orders (CAR-91): merch and event tickets in one checkout. Prices come from the database,
/// merch stock goes down, seats are held through TicketBookingRepository, and one TicketRegistration
/// is saved per ticket. It's all one transaction, so if anything is out of stock or sold out,
/// nothing at all is saved. New orders are Pending: reserved online, paid in person.
/// </summary>
public sealed class OrderRepository(AppDbContext db, TicketBookingRepository ticketBookings)
{
    /// <summary>The status every new order starts in. An officer marks it paid later.</summary>
    public static readonly string PendingStatus = OrderStatuses.Pending;

    public async Task<IReadOnlyList<Order>> ListForOfficerAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        IQueryable<Order> orders = db.Orders
            .AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.OrderLines)
                .ThenInclude(line => line.TicketRegistrations)
                    .ThenInclude(registration => registration.Event);

        if (status is not null)
        {
            orders = orders.Where(order => order.Status == status);
        }

        return await orders
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.OrderId)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Changes an order's status if the transition and supplied row version are current.</summary>
    public async Task<OrderStatusChangeResult> ChangeStatusAsync(
        int orderId,
        string nextStatus,
        uint expectedRowVersion,
        CancellationToken cancellationToken)
    {
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        Order? order = await db.Orders
            .Include(candidate => candidate.Customer)
            .Include(candidate => candidate.OrderLines)
                .ThenInclude(line => line.TicketRegistrations)
                    .ThenInclude(registration => registration.Event)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order is null)
        {
            return new OrderStatusChangeResult(OrderStatusChangeOutcome.NotFound);
        }

        if (order.RowVersion != expectedRowVersion)
        {
            return new OrderStatusChangeResult(OrderStatusChangeOutcome.Conflict);
        }

        if (!order.TryTransitionTo(nextStatus))
        {
            return new OrderStatusChangeResult(OrderStatusChangeOutcome.InvalidTransition, order);
        }

        try
        {
            // Save inside the open transaction first: PostgreSQL's xmin rejects stale copies
            // before a cancellation can restore stock or release event seats.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new OrderStatusChangeResult(OrderStatusChangeOutcome.Conflict);
        }

        if (nextStatus == OrderStatuses.Canceled)
        {
            int ticketQuantity = await RestoreMerchandiseStockAsync(order.OrderLines, cancellationToken);
            int registrationCount = await db.TicketRegistrations
                .CountAsync(registration => registration.OrderLine.OrderId == orderId, cancellationToken);

            if (ticketQuantity != registrationCount)
            {
                throw new InvalidOperationException(
                    $"Order {orderId} has {ticketQuantity} ticket items but {registrationCount} ticket registrations. "
                    + "Cancellation was rolled back; check the order's ticket records.");
            }

            await ticketBookings.CancelOrderRegistrationsInCurrentTransactionAsync(
                orderId,
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new OrderStatusChangeResult(OrderStatusChangeOutcome.Updated, order);
    }

    // restore stock for merch items only, and return how many tickets were on the order
    private async Task<int> RestoreMerchandiseStockAsync(
        ICollection<OrderLine> orderLines,
        CancellationToken cancellationToken)
    {
        List<(int ProductId, int Quantity)> groupedLines = orderLines
            .GroupBy(line => line.ProductId)
            .Select(group => (group.Key, group.Aggregate(0, (total, line) => total + line.Quantity)))
            .ToList();

        if (groupedLines.Count == 0)
        {
            return 0;
        }

        int[] productIds = groupedLines.Select(line => line.ProductId).ToArray();
        Dictionary<int, bool> ticketProducts = await db.Products
            .IgnoreQueryFilters()
            .Where(product => productIds.Contains(product.ProductId))
            .Select(product => new { product.ProductId, IsTicket = product is TicketType })
            .ToDictionaryAsync(product => product.ProductId, product => product.IsTicket, cancellationToken);

        if (ticketProducts.Count != groupedLines.Count)
        {
            throw new InvalidOperationException("An order item no longer has a product record. Cancellation was rolled back.");
        }

        int ticketQuantity = 0;
        foreach ((int productId, int quantity) in groupedLines)
        {
            if (ticketProducts[productId])
            {
                ticketQuantity = checked(ticketQuantity + quantity);
                continue;
            }

            int maxStockBeforeRestore = int.MaxValue - quantity;
            int updated = await db.Products
                .IgnoreQueryFilters()
                .Where(product => product.ProductId == productId
                    && !(product is TicketType)
                    && product.StockQuantity <= maxStockBeforeRestore)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        product => product.StockQuantity,
                        product => product.StockQuantity + quantity),
                    cancellationToken);

            if (updated != 1)
            {
                throw new InvalidOperationException(
                    $"Stock for product {productId} could not be restored. Cancellation was rolled back.");
            }
        }

        return ticketQuantity;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // A customer's orders (CAR-95)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Every order one customer placed, newest first, with its lines and each ticket line's
    /// registrations (so the caller knows which event a ticket is for). Read only.
    /// </summary>
    /// <param name="customerId">Whose orders (from their login). Nobody else's orders are ever returned.</param>
    /// <param name="cancellationToken">Lets the caller stop the work early.</param>
    public Task<List<Order>> ListForCustomerAsync(int customerId, CancellationToken cancellationToken) =>
        db.Orders
            .AsNoTracking()
            .Where(order => order.CustomerId == customerId)
            .Include(order => order.OrderLines)
                .ThenInclude(line => line.TicketRegistrations)
                    .ThenInclude(registration => registration.Event)
            .AsSplitQuery()
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.OrderId)
            .ToListAsync(cancellationToken);

    // ─────────────────────────────────────────────────────────────────────────
    // Place an order
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Places one order for a customer. Lines for the same product are added together first.
    /// Returns Placed with the saved order, or ItemUnavailable / MembersOnly naming the item that
    /// stopped it (and then nothing was saved).
    /// </summary>
    /// <param name="customerId">Who is ordering (from their login).</param>
    /// <param name="isCurrentMember">True when they're a current member today: member prices and members-only tickets.</param>
    /// <param name="lines">Product or ticket type ids and how many of each. Must not be empty.</param>
    /// <param name="cancellationToken">Lets the caller stop the work early.</param>
    public async Task<PlaceOrderResult> PlaceOrderAsync(
        int customerId,
        bool isCurrentMember,
        IEnumerable<OrderRequestLine> lines,
        CancellationToken cancellationToken)
    {
        // ---- Check the request ----
        List<OrderRequestLine> mergedLines = MergeAndCheckLines(lines);

        // ---- Look everything up and price it ----
        DateTime nowUtc = DateTime.UtcNow;
        PricingResult pricing = await PriceLinesAsync(mergedLines, isCurrentMember, nowUtc, cancellationToken);
        if (pricing.Refusal is not null)
        {
            return pricing.Refusal;
        }

        // ---- Hold the stock and seats, then save (all or nothing) ----
        // A caller that already opened a transaction (an RSVP, CAR-94) keeps it, and commits or
        // rolls back itself. Otherwise this order gets its own.
        await using IDbContextTransaction? transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // Disposing the transaction without committing rolls back anything held before a refusal.
        PlaceOrderResult? holdRefusal = await TryTakeAllStockAsync(pricing.Lines, cancellationToken)
            ?? await TryReserveAllSeatsAsync(pricing.Lines, cancellationToken);
        if (holdRefusal is not null)
        {
            return holdRefusal;
        }

        Order order = BuildOrder(customerId, pricing.Lines, nowUtc);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return PlaceOrderResult.Placed(order);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Place an order: the steps
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Adds up lines for the same product (same product twice in one request becomes one line) and
    /// throws when the request is empty or has a zero or negative id or quantity.
    /// </summary>
    /// <param name="lines">The lines exactly as the caller sent them.</param>
    private static List<OrderRequestLine> MergeAndCheckLines(IEnumerable<OrderRequestLine> lines)
    {
        List<OrderRequestLine> mergedLines = lines
            .GroupBy(line => line.ProductId)
            .Select(group => new OrderRequestLine(group.Key, group.Sum(line => line.Quantity)))
            .ToList();

        if (mergedLines.Count == 0)
        {
            throw new ArgumentException("An order needs at least one line.", nameof(lines));
        }

        if (mergedLines.Any(line => line.ProductId <= 0 || line.Quantity <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(lines), "Product ids and quantities must be positive.");
        }

        return mergedLines;
    }

    /// <summary>
    /// Looks up every product (and each ticket's event) and gives back the priced lines, or the
    /// refusal for the first item that can't be sold: removed, not on sale, or members only.
    /// Read only, nothing is held yet.
    /// </summary>
    private async Task<PricingResult> PriceLinesAsync(
        List<OrderRequestLine> mergedLines,
        bool isCurrentMember,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        Dictionary<int, Product> productsById = await LoadProductsAsync(mergedLines, cancellationToken);
        Dictionary<int, Event> eventsById = await LoadTicketEventsAsync(productsById.Values, cancellationToken);
        List<PricedLine> pricedLines = [];

        foreach (OrderRequestLine line in mergedLines)
        {
            if (!productsById.TryGetValue(line.ProductId, out Product? product))
            {
                // Say the item's name, not its raw id, so the customer knows which cart line to fix.
                string removedMessage = await DescribeRemovedItemAsync(line.ProductId, cancellationToken);
                return PricingResult.Refused(PlaceOrderResult.Unavailable(line.ProductId, removedMessage));
            }

            TicketCheck ticketCheck = product is TicketType ticketType
                ? CheckTicket(ticketType, eventsById, isCurrentMember, nowUtc)
                : TicketCheck.NotATicket;
            if (ticketCheck.Refusal is not null)
            {
                return PricingResult.Refused(ticketCheck.Refusal);
            }

            pricedLines.Add(new PricedLine(product, ticketCheck.Event, line.Quantity, PriceFor(product, isCurrentMember)));
        }

        return PricingResult.Priced(pricedLines);
    }

    /// <summary>
    /// The products on the order by id. The Products query filter skips deactivated products, so
    /// those are just missing from the result.
    /// </summary>
    private Task<Dictionary<int, Product>> LoadProductsAsync(
        List<OrderRequestLine> mergedLines,
        CancellationToken cancellationToken)
    {
        List<int> productIds = mergedLines.Select(line => line.ProductId).ToList();
        return db.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.ProductId))
            .ToDictionaryAsync(product => product.ProductId, cancellationToken);
    }

    /// <summary>
    /// The events behind the ticket types on the order by id (members-only, start time, and the
    /// name for messages). Merch has no event, so it's skipped.
    /// </summary>
    private Task<Dictionary<int, Event>> LoadTicketEventsAsync(
        IEnumerable<Product> products,
        CancellationToken cancellationToken)
    {
        List<int> eventIds = products
            .OfType<TicketType>()
            .Where(ticketType => ticketType.EventId is not null)
            .Select(ticketType => ticketType.EventId!.Value)
            .Distinct()
            .ToList();

        return db.Events
            .AsNoTracking()
            .Where(@event => eventIds.Contains(@event.EventId))
            .ToDictionaryAsync(@event => @event.EventId, cancellationToken);
    }

    /// <summary>
    /// Checks one ticket type: its event has to exist, be active, not have started yet, and be open
    /// to this customer. Gives back the event, or the refusal that stops the order.
    /// </summary>
    private static TicketCheck CheckTicket(
        TicketType ticketType,
        Dictionary<int, Event> eventsById,
        bool isCurrentMember,
        DateTime nowUtc)
    {
        Event? ticketEvent = null;

        // A ticket with no event, or for a removed or already-started event, can't be sold.
        if (ticketType.EventId is null
            || !eventsById.TryGetValue(ticketType.EventId.Value, out ticketEvent)
            || !ticketEvent.IsActive
            || ticketEvent.StartsAtUtc <= nowUtc)
        {
            return TicketCheck.Refused(PlaceOrderResult.Unavailable(
                ticketType.ProductId,
                $"Tickets for {ticketEvent?.Name ?? ticketType.Name} aren't on sale anymore."));
        }

        // Members-only events stay members-only, even if someone types the id in by hand.
        if (ticketEvent.MembersOnly && !isCurrentMember)
        {
            return TicketCheck.Refused(PlaceOrderResult.MembersOnlyRefused(
                ticketType.ProductId,
                $"{ticketEvent.Name} is for current club members only."));
        }

        return TicketCheck.Allowed(ticketEvent);
    }

    /// <summary>
    /// Takes the merch stock down one product at a time, lowest id first, so two orders always lock
    /// products in the same order and can't block each other. Null when it all fit, otherwise the
    /// refusal for the first product that ran short. Run it inside the order's transaction.
    /// </summary>
    private async Task<PlaceOrderResult?> TryTakeAllStockAsync(
        List<PricedLine> pricedLines,
        CancellationToken cancellationToken)
    {
        foreach (PricedLine merchLine in pricedLines.Where(line => line.Event is null).OrderBy(line => line.Product.ProductId))
        {
            bool reserved = await TryTakeStockAsync(merchLine.Product.ProductId, merchLine.Quantity, cancellationToken);
            if (!reserved)
            {
                return PlaceOrderResult.Unavailable(
                    merchLine.Product.ProductId,
                    $"{merchLine.Product.Name} doesn't have {merchLine.Quantity} left in stock.");
            }
        }

        return null;
    }

    /// <summary>
    /// Holds the seats for every event on the order with one UPDATE, or none of them. Null when
    /// there's room (or no tickets at all), otherwise the refusal naming the sold-out ticket line.
    /// Run it inside the order's transaction.
    /// </summary>
    private async Task<PlaceOrderResult?> TryReserveAllSeatsAsync(
        List<PricedLine> pricedLines,
        CancellationToken cancellationToken)
    {
        List<EventTicketReservation> seatRequests = pricedLines
            .Where(line => line.Event is not null)
            .Select(line => new EventTicketReservation(line.Event!.EventId, line.Quantity))
            .ToList();

        if (seatRequests.Count == 0)
        {
            return null;
        }

        try
        {
            await ticketBookings.ReserveTicketsForOrderAsync(seatRequests, cancellationToken);
            return null;
        }
        catch (SoldOutException soldOut)
        {
            // Name the ticket line for that event so the customer knows which one to fix.
            PricedLine soldOutLine = pricedLines.First(line => line.Event?.EventId == soldOut.EventId);
            return PlaceOrderResult.Unavailable(
                soldOutLine.Product.ProductId,
                $"{soldOutLine.Event!.Name} doesn't have enough seats left for this order.");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// What one costs for this customer: the member price for current members when it's lower,
    /// otherwise the regular price. Same rule as the cart's price tags (CAR-78, CAR-92).
    /// </summary>
    public static decimal PriceFor(Product product, bool isCurrentMember) =>
        isCurrentMember && product.MemberPrice < product.Price ? product.MemberPrice : product.Price;

    /// <summary>
    /// The sentence for an item that isn't for sale anymore (deactivated, or never existed). Uses
    /// the item's name, or its event's name for a ticket, so the customer never sees a raw id.
    /// </summary>
    private async Task<string> DescribeRemovedItemAsync(int productId, CancellationToken cancellationToken)
    {
        // The normal query skips deactivated products, so peek past the filter just to get the name.
        Product? removedProduct = await db.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

        if (removedProduct is null)
        {
            // Nothing by that id at all (maybe a hand-made request), so there's no name to show.
            return "One of the items in your cart isn't for sale anymore. Take it out of your cart and try again.";
        }

        // A removed ticket type reads better as its event ("Tickets for CTF Night") than "General".
        if (removedProduct is TicketType removedTicket && removedTicket.EventId is not null)
        {
            string? eventName = await db.Events
                .AsNoTracking()
                .Where(@event => @event.EventId == removedTicket.EventId.Value)
                .Select(@event => @event.Name)
                .FirstOrDefaultAsync(cancellationToken);

            return $"Tickets for {eventName ?? removedProduct.Name} aren't on sale anymore.";
        }

        return $"{removedProduct.Name} isn't for sale anymore. Take it out of your cart and try again.";
    }

    /// <summary>
    /// Takes merch out of stock with one conditional UPDATE, so two buyers can't both get the last
    /// one: the stock check and the change happen together in the database. False when there isn't
    /// enough left (or the product was deactivated in the meantime).
    /// </summary>
    private async Task<bool> TryTakeStockAsync(int productId, int quantity, CancellationToken cancellationToken)
    {
        int changedRows = await db.Products
            .Where(product => product.ProductId == productId && product.StockQuantity >= quantity)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(product => product.StockQuantity, product => product.StockQuantity - quantity),
                cancellationToken);

        return changedRows == 1;
    }

    /// <summary>
    /// Builds the order with its lines and one TicketRegistration per ticket. Names and prices are
    /// copied onto the lines, so later product edits never change this order. An order that costs
    /// nothing (a free RSVP) starts as Paid, since there's nothing to pay at the table. Anything
    /// else starts as Pending until an officer marks it paid.
    /// </summary>
    private static Order BuildOrder(int customerId, IReadOnlyList<PricedLine> pricedLines, DateTime nowUtc)
    {
        decimal totalAmount = pricedLines.Sum(line => line.UnitPrice * line.Quantity);
        Order order = new()
        {
            CustomerId = customerId,
            OrderDate = nowUtc,
            Status = totalAmount == 0m ? OrderStatuses.Paid : PendingStatus,
            TotalAmount = totalAmount,
        };

        foreach (PricedLine pricedLine in pricedLines)
        {
            OrderLine orderLine = new()
            {
                ProductId = pricedLine.Product.ProductId,
                Quantity = pricedLine.Quantity,
                UnitPrice = pricedLine.UnitPrice,
                ProductNameSnapshot = pricedLine.Product.Name,
            };
            order.OrderLines.Add(orderLine);

            // One registration row per seat, so each ticket can be checked in or canceled on its own.
            if (pricedLine.Event is not null)
            {
                for (int ticketNumber = 0; ticketNumber < pricedLine.Quantity; ticketNumber++)
                {
                    orderLine.TicketRegistrations.Add(new TicketRegistration
                    {
                        EventId = pricedLine.Event.EventId,
                        TicketTypeId = pricedLine.Product.ProductId,
                        Status = RegistrationStatus.Purchased,
                        CreatedAtUtc = nowUtc,
                    });
                }
            }
        }

        return order;
    }

    /// <summary>One checked line: what it is, its event for tickets, how many, and the price per item.</summary>
    private sealed record PricedLine(Product Product, Event? Event, int Quantity, decimal UnitPrice);

    /// <summary>What pricing the order gave back: every line priced, or the refusal that stops it.</summary>
    private sealed record PricingResult(List<PricedLine> Lines, PlaceOrderResult? Refusal)
    {
        /// <summary>Every line checked out, here they are with their prices.</summary>
        public static PricingResult Priced(List<PricedLine> lines) => new(lines, null);

        /// <summary>One item can't be sold, so the order stops here.</summary>
        public static PricingResult Refused(PlaceOrderResult refusal) => new([], refusal);
    }

    /// <summary>What checking one line as a ticket gave back: its event, or the refusal that stops the order.</summary>
    private sealed record TicketCheck(Event? Event, PlaceOrderResult? Refusal)
    {
        /// <summary>Merch: no event to check, nothing to refuse.</summary>
        public static TicketCheck NotATicket { get; } = new(null, null);

        /// <summary>The ticket can be sold, and this is its event.</summary>
        public static TicketCheck Allowed(Event ticketEvent) => new(ticketEvent, null);

        /// <summary>The ticket can't be sold to this customer right now.</summary>
        public static TicketCheck Refused(PlaceOrderResult refusal) => new(null, refusal);
    }
}

public enum OrderStatusChangeOutcome
{
    Updated,
    NotFound,
    InvalidTransition,
    Conflict,
}

public sealed record OrderStatusChangeResult(OrderStatusChangeOutcome Outcome, Order? Order = null);

/// <summary>
/// One line handed to OrderRepository.PlaceOrderAsync: a product or ticket type id and how many.
/// </summary>
/// <param name="ProductId">The merch product id or ticket type id.</param>
/// <param name="Quantity">How many. More than zero.</param>
public sealed record OrderRequestLine(int ProductId, int Quantity);
