# CAR-121: Final Demo Walkthrough (Alumni Presentation)

**Issue:** CAR-121 · **Author:** Dylan Morzfeld · **Last updated:** 2026-12-07 · **For:** Alumni presentation, Dec 9

The demo is slide 5 of the presentation ("Let's see it work"). It tells the story of the club with CCOS: a member finds the merch, buys a ticket and gear, and signs up for events, then an officer runs event night. Dylan presents while Blu drives: she does the "Do this" column, and Dylan talks through the "Show this" column. It takes about 12 minutes on the live Azure site. With the slides and questions, the whole presentation is 20–30 minutes.

## Before the demo

1. Open <https://ccos-web-caret26.azurewebsites.net/> a few minutes early and click around once. The free tier goes to sleep, so the first load is slow.
2. Make the browser window full width (1024px or wider) so the sidebar shows. Zoom the browser to 110–125% so the room can read it.
3. Have a photo file on the laptop (JPEG or PNG under 5 MB) for step 13.
4. Make sure the member login's cart is empty, and that it has no RSVP for Intro to Linux Workshop.
5. Prep a second order to cancel in step 11: log in with the **guest** login, add 1 Club T-Shirt to the cart, check out, then **log out**.
6. For step 16, have a phone ready with the site open, or know how to turn on the phone view in DevTools (390px wide).

## Logins

Blu has the emails and passwords.

| Login | What it is | Sees |
| --- | --- | --- |
| **Member** | Club member, not an officer | Member prices, free member RSVPs |
| **Officer** | Officer account | Member prices and every officer page |
| **Guest** | A normal sign-up with no membership | Regular prices only |

## Into the demo (slide 5, "Let's see it work")

Slide 3 laid out the problem: merch orders live in DMs, forms and side chats, nobody knows how many seats an event has left, and officers track it all by hand. Slide 4 is the answer: one spot to shop the club and show up. The demo proves it, in the same order as the chips on slide 5: **Shop → Cart → Checkout → RSVP → My orders → Officer view**.

Say: Let's see it work. We'll follow a member from browsing the shop all the way through, then switch to what an officer sees.

## Demo click path (about 12 minutes)

### Shop

Say: A member hears there's a Capture the Flag Night coming up and opens the club's site. Anyone can look around without an account, and there's no DM or form to fill out.

| # | Do this | Show this |
| --- | --- | --- |
| 1 | Signed out, open the site | It opens on **Merch**: real photos of the club's merch and a price on everything. This is the merch most members didn't know existed. |
| 2 | Sidebar: **Events** | Every upcoming event with where and when. Each one gets its own banner from its name, so no officer had to design it. |

### Cart and Checkout

Say: One cart holds merch and event tickets together, so it's one checkout instead of a DM for the hoodie and a separate form for the event.

| # | Do this | Show this |
| --- | --- | --- |
| 3 | Open **Capture the Flag Night**, **Add to cart**. Then Merch → **Club Hoodie**, **Add to cart** | The sidebar's **Cart** count goes up with each one |
| 4 | Sidebar: **Cart**, then **Checkout** | Signed out, so it asks them to **Log in** first |
| 5 | Log in with the **member** login | Back on checkout with **member prices**: hoodie $35 → $28, ticket $10 → $5. Being a member finally means something you can see. Students who aren't members can still sign up and buy at the regular price, so it's open to everyone (slide 10). |
| 6 | **Place order** | **"Your order is reserved"**: the order number, items, total and "Pending (pay in person)". The hoodie and the seat are held for them. |

Talking point: these are sample prices. The club has never set prices, so officers set the real ones from the site.

### RSVP and My orders

Say: Free events are one click, and members see everything they've ordered and everything they're going to, in one place.

| # | Do this | Show this |
| --- | --- | --- |
| 7 | Events → **Intro to Linux Workshop**, click **RSVP** | Free for members, so it's one click: "You're going." The seat is counted right away, so the club always knows how many seats are left (slide 3, point 02). |
| 8 | Header: **My orders** | **Upcoming events** shows Capture the Flag Night and the Linux workshop. Under **Orders** is the order they just placed, with a **Pending** tag. |

### Officer view: event night

Say: Now it's the night of the event, and an officer is running the table. Everything they need is on one screen, and the site records who did what.

| # | Do this | Show this |
| --- | --- | --- |
| 9 | **Log out**, log in with the **officer** login, sidebar: **Orders** | Every order in one list, with filters for Pending, Paid, Picked up and Canceled. No more orders scattered across DMs, forms and side chats (slide 3, point 01). |
| 10 | On the member's order, **Mark paid** and confirm. Then **Mark picked up** and confirm | It asks first both times, so a stray tap can't change an order. Then **Paid**, then **Picked up**, with "Marked picked up by [officer's name]" and the time under it. No more tracking by hand (slide 3, point 03), and it's accountability for club money. |
| 11 | On the guest's order, **Cancel order**, then **Yes, cancel order** | This one is from a student who isn't a member, which is why it shows regular prices. They can't make it. The order is **Canceled**, and the T-shirt goes back in stock on its own, so the store never sells something the club doesn't have. |
| 12 | Sidebar: **Manage events**, open **Capture the Flag Night**, click **Who's coming** | Each person once with their ticket count: the member with **General × 1** and a **Picked up** tag. Officers can plan food, the room and check-in ahead of time. |

### Officer view: the store

Say: Officers run the store themselves, so the club doesn't need a developer after we graduate.

| # | Do this | Show this |
| --- | --- | --- |
| 13 | Sidebar: **Product dashboard**, **Edit** on **Study Guide**, choose the photo file, **Save** | The new photo shows on the Study Guide in the store right away. Officers set prices and member prices on the same page. |
| 14 | Back on the Product dashboard, **Remove product** on **Club Notebook** and confirm | It's marked **Removed**, with "Removed by [officer's name]" and the time. It's off the store, but nothing is deleted, so old orders still make sense. |
| 15 | **Edit** on Club Notebook, tick **Show in the store**, **Save** | It's back in the store, like when a new box of notebooks comes in |

### Anywhere, on a phone

| # | Do this | Show this |
| --- | --- | --- |
| 16 | Show the site on a phone (or the phone view in DevTools) | Merch, the cart, checkout, My orders and the officer pages all fit a phone screen, so members can order or check their tickets right at the event |

## Back to the slides

Say: So that's all three problems from slide 3 handled: orders in one place instead of DMs and forms, seats counted as people sign up, and officers working from one screen instead of by hand. Back to the slides.

## Cheat sheet (don't show)

| If this comes up | What to do |
| --- | --- |
| Someone asks if those are the real prices | No, they're sample prices. Officers set the real ones in the Product dashboard. |
| Someone asks about paying online | Not yet. Orders are pay in person, and online payment is the next step. |
| A page is slow to load | Free tier waking up. Wait a few seconds, don't click twice. |
| The `@ccos.test` sample logins | Don't use them on Azure. Use Blu's accounts. |
| Members-only Hackathon shows 0 going | Sample data, skip it. |
| Someone asks how members or officers get set up | Done in the database for now. A page for it is on the list. |
| Something breaks | Go back to **Merch** in the sidebar and keep going. A bad link shows a friendly page with buttons back. |
