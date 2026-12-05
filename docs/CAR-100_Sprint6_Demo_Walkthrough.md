# CAR-100: Sprint 6 Demo Walkthrough

**Issue:** CAR-100 · **Author:** Dylan Morzfeld · **Last updated:** 2026-11-30 · **For:** Sprint 6 review

A click path through everything Sprint 6 built, in the same order as slide 6 of the review deck. Sprint 6 goal: members can order merch and tickets, RSVP, and see it all in My orders; officers can manage orders and see who's coming; and CCOS runs on Azure. Dylan presents the whole demo while a teammate drives: they do the "Do this" column, and Dylan talks through the "Show this" column. Run it on a fresh `Dev` in Docker. Everything below is merged into Dev (#219, #220, #221, #223, #229, the merch photos #230, and last night's walkthrough fixes #237 to #240). The Azure site runs `main`, which has Sprint 6 but not #230 or #237 to #240 yet, so demo on localhost.

## Before the demo

1. `git checkout Dev`, then `git pull`
2. `docker compose down -v`, then `docker compose up --build -d`. This gives a fresh database with the sample products, events and logins. `SAMPLE_ACCOUNT_PASSWORD` must be set in `.env`.
3. Open <http://localhost:8080> once so the first page load isn't slow during the demo.
4. Make the browser window full width (1024px or wider) so the sidebar shows. Zoom the browser to 110–125% so the room can read it, and give the driver the sample password ahead of time.
5. Prep a second order so the officer list has more than one: log in as `guest@ccos.test`, add 1 Club T-Shirt and 1 Resume and LinkedIn Night ticket to the cart, check out, then **log out**.

## Sample logins

All use the password in `.env` (`SAMPLE_ACCOUNT_PASSWORD`).

| Login | Header says | Sees |
| --- | --- | --- |
| `officer@ccos.test` | Hi, Officer | Member prices and every officer page, including Orders |
| `member@ccos.test` | Hi, Member | Member prices, free member RSVPs |
| `guest@ccos.test` | Hi, Guest | Regular prices only |

## Demo click path (about 12 minutes)

### Shop and check out (CAR-92, CAR-93, CAR-91, CAR-103)

Say: one cart holds merch and event tickets together, and checkout turns it into a single order you pay for in person.

| # | Do this | Show this |
| --- | --- | --- |
| 1 | Signed out, Merch → **Club Hoodie**, Qty 2, **Add to cart** | The merch has real photos now (#230). "Added" message, and the sidebar's **Cart** link shows a count of 2 |
| 2 | Events → **Capture the Flag Night**, **Add to cart** 1 ticket | A paid event has **Add to cart only**, no RSVP button (one button per event, from Seng's review) |
| 3 | Sidebar: **Cart** | The hoodie and the CTF ticket in one cart, with line totals and an order summary |
| 4 | Change the hoodie to 50, **Update** | Lowered to 42 with a note: you can't order more than what's in stock (no browser pop-up since CAR-106). The cart also caps any item at 100 (CAR-103). |
| 5 | Set it back to 1, **Update**, then **Checkout** | Signed out, so it sends you to **Log in** first |
| 6 | Log in as `member@ccos.test` | Back on checkout with **member prices** (Hoodie $28, CTF $5) |
| 7 | **Place order** | The button turns into "Placing order…" so a double click can't order twice. Then **"Your order is reserved"**: the order number, items, total and "Status: Pending (pay in person)". The cart is empty now. |

Talking point: if stock drops while someone is checking out, checkout stops and marks the line ("Changed from 12 to 5: that's all that's left.") instead of ordering an amount they didn't see (CAR-107, found in our own walkthrough).

### My orders (CAR-95)

Say: members can see everything they've ordered and what's coming up, all in one place.

| # | Do this | Show this |
| --- | --- | --- |
| 8 | Header: **My orders** | **Upcoming events** shows Capture the Flag Night with 1 ticket. Under **Orders** is the order just placed, with items ("1 × Capture the Flag Night – General"), total and a **Pending** tag. |

### RSVP (CAR-94, CAR-102)

Say: free events are one click. Paid events go through the cart, so the page only ever shows one button.

| # | Do this | Show this |
| --- | --- | --- |
| 9 | Events → **Intro to Linux Workshop** (still member) | Free for members, so the page shows **RSVP** only |
| 10 | Click **RSVP** | "You're going to Intro to Linux Workshop! It's in My orders too." The page says **You're going**, 1 ticket, with **Cancel RSVP**. |
| 11 | Header: **My orders** | The workshop is under Upcoming events too |
| 12 | Back to the workshop, **Cancel RSVP** | "Your RSVP is canceled and your seat was given back." |
| 13 | **Log out**, open the workshop again | Not free for a non-member ($5), so it shows **Add to cart** instead of RSVP |

Talking point: RSVPs and cancels are safe even if someone double-clicks or has two tabs open. You get one ticket, and the seat goes back once. The event also counts seats already sold, so a sold-out event can't go in the cart (CAR-102).

### Officers run the orders (CAR-96, CAR-97)

Say: officers can see every order, update it as people pay and pick up, and see who's coming to each event.

| # | Do this | Show this |
| --- | --- | --- |
| 14 | Log in as `officer@ccos.test` | The sidebar's Officers group now has **Orders** |
| 15 | Sidebar: **Orders** | The member's and the guest's orders: customer name, date, items (ticket lines name the event, CAR-109), total, status, and filter chips for Pending / Paid / Picked up / Canceled |
| 16 | On the member's order, **Mark paid**, then **Mark picked up** | Pending → Paid → Picked up. Picked up is final, so the buttons go away. |
| 17 | On the guest's order, **Cancel order** | It asks first ("Cancel order?"). After **Yes, cancel order**, it's Canceled, and the T-shirt stock and the event seat go back. |
| 18 | Click the **Canceled** chip | Only the guest's order |
| 19 | Sidebar: **Manage events**, open **Capture the Flag Night** | **1 of 50 going** |
| 20 | Click **Who's coming** | Member Sample · General × 1 · a **Picked up** tag |
| 21 | Back, then **Who's coming** on Resume and LinkedIn Night | "No one has signed up for this event yet": the guest's canceled order doesn't count |
| 22 | Optional: log in as member@ and open **My orders** | The order now says **Picked up** |

## Teammates' Sprint 6 work

Ask each owner what they want to show.

| Story | Owner | Status (Nov 29) | What to show |
| --- | --- | --- | --- |
| CAR-91 Place an order API | Blu | Done | One order for merch and tickets, with stock and seats checked as it's placed |
| CAR-98 / CAR-53 Deploy to Azure, Azure PostgreSQL | Blu | Done | The live site: <https://ccos-web-caret26.azurewebsites.net/> (open it a minute early; the free tier sleeps) |
| CAR-87 Troy's hosting and payment answers | Blu | Done | Azure for hosting, and payments aren't online yet (pay in person) |
| CAR-96 Officer orders list | Seng | Done | Steps 14–18 above |
| CAR-97 Who's coming | Seng | Done | Steps 19–21 above |
| CAR-99 Sprint 6 QA | Seng | In progress | QA results. The walkthrough found CAR-106 to CAR-111, and the four bugs (CAR-106 to CAR-109) are already fixed. |
| CAR-101 Merge Dev into main | Seng | Merged (#231) | Sprint 6 is on the Azure site. The photos and last night's fixes go up with the next Dev → main merge. |
| Merch photos (#230) | Blu | Merged | Real product photos on the store and product pages |

## Known gaps (don't click on stage)

| Thing | Where | Comes in |
| --- | --- | --- |
| Paying online | Checkout | Not yet (Troy's call); orders are pay in person |
| Two checkout tabs can place the same order twice | Checkout | CAR-104 (backlog) |
| An expired sign-in shows "couldn't load" instead of Log in | My orders | CAR-105 (backlog) |
| Undo an accidental Mark paid or Cancel | Officer Orders | CAR-110 (backlog) |
| Officers adding or replacing product photos | Products | CAR-111 (backlog) |
| Someone with 3 tickets shows as 3 rows | Who's coming | Backlog idea: group by person |
| Members-only Hackathon shows 0 going | Manage events | Sample data only: its 12 "sold" seats have no real tickets |
| Photos and the CAR-106 to CAR-109 fixes on the hosted site | Azure | The next Dev → main merge |

## Wrap-up

- Sprint 6 goal: members can shop, check out and RSVP, officers can manage orders and see who's coming, and CCOS is live on Azure. All seven feature stories (CAR-91 to CAR-97) are merged, plus the cart fixes CAR-102 and CAR-103.
- Found in review and logged for later: CAR-104 (duplicate orders from two tabs) and CAR-105 (expired sign-in on My orders).
- Found in our own walkthrough the night before: four bugs, all fixed and merged (CAR-106 Qty pop-up, CAR-107 checkout lowering without warning, CAR-108 order card labels, CAR-109 event names on order lines), plus two new stories for later (CAR-110 undo, CAR-111 photo upload).
- Next: [Sprint 7 focus, once planned].
