# Changelog

Database and design decisions, newest first.

## 2026-12-07 · Sample logins follow the password setting

- The sample logins on the Azure demo site turned down the password in `SampleAccounts__Password`. The accounts were there (the API found them and bumped their failed-try count), but their password got saved once, the day they were made, from whatever the setting said back then. Changing the setting later did nothing.
- Decision: every time the seeder runs with the password set (Development, or `Database__SeedSampleData` on a hosted site), it checks the four sample logins and saves the current password on any that don't match. It also clears their failed tries and lockout and gives them a new security stamp, so sign-ins made with the old password stop working.
- Only `officer@`, `member@`, `guest@` and `advisor@ccos.test` are ever touched, and only when the saved password doesn't match. A normal restart changes nothing. The log says which logins got updated, never the password.
- Same heads up as before: these logins work on the public demo site, so turn `Database__SeedSampleData` off before a real launch.
- Tests: `DevelopmentDataTests` seeds with one password then another and checks all four logins open with the new one, failed tries and lockout get cleared, a restart with the same password leaves them alone, and a real account with the same password isn't touched.

## 2026-12-04 · CAR-97 attendee quantities

- Who's coming groups live tickets into one row per customer, purchase-time ticket name and order status, with a `quantity` in the attendee response. Different statuses for the same customer and ticket type remain separate rows; canceled registrations and registrations on canceled orders stay excluded.
- Grouping uses the stable customer ID, not the display name. The response adds no personal data beyond the attendee name already shown to officers.
- The Manage events "X of Y going" count still counts live ticket registrations, using the same rule as the attendee list. The attendee page sums row quantities for its ticket total.
- Tests cover grouped quantities, different ticket types and statuses, customers with matching names, cancellation, and equality between the quantity sum and the Manage events count. SQLite successfully translates the grouped query.
## 2026-12-03 · CAR-118 Friendly not-found and error pages, matching empty states

- Not found, "the club's system isn't reachable" and the crash page now use the same centered card as the empty cart and My orders: an icon, a heading, one line on what to try, and buttons to Shop merch or See events.
- Decision: one shared `.empty-state` style in `site.css` instead of a copy per page. A missing event, a missing venue and an empty Who's coming list use it too, each with a button back to the right list.
- The crash page shows no technical details. It only keeps the lookup code, worded as something to share with an officer.
- The short "nothing here" boxes (`.events-empty`, `.products-empty`) got the same card look, with rgb colors instead of hex.

## 2026-12-02 · Event banners

- Events showed the same gray box with a calendar icon where a picture should be. Now every event card, event page, News card and the officer Manage events list shows a banner in the club colors.
- Decision: SVG illustrations, not photos, since the club has no event photos yet. Six banners in `wwwroot/Images/Events/`: capture the flag, Linux workshop, hackathon, career night, a club meetup fallback, and club news.
- Decision: no database change. Like the merch photos, `Services/EventImages.cs` matches whole words in the event name. Unlike merch, an event with no match still gets the club meetup banner, so no event shows the empty box. "Cyber" isn't a CTF word because it's in the club name. See `docs/frontend/README.md` (Event banners).
- `ProductPhotos.SplitIntoWords` is `internal` now so both lookups split names the same way.
- Still no picture: the Study Guide and Old Mug products. They need real photos.
- Tests: `EventImagesTests` checks each sample event gets its banner, the fallback (including a "Cyber Cougars" name), first rule wins, case doesn't matter, and every banner file is really in `wwwroot`.

## 2026-12-01 · CAR-122 Who removed or canceled something, and when

- Asked for by Jason. Products, events and venues save who removed them and when (`RemovedByName`, `RemovedAtUtc`), and restoring clears it. Orders save who last changed the status and when (`StatusChangedByName`, `StatusChangedAtUtc`), whether an officer marked it paid or picked up or canceled it, or a member canceled a free RSVP.
- It's the small version: the latest action only, not a full history. The name is saved as it was then, so it still reads right if the account changes later.
- `AppDbContext` fills these in on save (`RecordWhoDidIt`), so every way something gets removed, restored or changed is covered without each repository having to remember. It gets the person from `IActorName`, which the API reads from the sign-in: `AppUserClaimsPrincipalFactory` adds the person's first and last name to it, and a sign-in from before this change falls back to the email.
- Migration `AddRemovedByAndStatusChangedBy`: eight new optional columns, so existing rows stay as they are (they show no name).
- Officer pages show it: "Removed by Officer Sample · Dec 1, 2026 3:12 PM" on removed products, events and venues, and "Marked paid by …", "Marked picked up by …" or "Canceled by …" on order cards.

## 2026-11-30 · CAR-107 Checkout never orders a quantity the buyer didn't see

- Found in the Sprint 6 walkthrough: when an officer lowered stock while a buyer was checking out with the max, the order could go through at the lower quantity without the buyer noticing.
- Place order now sends back the quantities the checkout page showed (`Seen`). If the cart doesn't match them anymore (lowered in another tab, or when the cart was checked again), nothing is ordered and the page shows the cart again with "Your cart changed since you last looked". The check before ordering that lowers the cart and stops still runs too.
- A line that was lowered is marked on the checkout page itself ("Changed from 12 to 5: that's all that's left."), not only in the note at the top (`CartLine.LoweredFrom`).
- Tests: a lowered line is marked, and Place order with quantities the page didn't show is shown again instead of ordered.
## 2026-11-30 · CAR-106 Too many in the Qty box lowers to the max

- The Qty boxes on the product page, the event page and the Cart have no HTML `max` anymore. With one, typing more than what's left made the browser block the form with its own pop-up, so the cart's lowering message (CAR-92, CAR-103) never showed. Now the server lowers the quantity to what's left (or 100) and says why, for example "Only 12 left, so your cart has 12." `min` stays, and the server still checks every quantity.

## 2026-11-29 · Merch photos

- The store finally has real Cyber Cougars merch photos instead of the gray placeholder icon: hoodie, logo close up, stickers, notebook, tumbler and hat. They show on the product cards (Merch and Search), the product page and the officer product list.
- The lineup photo (all the merch on one desk) is the banner across the top of `/Products`. It's the "real photo" the CAR-75 note said the first wireframe's banner was waiting on, and it's kept short so the products still show without much scrolling.
- Decision: no database change. Products don't have an image field yet, so `Services/ProductPhotos.cs` matches whole words in the product name ("hoodie", "hat", "sticker" and so on) to a photo. A product an officer adds later, like "Test Cap", still gets a photo. No match keeps the placeholder. See `docs/frontend/README.md` (Merch photos) for the full word list.
- The hoodie page shows the logo close up as a second photo. Products with one photo skip the empty thumbnail row; products with no photo keep the old placeholder boxes.
- Photos were shrunk from about 5.6 MB total to about 670 KB (JPEG, 800-1600px wide) and live in `wwwroot/Images/Merch/`.
- Sample data: added Club Notebook, Club Tumbler and Club Hat (all Swag) after Old Mug, so IDs 1-5 don't move. Their prices are sample numbers. Seeding only runs on an empty database, so run `task reset` to see them locally. The QA checklist (CAR-15) now lists 8 sample products.
- Tests: `ProductPhotosTests` checks every sample product gets its photo, "Sweatshirt" gets the hoodie and not the shirt, case doesn't matter, "Chatbot" doesn't count as a hat, unmatched names get nothing, and every photo file is really in `wwwroot`.
## 2026-11-29 · Codacy cleanup for the cart and checkout (Dev to main)

- The Dev to main merge (#231) showed Codacy issues in the CAR-92/CAR-93 cart code that came before the stricter rules. Cleaned up without changing what anyone sees:
  - `CartMessages`, `CartSession.Key` and `SiteNav.CartHref` are static read-only properties instead of public constants.
  - `cart.css` and `site.css` use `rgb()` instead of hex colors. The class names are kebab-case: `cart-flash--error` became `cart-flash-error` and `cart-button--quiet` became `cart-button-quiet` (pages updated), and the price tag's `price-tag--large` and `price-tag-amount--member` became `price-tag-large` and `price-tag-amount-member` (CAR-78). No class in the site's own CSS uses `--` anymore. Media queries use range notation (`width <= 900px`), and no rule packs several declarations on one line.
  - The ticket Add to cart handler on the event page is smaller. It uses the same event load as RSVP, and the "why not" checks moved into `WhyNotAdded`.

## 2026-11-29 · CAR-97 Officer event attendees

- Manage events shows each event's live seat count as "X of Y going" and links to its Who's coming page. Capacity comes from `TicketCapacity`; going counts one registration per seat.
- Added officer-protected `GET /api/events/officer/{id}/attendees`, returning attendee name, purchase-time ticket name and order status. Canceled registrations and registrations on canceled orders are excluded; inactive events remain visible to officers, and an event with no attendees returns an empty list.
- The officer event-list response carries a grouped count using the same live-registration rule as the attendee list. Public event endpoints and their response contracts are unchanged; attendee names stay officer-only.
- Added the Officer page with alphabetical attendee sorting, readable order-status labels, an empty state, a 404 for an unknown event, and friendly API-unavailable feedback. Reused the existing Officer styles and folder-level authorization.
- No schema change or migration. Check-in is not included; paging can be considered if attendee lists grow.
- Tests: API integration tests cover attendee fields/counts, multi-ticket orders, cancellation, event isolation, inactive/empty/unknown events, authorization and public-response privacy. Web page-model tests cover attendee loading, empty results, 404 and API failure. Targeted runs passed (API 36, Web 15); solution build succeeded.

## 2026-11-28 · CAR-96 Officer order management

- Added the Officer-only `/Officer/Orders` page. It uses the Venues card layout and shows the customer, order date, purchased item snapshots, charged total and status, with filters for Pending, Paid, Picked up and Canceled.
- Added Officer-protected `GET /api/orders` (optional status filter) and `PUT /api/orders/{id}/status`. The Officer list uses its own shared DTO so the existing CAR-91 checkout/order contract stays intact.
- Status rules are enforced by the order entity and API: Pending → Paid or Canceled; Paid → Picked up or Canceled; Picked up and Canceled are final. Invalid transitions and stale updates return 409. An accidentally Paid order cannot currently be reset to Pending.
- Cancel asks for confirmation, then changes status, restores merchandise stock and releases purchased event seats in one transaction. Repeating or racing a stale cancel cannot restore inventory twice. Cancellation does not issue a payment refund; the UI warns officers.
- Added the Orders link to the Officers navigation group. The API uses PostgreSQL `xmin` as the order concurrency token; SQLite tests use a regular token.
- Migration `AddOrderManagementLifecycle` maps legacy `Fulfilled` orders to `Picked up` and updates the allowed-status constraint. Its rollback refuses to proceed while Paid orders exist rather than silently losing that status.
- Tests: Officer API tests cover order snapshots/filtering, status transitions, cancellation inventory restoration, invalid transitions, unknown IDs and 401/403 access. Web tests cover page-model filtering, status posts, conflicts and API failures. Full suites passed: API 156/156; Web 215/215. PostgreSQL order-status concurrency has not yet been directly tested with competing requests.

## 2026-11-27 · CAR-94 RSVP

- The RSVP button on the event page works. Signing in is required ("Log in to RSVP" goes to Log in and back).
- **Free events** (every ticket on sale costs this visitor $0): RSVP reserves one ticket right away and the page says "You're going" with the ticket count.
- Decision (from Seng's review): one button per event. Free events show only **RSVP**, and paid events show only **Add to cart** (CAR-92), so the page never offers two ways to get the same ticket. An event with a free and a paid ticket type counts as paid. Anyone holding a ticket, free or paid, sees "You're going".
- **Members only**: non-members see a disabled RSVP button and why. **Sold out**: the button says "Sold out" and can't be clicked. Once the event starts, the RSVP area is hidden.
- **Cancel RSVP** gives the seat back: the free tickets are marked Canceled, `Events.TicketsSold` goes down in the same transaction, and an order that was only the RSVP is marked Canceled (so My orders, CAR-95, shows it canceled).
- Decision: an RSVP is a normal order of one free ticket (`RsvpRepository` calls `OrderRepository.PlaceOrderAsync`), so seats, members-only events and start times are checked exactly like checkout. Someone already going isn't booked twice. Paid tickets aren't RSVPs, so Cancel RSVP leaves them alone (officers handle those, CAR-96).
- New endpoints: `GET`, `POST` and `DELETE /api/events/{id}/rsvp` (status, RSVP, cancel). They skip the anti-forgery check on purpose, like `POST /api/orders`: the API only takes bearer tokens (CAR-83).
- `EventDto` gets `TicketsSold` (last and optional, so older callers keep working), so the event page can say "Sold out".
- CAR-102 (bug from Blu's review): the cart now counts sold seats. `EventInfo.SeatsLeft` (capacity less `TicketsSold`) is used by Add to cart, the Qty box, `CartLoader` and the RSVP button, so a sold out event says "Sold out." and can't go in the cart, and a ticket line over the seats left is lowered with a note. The order API still checks again when the order is placed.
- From Seng's review: RSVPs and cancels sent at the same moment (a double click or two tabs) are safe. `RsvpAsync` runs the "already going?" check and the order in one transaction that first locks the customer's row (an update that changes nothing), so a second RSVP waits and then gets "already going". `OrderRepository.PlaceOrderAsync` now uses the caller's transaction when there is one. `CancelAsync` flips the tickets from Purchased to Canceled first and gives back only as many seats as it actually changed, so a second cancel gives back nothing. The RSVP and Cancel RSVP buttons also turn off after the first click (`submit-once.js`). New `RsvpPostgresTests` send 10 RSVPs and 10 cancels at once against real PostgreSQL.
- From Blu's CAR-95 review: a canceled free RSVP that was in the same order as merch no longer shows under Upcoming on My orders. `OrderLineDto.CanceledTickets` says how many of a line's tickets were canceled, and My orders only counts the ones still good.
- Tests: `RsvpApiTests` (RSVP holds a seat, no double booking, sold out, members only, paid refused, cancel gives the seat back and cancels the order, nothing to cancel, 401) and `RsvpTests` on the website (what the button shows, free RSVP, a paid event says to use Add to cart, free and paid ticket types count as paid, refused, signed out, cancel, API down).

## 2026-11-27 · CAR-95 My orders

- New `GET /api/orders/mine`: the signed-in customer's own orders, newest first, with each line's name, quantity, price and (for tickets) its event. Nobody else's orders ever come back; 401 when not signed in. `OrderRepository.ListForCustomerAsync` reads them without tracking.
- New `/MyOrders` page, linked as **My orders** in the header next to "Hi, …" when signed in. Signing in is required (Log in and back).
- **Upcoming events** first: every upcoming event the person has tickets or an RSVP for, with its date, time, venue and ticket count, and a link to the event page (where Cancel RSVP goes, CAR-94). Tickets in canceled orders and events that are over or removed are left out.
- **Orders** next: order number, date (club time), items, total and a colored status tag. Pending shows as "Pending (pay in person)"; Paid, Picked up and Canceled are ready for the officer orders page (CAR-96).
- Empty state: "No orders yet" with links to Merch and Events. API down: a friendly message.
- Decision: the page has its own small `MyOrdersApiClient`, so this story doesn't depend on checkout's `OrdersApiClient` (CAR-93, #219) and the two PRs can merge in either order.
- Tests: `MyOrdersApiTests` (only your own orders, newest first, ticket lines name their event, empty list, 401) and `MyOrdersModelTests` (orders and statuses, upcoming events, past or removed events left out, empty state, API down).

## 2026-11-26 · CAR-98 / CAR-53 CCOS is live on Azure

- CCOS is up on Azure and both `/health` pages say Healthy. The live site is <https://ccos-web-caret26.azurewebsites.net/>.
- What's running: resource group `ccos-rg`, PostgreSQL 17 flexible server `ccos-db-caret26` (Central US, Burstable B1ms, 32 GB) with database `ccos`, and Linux App Service plan `ccos-plan` with the apps `ccos-api-caret26` and `ccos-web-caret26` (.NET 10, HTTPS only). `docs/DEPLOYMENT.md` has a new "Our live setup on Azure" part with every name and setting, the health links, and how to send new code up by hand.
- Decision: the plan is Free F1 in West US 2. Our student subscription had zero quota for B1 or F1 in Central US, North Central US, East US 2 and East US. F1 sleeps when nobody's on it and has no Always On. We're staying on F1 for good since it's a school account, so open the site a minute before a demo.
- Decision: GitHub deploys use publish profiles (`azure/webapps-deploy` v3, pinned to its exact commit, with the `AZURE_API_PUBLISH_PROFILE` and `AZURE_WEB_PUBLISH_PROFILE` secrets), since our access can't do the one-click identity setup. New `.github/workflows/deploy-api.yml` and `deploy-web.yml` run from the Run workflow button or a push to `main` that touches that app. `main` is our production branch, so merging to it is what makes the site go live. Without the secrets they skip instead of failing.
- Both apps now have `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (Azure does the https part in front of them, so this keeps the https redirect and sign-in cookies working) and `WEBSITE_WEBDEPLOY_USE_SCM=true` (for the GitHub deploys). Both are in the settings tables in `docs/DEPLOYMENT.md`.
- `backend/README.md` explains how to connect to the Azure database: host, SSL required, adding your IP to the firewall, and keeping the password out of the repo. Docker is still the local setup.
- No passwords or connection strings with passwords are in the repo. No code changes, so no tests to run.

## 2026-11-26 · CAR-98 Azure setup walkthrough

- New `docs/DEPLOYMENT_AZURE.md`: copy and paste steps (PowerShell + Azure CLI) for putting CCOS on Azure. One resource group, one PostgreSQL flexible server (Burstable B1ms, PostgreSQL 17), one Linux B1 App Service plan with two web apps (API and website) on .NET 10.
- Decision: Azure Database for PostgreSQL, not Azure SQL like the old backlog says, since the code only talks to PostgreSQL (Npgsql).
- Decision: zip deploy of `dotnet publish` output instead of containers. App Service keeps the API's sign-in keys in `/home` on its own that way, and the website's go in `/home/data/ccos-keys` through `DataProtection__KeysPath`.
- Both apps get `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` because Azure handles https in front of them. Without it the https redirect can loop and the sign-in cookie can't tell the visitor is on https.
- Uses our subscription, **SA_Caret_Fall26** (CAR-53). It shows "Specified access", so the guide says how to check our role and what to do if a create step gets refused. The subscription ID stays out of the repo since the repo is public. Names and region are still **TBD**.
- `docs/DEPLOYMENT.md`, `docs/README.md` and `README.md` now point to it.
- Docs only, no code changes, so no tests to run.

## 2026-11-25 · Order errors say the item's name, not its id

- From Dylan's PR 211 review note: when a cart item got removed, `POST /api/orders` said "Item 12 isn't for sale anymore." Nobody knows what item 12 is.
- Now it looks the name up past the active-products filter (just for the message) and says "Club Shirt isn't for sale anymore." A removed ticket type says its event instead ("Tickets for CTF Night aren't on sale anymore."), since every ticket type is called something like "General".
- An id that never existed (a hand-made request) gets "One of the items in your cart isn't for sale anymore." The body still has `productId`, so checkout (CAR-93) can point at the right line.
- Tests: the removed-product test now checks the name and that the id isn't in the sentence, plus new tests for a removed ticket type and a made-up id. All API (149), Data (86) and Web (206) tests passed.

## 2026-11-25 · CAR-93 Checkout

- Checkout is live: Cart → **Checkout** → one more look at the items and total → **Place order** → confirmation page with the order number, items, total and "Pending (pay in person)". No online payment (CAR-87): reserve now, pay in person.
- `/Checkout` and `/Checkout/Confirmation` need a sign-in (`[Authorize]`). A visitor who isn't signed in goes to Log in ("Log in first") and comes back to checkout with the same cart.
- Place order checks the cart again with the API first. If anything sold out or went over the stock since the visitor looked, nothing is sent: the cart is fixed, the page explains what changed, and they place the order again.
- The order goes to `POST /api/orders` (CAR-91) through the new `OrdersApiClient` (bearer token added by `ApiBearerTokenHandler`). Only ids and quantities are sent; the API sets the prices.
- Placed: the cart is emptied and the order is handed to the confirmation page through TempData (refreshing it later shows a short "your order was placed" message; past orders come with My orders, CAR-95). 409 or 403: the cart stays, the item is outlined, and the page shows the API's own sentence as is, since it already names the item ("CTF Night doesn't have enough seats left for this order."). Changed after Blu's review, so it lines up with #215. 401: back to Log in. API down: "We couldn't place your order right now", cart untouched.
- Decision: the Cart page's loading code moved into `CartLoader` (in `Pages/`), so Cart and Checkout check items exactly the same way. No change to how the Cart page behaves.
- From Blu's second review: the Place order button turns off after the first click (`checkout-place-order.js`), so a double click can't order twice. If the saved order's total differs from the checkout page's (the page prices from the sign-in, the API checks membership fresh), the confirmation page says so. A 400 from the API says to check the cart instead of "try again in a few minutes."
- CAR-103 (bug from Blu's review): one cart line never holds more than 100, the most the order API takes of one item (`Cart.MaxPerLine` = `OrderLineRequest.MaxQuantity`). It applies to Add to cart on the product and event pages, the Qty boxes, and the Cart page's Update. Going over says "You can order up to 100 of one item at a time", and a cart line already over 100 is lowered with a note.
- Tests: `CheckoutModelTests` covers the review, a placed order (cart emptied, confirmation handed over), sold out (cart kept, item named), API down, a cart that changed, an expired sign-in, the problem messages, and the confirmation page.

## 2026-11-20 · CAR-91 quantity limit after merging repeated lines

- Review note on PR #211: the 1 to 100 quantity check ran on each line before lines for the same product were added together, so a hand-made request (say three lines of 100 shirts) could order 300 of one thing.
- Decision: `OrdersController` now adds repeated lines together first, then checks each product's total against `OrderLineRequest.MaxQuantity`. Over the limit is a 400 validation problem that names the item and its total. Nothing is saved.
- Why in the controller: that's where the other 400s come from, and it keeps the limit in one place (`CCOS.Shared`) instead of copying it into the repository.
- Known follow-up, left as is on purpose: the "Item {id} isn't for sale anymore" 409 shows the raw id. Checkout can swap in the name using the `productId` it gets back, so that's fine for now.
- Test: `Repeated_lines_that_add_up_to_more_than_100_are_a_400` (60 + 60 of one product is a 400 and saves nothing; it failed before the fix) and `Repeated_lines_that_add_up_to_exactly_100_are_still_checked_against_stock` (50 + 50 passes the limit and hits the stock check). API tests: 145 passed; the 4 PostgreSQL Testcontainers tests need Docker and couldn't run in this environment.

## 2026-11-18 · CAR-91 place an order (merch and tickets in one checkout)

- New `POST /api/orders` for the signed-in customer. It takes the cart as is (product or ticket type id plus quantity, same as CAR-92's cart), so checkout (CAR-93) and RSVP (CAR-94) both call this one endpoint.
- Prices come from the database, never the request: member price for current members when it's lower, regular price otherwise (same member check as CAR-69, same rule as the cart's price tags).
- One transaction: merch stock drops with a conditional `UPDATE` (stock >= quantity, so two buyers can't both get the last one), seats are held through `TicketBookingRepository`, and one `TicketRegistration` is saved per ticket. Out of stock or sold out rolls everything back and answers 409 with a sentence naming the item and its `productId`.
- Members-only event tickets answer 403 for anyone who isn't a current member. Tickets for removed events or events that already started answer 409.
- No online payment yet (CAR-87): new orders are `Pending`, paid in person, then an officer marks them paid.
- Schema: `Orders.CustomerId` (required, FK to `Customers`, Restrict, indexed), which the ERD already had. Migration `AddOrderCustomer`. Nothing placed orders before this, so the table is empty when it runs. `OrderLine.TicketRegistrations` is a new navigation only (no column change).
- Tests: `OrdersControllerTests` (SQLite) covers a normal order, member vs. non-member vs. expired member prices, out of stock, sold out (and that merch stock rolls back with it), started events, removed products, members-only refused and allowed, sign-in and bad input. `OrdersPostgresTests` races 10 buyers for the last item and the last seat on real PostgreSQL: exactly one wins each time. Two older data tests now give their sample order a customer. All API (147), Data (86) and Web (167) tests passed.

## 2026-11-17 · CAR-92 Cart

- Visitors can collect merch and event tickets in a cart before checkout (CAR-93 comes next).
- Decision: the cart is kept in the website session (`AddSession` with the memory cache), not the database. The session only holds ids and quantities (`CartItem`); names, prices and stock are loaded fresh from the API every time the cart is shown, so prices are never stale and member prices appear as soon as a member logs in. No migrations.
- The session cookie is `ccos.cart` (HttpOnly, Lax, marked essential). An unused cart is cleared after 2 hours, and a restart of the website clears all carts. With more than one copy of the website on a host, the memory cache would have to become a shared one (for example Redis).
- "Add to cart" on the product page (with Qty) and on the event page (ticket type and Qty) replace the placeholder buttons. Both check the API again when pressed. The RSVP button is still a placeholder (CAR-94).
- Limits: never more than the product's stock. Tickets for one event share its seats across all ticket types. Seats left is the event's capacity for now, because ordered tickets can't be counted until orders exist (CAR-91). Members-only events need a current member, and tickets stop selling once the event starts (the same cutoff as `POST /api/orders`, CAR-91).
- `/Cart` lists each item with `_PriceTag`, Qty with Update, Remove, line total and order total. Items that are no longer sold are taken out, and quantities over the stock are lowered, with a note. An empty cart links to Merch and Events.
- "Cart" in the menu (`SiteNav.CartHref`) shows the item count in a gold badge.
- Log out empties the cart, so the next person on a shared computer (like the school's) doesn't see it. Logging in keeps the cart, with member prices showing right away.
- `TicketTypeInfo` now carries `TicketTypeId` (optional, last), so the event page can say which ticket type was picked.
- Tests: `CartTests` (rules and session), `CartModelTests` (lines, totals, member prices, Update, Remove), and Add to cart tests for the product and event pages.

## 2026-11-15 · CAR-77 Venues list revamp

- From Jason's Sprint 4 review notes, in the same style as the Merch (CAR-75) and Events (CAR-76) lists. The goal: see every venue's details at a glance instead of opening rows one at a time.
- `/Officer/Venues` is now a grid of venue cards (3 across on a wide screen, 1 on a phone). Each card shows the name, a status tag ("In the list" or "Removed"), the address ("No address yet" when there isn't one), "Holds 200", and how many upcoming events are booked there.
- Removed venues are greyed out with a dashed border and keep the "Removed" banner (CAR-81). Edit, Remove (with the CAR-79 warning) and Restore sit at the bottom of every card and work as before.
- The filter dropdown is now chips with counts: All, In the list (3), Removed (1), plus a line like "4 venues · 3 in the list, 1 removed".
- After saving, removing or restoring a venue, its card gets a gold outline when you come back to the list (`ExpandedId`, which used to open that row).
- The officer Products and Events dashboards keep their current layout.
- Tests: `IndexModelTests` checks the new In the list and Removed counts.
## 2026-11-15 · CAR-80 stale event edits
- QA in sprint 4 found that saving an older copy of an event could overwrite changes made in another tab.
- The Edit flow now carries the event’s uint RowVersion from the API response, through a hidden form field, and back in the update request. The API requires the token and returns 400 if it’s missing.
- Before saving, EF Core uses the submitted token as the original value for PostgreSQL’s xmin concurrency check. A stale save returns 409 instead of overwriting newer data; the Edit page preserves the officer’s input, shows “This event was changed by someone else; reload and try again.” and offers a Reload link.
- Restore requests also send the token. Products and Venues were not changed; their edit flows remain out of scope.
- Tests: PostgreSQL integration tests verify stale copies get 409 without overwriting the first save, and current tokens save with a new token. API tests cover a missing token; Web tests cover token round-tripping and conflict handling. The stale-copy test failed without the client-token check and passed with it restored. All API (127), Data (86), and Web (167) tests passed.

## 2026-11-14 · CAR-83 the API only accepts bearer tokens

- Decision: option 1 from the story. The API's default sign-in scheme is now Identity's bearer token only (`IdentityConstants.BearerScheme` in `Program.cs`). Before, `AddIdentityApiEndpoints` accepted either a bearer token or Identity's sign-in cookie.
- Why: cross-site request forgery works by riding on a cookie the browser sends by itself. A bearer token has to be added to each request on purpose, so another site can't use it. The website already calls the API server-to-server with the token (`ApiBearerTokenHandler`), so nothing changes for it, and the website's own forms keep their anti-forgery tokens.
- Not done: option 2 (anti-forgery tokens on the API). The Nov 9 attempt (`fdcfdd0`, `1c599ef`, reverted) crashed saves because the anti-forgery services weren't registered, and an API called by a server has no form to carry the token.
- Codacy's "add anti-forgery to state-changing endpoints" warning doesn't apply to the API anymore: no cookie authenticates there, so there is nothing to forge.
- `/api/auth/login?useCookies=true` still answers (it's Identity's built-in endpoint), but the cookie it hands out opens nothing on the API.
- Test: `AccessRulesTests.An_officer_signed_in_with_a_cookie_is_refused` signs an officer in with a cookie and no token, and creating a product answers 401.

## 2026-11-13 · CAR-75 Merch list revamp

- From Jason's Sprint 4 review notes ("Revamp the list of merch, events and venues"). The goal: see the products right away and find one quickly.
- Compact header: smaller logo and title, and the big empty banner placeholder from the first wireframe is gone until the club has a real photo. On a laptop the products now show without scrolling.
- Category is now a row of chips (All, then each category) instead of a dropdown. They're plain links, so they work without JavaScript and keep the other choices.
- New Sort: name A–Z (default), price low to high, price high to low. Price sorting uses the price the visitor pays, so members sort by member price (`IndexModel.PriceYouPay`). `?sort=` in the URL; an unknown value falls back to name.
- An item count ("4 items", or "Showing 3 of 4 items · Clear filters" while filtering).
- The grid fits as many cards as there's room for (4 on a wide screen, 2 on a phone), with a shorter photo area. Price and stock sit together at the bottom of each card so they line up, and the stock is a colored tag. Search results use the same card, so they change too.
- The officer Product dashboard isn't part of this story.
- Tests: `IndexModelTests` covers the default and unknown sort, both price sorts (using the member price), sorting with a filter, and `PriceYouPay`.

## 2026-11-10 · CAR-64 desktop sidebar instead of the menu button

- From Jason's Sprint 3 review feedback: at 1024px and wider, the menu links now sit in a left sidebar that's always visible, and the menu button is hidden. Below 1024px (phones, small tablets) the menu button and slide-out menu work as before.
- The links are kept in one place, `Services/SiteNav.cs`, and drawn by `Pages/Shared/_NavLinks.cshtml` for both the slide-out menu and the sidebar, so the two can't drift apart. Officer links still only show for officers, under an "Officers" heading.
- The page you're on is highlighted in the menu and marked `aria-current="page"` for screen readers. Edit pages count as their list (editing a venue highlights Manage venues).
- No new JavaScript; the sidebar is CSS only (`site.css`, "Desktop sidebar"). It stays in view while the page scrolls.
- Also removed a stray `<circle>` tag left in the header logo link.
- Tests: `SiteNavTests` covers which link is current for each menu page, pages that aren't in the menu, and that officer links are officer-only.
## 2026-11-10 · CAR-84 ready to deploy (any host)

- New `docs/DEPLOYMENT.md`: the settings each app needs, two ways to create the database tables, how to start the apps, and how to check they work. It doesn't depend on a host; a section for the host Troy picks gets added later.
- Health checks: `GET /health` on the API answers "Healthy" when the database can be reached, and on the website when the API's `/health` is healthy. Both answer "Unhealthy" with 503 otherwise, and need no sign-in.
- New optional API setting `Database:MigrateOnStartup` (`Database__MigrateOnStartup`): when true outside Development, the API applies database migrations each time it starts. Off by default; Development still creates and seeds the database as before.
- New optional website setting `DataProtection:KeysPath` (`DataProtection__KeysPath`): a folder for the sign-in cookie keys, so a restart on a host doesn't sign everyone out.
- The website's five API clients now share one place that reads `Api:BaseUrl`, and the error says to set `Api__BaseUrl` on a host.
- Tests: the API's `/health` when the database is reachable and when it isn't, and the website's `/health` when the API is healthy, unhealthy or not running.
## 2026-11-10 · CAR-79 warn before removing a venue that has events

- Decision: warn, don't block. Removing a venue only takes it off the venue list and the event form's dropdown; events already booked there keep their venue and still happen. This replaces the "blocked" rule from CAR-57.
- The "Remove venue?" dialog now says how many upcoming events are booked at the venue and names up to three of them with their dates ("2 upcoming events are booked here: ... They keep this venue and still happen."). No warning when there are none. The officer can still remove it.
- The officer venue list also shows an "Upcoming events" count for each venue.
- API: `GET /api/venues/officer` and `GET /api/venues/{id}` now include `upcomingEvents` (active events that haven't started yet, soonest first). `DELETE /api/venues/{id}` is unchanged. New `VenueEventSummaryDto` in CCOS.Shared; `VenueDetailDto` gets an optional `UpcomingEvents`.
- The shared remove dialog (`_RemoveDialog.cshtml`, `officer-remove-dialog.js`) shows a warning when the Remove button has `data-remove-warning`. The event pages don't use it, so they look the same.
- Tests: the API tests cover a venue with upcoming events (soonest first, past and removed events left out), one with only past events, one with none, and removing a venue with upcoming events (allowed; the event keeps its venue). `VenueRemoveWarningTests` covers the dialog wording for 0, 1, 3 and 5 events.
## 2026-11-09 · CAR-81 "Removed" notice no longer covers the details

- On the officer Venues, Events and Products pages, the red "Removed" notice used to be drawn on top of the item's details (on Venues it covered the Capacity line). It's now a banner in its own row above the details, so nothing overlaps at desktop or phone width. All three pages share the style in `products.css` (`.officer-deactivated`).
- A removed venue with no address now says "Add an address in Edit, then restore it." instead of "Restore it any time", since Restore sends you to Edit first when the address is missing.
## 2026-11-09 · CAR-59 long names wrap in product cards

- Long names and descriptions with no spaces now wrap inside the officer product cards, the public product cards and the product page, instead of running off the edge (`overflow-wrap: anywhere` in `products.css` and `productDetails.css`).
## 2026-11-09 · CAR-78 member prices stand out

- Member prices are now the big price. When a member price is shown, it's large and maroon with a gold "Member price" tag, and the regular price sits under it, smaller and crossed out ("Regular ~~$35.00~~"). Same look on the product cards (`/Products` and search), the product page and the event page. The words "Member price" and "Regular" are always written out, since screen readers don't announce crossed-out text.
- One shared piece draws the prices everywhere: `Pages/Shared/_PriceTag.cshtml` with `Services/PriceTag.cs`, styled in `site.css` (`.price-tag`). A product's member price only shows when it's lower than the regular price, so there's never a crossed-out price that's the same as the member price.
- Visitors who aren't current members still see just the regular price, and on events the "log in as a member to see it" line, now styled to match. Nothing changed in the API.
- `/Products` now uses the same `_ProductCard` partial as search, so the two lists can't drift apart.
- Tests: `PriceTagTests` covers a lower member price, no member price, a member price equal to the regular price, and "Free" for members.

## 2026-11-09 · Mock sample venues and events

- The sample venues now have full addresses, so Edit venue and Restore venue work on them (the old "Sample Venue, Room 101" venues had no address, so Restore sent you to Edit first). One venue, Old Gym, starts out removed so Restore venue can be tried right away.
- The sample events have realistic names and descriptions, and cover the cases QA needs: four upcoming events, one members-only event with 12 tickets already sold (for the capacity check on Edit), one past event (hidden from /Events, still on the officer list), and one removed event (for Restore event).
- The sample logins' first names are their role, so the header says who you're signed in as: "Hi, Officer", "Hi, Member", "Hi, Guest", "Hi, Advisor" (was "Hi, Sample" for all four).
- Sample data is only added to an empty database, so run `docker compose down -v` and then `docker compose up --build -d` to get it. That erases your local database, including anything you added while testing. The sample logins come back too, as long as `SAMPLE_ACCOUNT_PASSWORD` is set in `.env`.

## 2026-11-09 · CAR-69 follow-up: officer locks on events and venues, event member prices, past events

Found in the Sprint 4 QA run and the team's CAR-69 review, now that events and venues (#175) are in Dev.

- Officer lock on the event and venue officer endpoints: `GET /api/events/officer`, `GET /api/events/officer/{id}`, `POST`, `PUT` and `DELETE /api/events`, and `GET /api/venues/officer`, `GET /api/venues/{id}`, `PUT` and `DELETE /api/venues/{id}`. Not signed in answers 401, signed in but not an officer answers 403. Before this, a visitor who wasn't signed in could remove an event from the public event page. `GET /api/venues/{id}` is locked too, since only the officer pages use it and it includes removed venues.
- The officer menus on `/Events` and on an event's page (Create, Manage, Edit, Remove) only show for officers, like the nav and footer.
- Review fix: `GET /api/events/{id}` only returns upcoming events, the same rule as the list (`EventRepository.FindUpcomingAsync`, was `FindActiveAsync`). A past event can't be opened by its link; officers still reach it through `/api/events/officer/{id}`.
- Review fix: event ticket member prices follow the product rule. `TicketTypeDto.MemberPrice` is now `decimal?` and is null on `GET /api/events` and `/api/events/{id}` unless the caller is a current member; the officer endpoints always include it. The event page shows "Member price: log in as a member to see it" instead.
- Tests: the event API tests sign in as an officer (`TestAccounts.SignInAsOfficerAsync`). New tests: the event officer endpoints refuse a visitor who isn't signed in, visitors get no ticket member prices while officers do, and a past event's page is 404 while officers can still open it.

## 2026-11-08 · CAR-63: Full venue ZIP code validation enforcement

- Enforced the ZIP code format rule (`^\d{5}(-\d{4})?$`, 5 digits or ZIP+4) across all venue creation and update paths (`CreateVenueRequest` DTO and `CreateModel` page model).
- Updated venue creation and editing forms (`Create.cshtml` and `_VenueForm.cshtml`) to include `inputmode="numeric"` on ZIP code inputs.
- Added comprehensive unit tests in `VenueValidationTests` covering valid 5-digit ZIPs, ZIP+4, and rejected formats (letters, invalid lengths, symbols).
- No database migrations required as `VenueAddresses.ZipCode` column definition remains unchanged.

## 2026-11-08 · CAR-68 and CAR-69 Codacy: return addresses stay strings

- Codacy (SonarC# S3994, S3995, S3996) asked for `System.Uri` instead of `string` on `ReturnUrl` (Login, Register, AccessDenied), `AccountSession.SafeReturnUrl` and two test helpers. Kept as strings on purpose and marked with `[SuppressMessage]` plus the reason: it's a relative path from the query string, ASP.NET Core's own `LocalRedirect` and `Url.IsLocalUrl` take strings, and open redirects are already blocked by `SafeReturnUrl` (with tests). No change to how anything works.

## 2026-11-08 · CAR-60 Codacy fixes

Code-quality notes Codacy left on CAR-60. No change to what people see.

- `StatusModel`: the heading and message are worked out from the status code instead of being set to empty and overwritten. Status codes other than 404 and 503 are logged, and the page is never cached (`[ResponseCache(NoStore = true)]`), so a "not reachable" page doesn't stick around once the API is back.
- `ApiUnavailablePageFilter`: logs through a `[LoggerMessage]` method, with a fallback when the page has no display name. `IsApiUnavailable` is a plain `switch`, so it reads more easily.
- `ApiUnavailableTests`: the test data is a property, the site with the API switched off is started once and shared (`IClassFixture<ApiDownSite>`), and the three page checks are one test with three cases instead of three copies.

## 2026-11-08 · Review fixes for CAR-67, CAR-68 and CAR-69 (login)

From the team's review of the login stories:

- Creating an account with an email that's already used now says "An account with that email already exists." on the Email field, once. Before, it showed Identity's "Username '...' is already taken" (`AccountController.EmailTakenMessage`).
- Tests: `/api/me` for a current member (profile, Active status, member yes, officer no, no title, not the advisor).
- Tests: `AccessRulesTests` now also covers an officer whose dues expired and the advisor, through real web requests. An expired officer is refused on officer endpoints and gets no member prices. The advisor can use officer endpoints but gets no member prices, since the advisor has no membership. Expired members are refused on officer endpoints too.
- Still to do, after PR #175 (events and venues) merges, since it changes the same files: `GET /api/events/{id}` should only return upcoming events, and event ticket member prices should only go to current members, like products.

## 2026-11-05 · CAR-60 Tell people when the API can't be reached

- Most pages already showed their own message when the API was down (merch, search, events, the officer product pages, venue and account forms). This closes the gaps that were left.
- A product's page (`/Products/Details/{id}`) used to answer a blank browser error when the API was down or the product didn't exist. `UseStatusCodePagesWithReExecute("/Status/{0}")` now shows `Pages/Status.cshtml`: "The club's system isn't reachable right now" for 503, "We couldn't find that page" for 404, and a general message for anything else. The real status code is kept.
- Safety net: `ApiUnavailablePageFilter` (a global page filter) catches an API failure that a page didn't handle (can't connect, timed out, unreadable reply) and answers 503 with the same status page instead of crashing. A visitor closing the page isn't counted. Pages that show their own message keep doing so.
- The error page (`/Error`, outside Development) no longer shows the Microsoft template text; it says something went wrong and to try again, with a reference number.
- Messages stay on the page rather than in pop-up toasts, the same as the rest of the site.
- Not changed: the Create and Edit Event pages leave the venue dropdown empty when venues can't be loaded. Those pages are being rewritten in PR #175, so that's a note for that PR.

## 2026-11-04 · CAR-69 Lock officer pages and member pricing

- API: the officer product list (`?includeInactive=true`) and product create, update, reactivate and remove need the `Officer` policy, and so does adding a venue. Not signed in answers 401; signed in but not an officer answers 403. The event create and update endpoints don't exist yet (CAR-54, CAR-57); `EventsController` has a note to give them the same `[Authorize(Policy = ClubPolicies.Officer)]`.
- API: member prices on `GET /api/products` and `/api/products/{id}` only go to callers who pass the `Member` policy, which checks the dues date (`MemberExpiration`) on the club's date on every request. Guests, expired members and visitors who aren't signed in get `memberPrice: null`. Officers are current members, so they see them; the advisor (no membership) doesn't.
- Website: `AuthorizeFolder("/Officer", "Officer")` locks every officer page. A visitor who isn't signed in goes to Log in with a "Log in first to see that page." note; a signed-in person who isn't an officer sees the new "Officers only" screen (`/Account/AccessDenied`).
- Website: the sign-in cookie now notes whether the person is a current member and an officer (an advisor counts as an officer), read from `/api/me` at sign-in and again each time the token is renewed (about hourly). It only decides which pages open and which links show; the API's database check is the real guard.
- The officer links in the menu and footer (Product dashboard, Create event, Add venue) only show for officers.
- Public lists were already limited to active products and active, upcoming events, so no change there. Ticket prices on events are unchanged: members-only events show the member price as their price, and checking membership when tickets are bought belongs with ordering.
- The "lock this down with [Authorize]" and "restrict to officers" TODO comments are gone.

## 2026-11-04 · CAR-68 Log in, create account and log out pages

- New pages in `CCOS.Web`: `/Account/Login`, `/Account/Register` and `/Account/Logout`. A wrong email or password shows one message ("Email or password is incorrect.") so the page never says which emails have accounts. Create account shows the API's messages (email already used, weak password) next to the right field, then signs the person in right away.
- The website signs people in with a cookie (`AddAuthentication().AddCookie`). The API's sign-in tokens from `/api/auth/login` are kept inside that encrypted cookie, never in the browser's JavaScript. `AccountSession.ValidateAsync` renews the token through `/api/auth/refresh` a minute before it runs out, and signs the person out if it can't.
- `ApiBearerTokenHandler` adds the signed-in person's token to every call from the Products, Events and Venues clients, so CAR-69 can lock API endpoints without changing the pages. `AccountApiClient` has no handler, since it runs while signing in.
- The header's placeholder account button is now "Log in", or "Hi, {first name}" and a "Log out" button. Log out is a POST with the anti-forgery token, so a link on another site can't sign people out.
- After signing in, people go back to the page they came from. Only addresses on this site are allowed (`AccountSession.SafeReturnUrl`), so a link can't send them to another site.
- Nothing is locked yet: the "Log in first" and "Officers only" screens and locking officer pages are CAR-69.

## 2026-11-04 · Codacy: explicit status handling in the event update

- `EventsController.Update`: the switch on the update result now handles `Saved` on purpose, and the `default` throws `InvalidOperationException` so a new status can't be silently treated as saved. No behavior change today.
- Codacy also flagged the missing `[ValidateAntiForgeryToken]` on `POST /api/events`. Not changed on purpose: the events API is stateless JSON with no cookie login, so a CSRF token has nothing to protect. Revisit when login (CAR-1) lands.
- Codacy also flagged the officer endpoints for having no authorization. Still open on purpose: there is no login yet, and each officer endpoint carries a `TODO` pointing at CAR-1.

## 2026-11-04 · Performance: batched ticket updates and CancellationToken in the sample data

- `TicketBookingRepository`: reserving seats for an order used to run one `UPDATE` per event, and canceling an order ran two per event (the N+1 pattern). Reserving is now one `UPDATE` for the whole order. Canceling is one `UPDATE` for the registrations plus one for the events.
- Same promises as before: an event that is full, removed or missing means the whole reserve changes nothing and throws `SoldOutException` (now naming the first such event), the database still re-checks the room on each row, and `CK_Events_TicketsSold` is the last safety net. Canceling twice is still harmless.
- Tradeoff: the old loop took events one at a time in event id order so two orders could not lock each other out. One statement lets the database pick the lock order, so its deadlock detection protects us now. If it ever picks an order as the loser, that order fails and can be retried.
- The batched cancel stops (and rolls back) with `InvalidOperationException` if only some of an order's tickets were still purchased, because it can no longer tell how many seats each event gets back. A plain double cancel still returns 0.
- The `UPDATE` text only holds `{0}`, `{1}` slots; the ids and amounts go in as real parameters. It uses SQL that SQLite and PostgreSQL both understand. The 13 new tests (`TicketBookingBatchTests`) run on SQLite. I also ran them once against a local PostgreSQL 16 and they passed. Not run on PostgreSQL 17 yet.
- `DevelopmentData.EnsureCreatedAndSeededAsync` and its seed methods take a `CancellationToken`, and `Program.cs` passes the app's stopping token, so shutting down during startup stops the sample-data setup early.

## 2026-11-04 · CAR-55 and CAR-56 Events save, and event Remove / Restore

- New API calls: `POST /api/events`, `PUT /api/events/{id}`, `DELETE /api/events/{id}`, plus `GET /api/events/officer` and `GET /api/events/officer/{id}` so removed and past events can be listed and opened. Creating an event also creates its "General" ticket type. Updating changes the prices on the first ticket type still on sale.
- Shared rules in `EventRules` (end after start, member price not above ticket price). A capacity below the tickets already sold is refused, a removed venue can't be picked for a new event, and a save that loses a race with another officer gets a 409 (the `xmin` check).
- Create Event and Edit Event now save. The form checks every field and shows the message under the field. Club time is converted to UTC with `ClubTime.ToUtc`; a time that doesn't exist when the clocks spring forward is refused with a message.
- Remove wording (follows CAR-65): the event page menu says **Remove event** and opens the shared "Remove?" dialog with the soft-delete disclaimer (nothing is erased, the event is only hidden and can be restored). The old "Cancel event" dialog, which did nothing, is gone. Edit Event has a **Show in the event list** box (untick removes, tick restores).
- New officer list at `/Officer/Events` ("Manage events"): filter **In the event list** / **Removed**, **Remove event** and **Restore event** buttons, linked from the menu on `/Events` and the nav.
- Not changed: the Category box is still sample data and isn't saved (no category column yet).
- Tests: 23 new API tests and 41 new website tests (the form rules, UTC conversion including summer time, API error messages on the right fields, remove and restore).

## 2026-11-04 · CAR-58 Venue pages: list, edit, Remove / Restore

- New pages under `/Officer/Venues`: a list of every venue (removed ones too) with a filter, **Remove venue** with the shared "Remove?" dialog and soft-delete disclaimer, and **Restore venue**. A venue with no address (the sample venues) is sent to Edit to add one before it can be restored.
- New **Edit Venue** page with the same form as Create, plus the **Show in the venue list** box. The form is now shared (`VenueFormPageModel` and `_VenueForm`), so Create and Edit say the same things.
- The Remove dialog and its script are generic (`_RemoveDialog`, `officer-remove-dialog.js`), so events use them too. The dialog adds a line saying nothing is permanently erased.
- "Manage venues" links added to the nav, the footer and the menu on `/Events`.

## 2026-11-04 · CAR-57 Venue endpoints and CAR-63 ZIP code rule

- CAR-57: `GET /api/venues/officer`, `GET /api/venues/{id}`, `PUT /api/venues/{id}` and `DELETE /api/venues/{id}` (a soft delete: `IsActive = false`). "Officer list" is read as the list officers use: every venue including removed ones, with its address.
- `PUT` with `isActive: true` restores a removed venue. The unique-name check skips the venue being edited, so saving a venue under its own name works.
- CAR-63: ZIP codes must be 5 digits or ZIP+4 (`^\d{5}(-\d{4})?$`) on the API (`CreateVenueRequest`, `UpdateVenueRequest`) and on the Razor forms. One rule in `CCOS.Shared.ZipCodeRules` feeds both, so the messages match.
- Tests: ZIP rule (5-digit, ZIP+4, invalid), venue GET, list, PUT and DELETE.

## 2026-10-30 · CAR-67 Login API and access policies

- `CCOS.Api` signs people in with ASP.NET Core Identity: `AddIdentityApiEndpoints<AppUser>` plus `MapIdentityApi` under `/api/auth` (login, refresh, forgot and reset password). One account per email (`RequireUniqueEmail`). Not signed in answers 401 and not allowed answers 403, never a redirect.
- `POST /api/account/register` creates the Customer and the login in one transaction (`AccountRepository.RegisterAsync`), so a failed login (email taken, weak password) rolls the customer back too. Identity's built-in `/api/auth/register` is turned off with a 404, because it can't create the Customer every login needs. This is the one change from the CAR-52 plan, which listed register under `MapIdentityApi`.
- `GET /api/me` returns who's signed in (`CurrentAccountDto`): customer id, names, email, member status, current member, current officer and officer title, worked out fresh on the club's date.
- Two policies, `Member` and `Officer` (`ClubPolicies` in `CCOS.Shared`). `MembershipAuthorizationHandler` finds the CustomerId behind the signed-in login and asks `MemberRepository` on every request, so renewals, expirations and leaving the club count right away. An officer whose dues expired fails both until they renew.
- Advisor (from the Remaining Work checklist added to CAR-67): Identity roles are on (`AddRoles<IdentityRole>`), and the club's advisor (`ClubRoles.Advisor`, Troy) passes the `Officer` policy without a membership or title. The role is read from the database on every request, like membership. `/api/me` has `isAdvisor`. The roles tables already came with CAR-66, so no migration. `DevelopmentData` seeds `advisor@ccos.test`, checked on its own so an already-seeded database gets it too. This is a simple stand-in for the admin; the Admins table is still CAR-74.
- Nothing is locked yet: applying the policies to the officer endpoints and member prices is CAR-69.
- Tests: `AccountApiTests` covers register and login, `/api/me` for a guest and an officer, 401 without signing in, a duplicate email (400, no leftover customer), the turned-off built-in register, a wrong password, the Member and Officer rules for guest, member, expired member, officer and expired officer, the advisor passing Officer (and losing it when the role is removed), and a membership change showing up on the next request. The test password is random each run, so no credential is in the code.
- `docs/api/README.md`: the Auth section now describes the real endpoints and policies.

## 2026-10-30 · CAR-65 "Remove" instead of "Delete" / "Deactivate"

- Instructor feedback from the Sprint 3 review: nothing is ever deleted, so the site says "Remove" and "Restore". On the officer product dashboard: the **Remove product** button, the **Removed** badge, "Removed from the store. Restore it from Edit.", the **Remove product?** dialog ("Yes, remove", and it now says nothing is deleted), and the message "Product removed. You can restore it from Edit." Errors say "removed" too.
- The dashboard filter reads **In the store** / **Removed** (was Active / Inactive), and the product facts show "In the store: Yes / No, removed" instead of `IsActive`.
- The Edit page's Active box is now **Show in the store**, with a hint: untick to remove, tick to restore.
- Code names didn't change (the `Delete` page handler, `IsActive`, `DELETE /api/products/{id}`, CSS classes, file names), so the API and tests are untouched. Log messages say "remove" to match.
- Docs: the demo script (CAR-42) and the product QA checklist (CAR-15) use the new wording. Event and venue remove pages (CAR-56, CAR-58) should use the same words.

## 2026-10-30 · CAR-72 API tests run in test mode · CAR-73 Dependabot targets Dev

- CAR-72: `ProductsControllerTests` now turns on test mode with `builder.UseSetting("Testing", "true")`, the setting `Program.cs` actually reads. It used to set a `CCOS_TEST_MODE` environment variable that nothing read, so on a machine with a PostgreSQL user secret the API registered PostgreSQL next to the test's SQLite database and all 5 API tests failed. CI passed only because it has no user secret. The unused variable is gone.
- CAR-73: `.github/dependabot.yml` sets `target-branch: "Dev"` for NuGet and GitHub Actions, so dependency update PRs go into Dev instead of main. Dependabot reads this file from main, so it takes effect after the next Dev → main sync.
- Team rule (from the Sprint 3 retro): Dev is merged into main once at the end of each sprint, after the review.

## 2026-10-28 · CAR-66 Membership and login tables

- New tables from the CAR-28 design: `Customers`, `Members`, `Officers` and `OfficerHistory`. `MemberId` is the `CustomerId` and `OfficerId` is the `MemberId` (not generated). Membership dates are `DateOnly` (`date` in PostgreSQL). Status isn't stored: `Member.StatusOn(today)` works it out from `IsActive` and `MemberExpiration`, and `MemberStatus` lives in `CCOS.Shared`.
- `AppDbContext` is now an `IdentityDbContext<AppUser>`, so ASP.NET Core Identity's tables (`AspNetUsers` and the rest) are in the same database and migrations (CAR-52). `AppUser.CustomerId` is required and unique: one login per customer. Added `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.12 to `CCOS.Data`, and `CCOS.Data` now references `CCOS.Shared`.
- Every relationship is Restrict (no cascade deletes), including Identity's own, which default to cascade. Members have no query filter. `OfficerHistory` has a filtered unique index (`UX_OfficerHistory_MemberId_Open`), so a member can't have two open titles.
- **Admins deferred:** the Admins table isn't built yet (CAR-74). `Members.DeactivatedByAdminId`, `Officers.GrantedByAdminId` and `OfficerHistory.GrantedByAdminId` exist as optional columns with no link to another table. This is different from the ERD and CAR-28 until CAR-74 is done.
- `CCOS.Repositories`: `ClubClock` gives the club's date (America/Chicago), and `MemberRepository` answers "current member?" and "current officer?" with that date passed in. An officer must also be a current member.
- `DevelopmentData` seeds three sample logins (officer, member, guest) when there are no customers. Their shared password is never in the code: it's read from the `SampleAccounts:Password` setting (user secrets for `dotnet run`, `SAMPLE_ACCOUNT_PASSWORD` in `.env` for Docker). If it isn't set, the sample logins are skipped with a warning. Codacy flagged the first version, which had the password in the code. Setup is in `backend/README.md`.
- Tests: `MembershipSchemaTests` covers the model rules, `date` columns on PostgreSQL, member status, the club time zone, the current-member and current-officer rules, and the one-open-title index.
- If you use the SQLite fallback, delete `backend/CCOS.Api/ccos-dev.db` once so it rebuilds with the new tables.

## 2026-10-26 · Officer product Save button works after a validation error

- Checked the officer product create, edit and delete pages end to end against `CCOS.Api` in a browser: create, edit, deactivate from the dashboard, reactivate with the Active box on Edit, and the "not found" page all work.
- Fixed: after the server showed a message (for example "member price cannot be greater than the regular price"), fixing the field and clicking Save did nothing. Clicking moved focus off the field, the validator cleared the message, the form got shorter and Save moved about 50px up before the click finished. `product-create.js` now keeps focus in place when Save is pressed with the mouse, so the click lands and the form submits. Used by both Create and Edit.
- Noted (not changed): the event form has the same layout and may have the same problem.

## 2026-10-19 · Code comments and spacing pass

- Added `///` summaries to every class, record and public method that didn't have one: the data layer (`AppDbContext`, entities, `UtcDateTimeConverter`), `TicketBookingRepository` and its helper types, the API (`Program.cs`, `ProductsController`, `DevelopmentData`), the shared request records, the website `Program.cs`, services, Razor page models (public pages and the officer product, event and venue pages) and the schema tests.
- Added short `//` notes above the non-obvious steps: why `TicketBookingRepository` sorts events before locking them, how the single conditional `UPDATE` stops overselling, why `Event.RowVersion` uses `xmin`, why products use a query filter, and the "try, catch, show a friendly message" blocks on the officer product pages.
- Added blank lines between logical blocks in the files above.
- Renamed a few short names to full words to match the no-abbreviations rule: `ev`, `e`, `t`, `v`, `c` and `p` in lambdas and parameters (`eventInfo`, `ticketType`, `venue`, `category`, `product`), and `products` to `product` in `Officer/Products/Edit.cshtml.cs` where it held a single product.
- No behavior changes. Only comments, blank lines and those renames.
- Docs: `docs/CODING_STANDARDS.md` now spells out the comment rules, and the README mentions them under Build, Test, and CI.
- Taskfile: every task now prints a short "starting" line and a "done" line, so a quiet command no longer looks like it did nothing. `task test` also lists each test as it runs.
- Replaced constant arrays passed to methods (`[nameof(MemberPrice)]`, the expected column lists in the schema tests) with `static readonly` fields, as the analyzer suggests (CA1861).
- Noted (not changed): `Class1.cs` in `CCOS.Shared` and the `/weatherforecast` sample in `CCOS.Api/Program.cs` are leftover template code that nothing uses.

## 2026-10-14 · CAR-45 Shared PostgreSQL 17 database with EF Core migrations

- `docker-compose.yml`: `ccos-db` is PostgreSQL 17 (`postgres:17`) on port 5432, with the named volume `ccos-data`. The password comes from `.env`, and `.env.example` (committed) has the shared dev password, so nobody has to invent one.
- `CCOS.Data`, `CCOS.Api` and `AppDbContextFactory` use the Npgsql provider (`Npgsql.EntityFrameworkCore.PostgreSQL`). EF Core is pinned to 10.0.12 in `CCOS.Data` so every project builds against the same version.
- `AppDbContext`: check constraints and query filters use PostgreSQL syntax, times are `timestamp(0) with time zone` with `now()` defaults.
- Event concurrency uses PostgreSQL's built-in `xmin` column (`uint RowVersion`, type `xid`) as the EF Core concurrency token. Ticket booking is still one conditional `UPDATE`, so CAR-30 overselling stays blocked.
- Migrations: the old set was replaced by one fresh `InitialPostgresSchema` migration. `dotnet ef database update` builds every table from nothing.
- `CCOS.Api` has a `UserSecretsId`. The API reads `ConnectionStrings:CCOS` from user secrets. With no connection string, Development still falls back to the SQLite sample file.
- `AppDbContextFactory` (used by `dotnet ef`) reads the same user secret, or the `CCOS_CONNECTION_STRING` environment variable in CI. It stops with a message that points to the setup steps if neither exists. Added `Microsoft.Extensions.Configuration.UserSecrets` to `CCOS.Data` for this.
- Added `.config/dotnet-tools.json` so `dotnet tool restore` installs the pinned `dotnet ef` (10.0.12).
- Tests: the schema test that checked SQL Server's `rowversion` now checks the PostgreSQL `xmin` setup. It only builds the model, so it needs no running database.
- Taskfile: new `task migrate`, `task up` and `task reset` check `POSTGRES_PASSWORD`, `task db` starts PostgreSQL.
- CI: waits for PostgreSQL with `pg_isready`, then applies every migration with `dotnet ef database update` before checking the API and website.
- The `ccos-api` container now uses PostgreSQL too (it was on its own SQLite file). `docker-compose.yml` hands it `ConnectionStrings__CCOS` pointing at `ccos-db`, built from the `.env` values, so the website, API and database containers all share one database. It also fixes the API container crash loop from the SQLite column type. Run `task migrate` once after the first `task up`.
- Ports written down in one place (README and `docs/database-setup.md`): website 8080, API 8081 (8080 inside the container), database 5432, each overridable with `WEB_PORT`, `API_PORT` or `POSTGRES_PORT` in `.env`.
- Docs: `backend/README.md` has the full setup steps (Docker Desktop or Podman, start the container, user secrets, migrations, run the API, fixing a password mismatch). `docs/database-setup.md` rewritten for PostgreSQL and DBeaver. README tech stack, database setup and CI sections, the proposal tech stack, the schema docs, the ERD and the soft delete docs now say PostgreSQL.

## 2026-10-13 · CAR-45 Run the API and website in containers

- Added `backend/CCOS.Api/Dockerfile` and `frontend/CCOS.Web/Dockerfile` (.NET 10, multi-stage build, runs as the non-root `app` user, listens on 8080 inside the container).
- `docker-compose.yml` now runs three containers: `ccos-db`, `ccos-api` (<http://localhost:8081>) and `ccos-web` (<http://localhost:8080>). The website reaches the API by its service name (`http://ccos-api:8080/`).
- Added `.dockerignore` so `.env`, `bin/`, `obj/` and local `.db` files never go into an image.
- Taskfile: `task up` now builds and starts the whole app, new `task db` starts only Postgres, `task logs` shows all three, `task reset` rebuilds too.
- CI: the database job is now "App starts". It runs `task up`, checks Postgres, then checks `/api/products` and the website's `/Products` page both answer.
- `.env.example`: optional `WEB_PORT` and `API_PORT` overrides.
- Fixed two formatting nits `task lint` caught (a double space in the API's `Program.cs`, using order in `Pages/Index.cshtml.cs`).
- Note: the API still uses its own SQLite file with sample data, not Postgres. Switching it over is separate database work.
- README: new Run the Whole App in Containers section, tech stack now says Razor Pages, structure tree updated. `docs/database-setup.md`: DB-only command and Task table updated.

## 2026-10-13 · CAR-45 Code style, linting, and Dependabot

- Added `.editorconfig` with the team's code style (4-space indents, file-scoped namespaces, `var`, braces, `_camelCase` private fields). Style rules are suggestions, so they never break the build. EF migrations are skipped, and test names can use underscores.
- Added `Directory.Build.props` so every project runs Microsoft's recommended code checks (analyzers). They show up as build warnings, not errors.
- Taskfile: added `task format` (fixes formatting) and `task lint` (checks it without changing files).
- CI: added a Check formatting step that runs `task lint` between build and test.
- Added `.github/dependabot.yml`: weekly update PRs for NuGet packages (Microsoft packages grouped into one PR) and GitHub Actions.
- README: Build, Test, and CI section now covers code style, testing tools (xUnit + `Microsoft.AspNetCore.Mvc.Testing`, since the frontend is Razor Pages), and Dependabot; structure tree updated.
- `docs/database-setup.md`: Task table mentions format and lint.

## 2026-10-13 · CAR-45 Podman support and Task shortcuts

- Added `Taskfile.yml` with `task up`, `task down`, `task logs`, and `task reset`. Uses Docker by default; set `CONTAINER=podman` in `.env` to use Podman.
- Taskfile: `task up` and `task reset` now stop with a clear message if `.env` is missing or `POSTGRES_PASSWORD` is blank; `up` and `reset` have `task --summary` help text.
- `.env.example`: added a commented-out `CONTAINER=podman` line.
- Added `task build` and `task test`, plus a GitHub Actions workflow (`.github/workflows/ci.yml`) that installs Task and runs build, test, and a database start/stop check on every push and PR.
- `docker-compose.yml` now uses the full image name `docker.io/library/postgres:16` so Podman pulls it without asking which registry. Docker works the same as before.
- `docs/database-setup.md`: added a Using Podman section (machine setup, `podman compose`, optional `docker` alias, gotchas).
- README: Local Database Setup and tech stack now mention Podman and the `task` shortcuts; new Build, Test, and CI section; `Taskfile.yml` and the CI workflow added to the structure tree.
- `docs/database-setup.md`: added a Shortcuts with Task section.

## 2026-10-12 · CAR-45 Local Postgres setup

- Added `docker-compose.yml` to run PostgreSQL 16 locally in Docker. Settings come from a `.env` file.
- Added `.env.example` as the template; `.gitignore` now lets it through while still ignoring the real `.env`.
- Added `docs/database-setup.md` with setup steps, DBeaver connection info, troubleshooting, and Postgres vs SQLite notes for the team.
- README: added a Local Database Setup section and updated the tech stack.

## 2026-10-05 · Schema sync

- ERD: added the CAR-30 event and ticket changes (`TICKET_REGISTRATION`, `Events` start/end times, `TicketsSold`, `IsActive`, `RowVersion`, `Venues.IsActive`, `Products.ProductType`), CAR-24's `OrderLines.ProductNameSnapshot`, and the `ADMIN` → `MEMBER` link from CAR-28. The ERD now renders as a diagram on GitHub.
- Schema doc: replaced the outdated hand-written SQL with pointers to the migrations, the ERD and the design docs.
- Lifecycle audit doc: updated the Member, Officer, Venue, Event and Ticket rows to match CAR-28 and CAR-30.

## 2026-10-04 · CAR-30 Event, ticket and venue schema

- Tickets are Products with `ProductType = 'Ticket'`; each admission is a `TicketRegistrations` row.
- `Events.TicketsSold` with a `CHECK` against `TicketCapacity` blocks overselling in the database.

## 2026-10-01 · CAR-28 Membership lifecycle

- Member status (Active/Expired/Inactive) is worked out from `IsActive` + `MemberExpiration`; `IsCurrent` removed.
- Member rows are never deleted; foreign keys into `Customers` and `Members` are `NO ACTION`.

## 2026-09-25 · CAR-24 Product soft delete

- "Delete" archives a product (`IsActive = 0`); officers can't hard-delete.
- Global query filter hides archived products; order history reads snapshots from `OrderLines`.
