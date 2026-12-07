# CAR-121: Final Demo (Alumni Presentation)

**Issue:** CAR-121 · **Author:** Dylan Morzfeld · **Last updated:** 2026-12-07 · **For:** Alumni presentation, Dec 9

This isn't a test run like the sprint walkthroughs. It's the pitch for why the Cyber Cougars should use CCOS. Dylan talks and Blu drives: she does the "Do this" column, and Dylan says the "Why it matters" column in his own words. It takes about 8 minutes and runs on the live Azure site.

## The pitch in one line

The club has merch, but it's never been promoted or priced, and there's no real way to run events. CCOS gives the merch a storefront, gives members one place to shop and sign up, and gives officers one place to run it all.

## Before the demo (Blu)

1. Open <https://ccos-web-caret26.azurewebsites.net/> a few minutes early and click around once. The free tier goes to sleep, so the first load is slow.
2. Full-width browser window, zoomed to 110–125% so the room can read it.
3. Have a photo file on the laptop (JPEG or PNG under 5 MB) for step 9.
4. Make sure the member login's cart is empty.
5. Logins needed: **member** and **officer** (Blu has them).

## Open (about 1 minute, no clicking)

Say: The club actually has merch, but it's never been promoted, and it's never had prices set. Most members don't even know it exists. Events have the same problem: there's no sign-up, so nobody knows how many people are coming until they show up. And being a member doesn't get you anything you can see. We built CCOS so the club has one place for all of it, and it's live right now.

## Demo

### A member buys merch and a ticket

| # | Do this | Why it matters |
| --- | --- | --- |
| 1 | Open the site, signed out | The club's merch finally has a storefront: photos of the real merch, a price on everything, and anyone can browse without an account. This is how it gets promoted. |
| 2 | Sidebar: **Events** | Every upcoming event, with where and when. Each one gets a banner on its own, so officers don't have to design anything. |
| 3 | Open **Capture the Flag Night**, **Add to cart**. Then Merch → **Club Hoodie**, **Add to cart** | Merch and event tickets go in the **same cart**. One checkout instead of chasing down two different officers. |
| 4 | Sidebar: **Cart**, then **Checkout**, then log in with the **member** login | As soon as a member logs in, the prices drop (hoodie $35 → $28, CTF $10 → $5). Membership finally has a benefit you can see. These are our sample prices, and officers set the real ones. |
| 5 | **Place order** | The order is reserved and the stock and seat are held. They pay in person, so nothing changes for the club's money yet. |
| 6 | Header: **My orders** | Everything they've bought and every event they're going to, in one place. No more "did I sign up for that?" |

Optional, if there's time: on **Intro to Linux Workshop**, click **RSVP**. Free events are one click.

### An officer runs event night

| # | Do this | Why it matters |
| --- | --- | --- |
| 7 | **Log out**, log in with the **officer** login, sidebar: **Orders** | Every order in one list, filtered by Pending, Paid and Picked up. It's the money and the merch table, all on one screen. |
| 8 | On the member's order: **Mark paid**, confirm. Then **Mark picked up**, confirm | When someone pays at the table, one tap. It asks first so nobody changes an order by accident, and it records **which officer** did it and when. That's accountability for club money. |
| 9 | Sidebar: **Product dashboard**, **Edit** on **Study Guide**, choose the photo, **Save** | Officers run the store themselves: they set the prices and member prices, add new merch and upload photos. The club can finally put prices on what it has, with no developer needed after we graduate. |
| 10 | Sidebar: **Manage events**, open **Capture the Flag Night**, click **Who's coming** | Who's coming and how many tickets each person has. Officers can plan food, room size and check-in before the night, instead of guessing. |

## Close (about 1 minute)

Say:

- It's live today at the address on screen, and it runs on Azure.
- The club's merch finally has prices and a place to be seen.
- Members get one place to shop and sign up, and a reason to be a member.
- Officers get one place to run orders, merch and events, with a record of who did what.
- It's built so the next officers can run it without us: they add products, events and venues from the site.
- What's next: online payments (orders are pay in person for now), and pages for managing members and officers.

## Cheat sheet for Blu (don't show)

| If this comes up | What to do |
| --- | --- |
| Someone asks if those are the real prices | No, they're sample prices. The club has never set prices, so officers set them in the Product dashboard. |
| Someone asks about paying online | Not yet. Orders are pay in person, and online payment is the next step. |
| A page is slow to load | Free tier waking up. Wait a few seconds, don't click twice. |
| The `@ccos.test` sample logins | Don't use them on Azure. Use your accounts. |
| Members-only Hackathon shows 0 going | Sample data, skip it. |
| Someone asks how members or officers get set up | Done in the database for now. A page for it is on the list. |
| Something breaks | Go back to **Merch** in the sidebar and keep going. A bad link shows a friendly page with buttons back. |
