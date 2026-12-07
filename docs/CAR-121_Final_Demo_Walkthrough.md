# CAR-121: Final Demo Walkthrough (Alumni Presentation)

**Issue:** CAR-121 · **Author:** Dylan Morzfeld · **Last updated:** 2026-12-07 · **For:** Alumni presentation, Dec 9

The demo is slide 5 of the presentation ("Let's see it work"). It tells one story: Dylan, as a member, hears about Capture the Flag Night, signs up and grabs a hoodie, and then Blu, as the officer, runs the night of the event. Dylan presents while Blu drives: she does the "Do this" column, and Dylan talks through the "Show this" column. It takes about 12 minutes on the live Azure site. With the slides and questions, the whole presentation is 20–30 minutes.

## Before the demo

1. Open <https://ccos-web-caret26.azurewebsites.net/> a few minutes early and click around once. The free tier goes to sleep, so the first load is slow.
2. Make the browser window full width (1024px or wider) so the sidebar shows. Zoom the browser to 110–125% so the room can read it.
3. Have a photo file on the laptop (JPEG or PNG under 5 MB) for step 13.
4. Make sure the member login's cart is empty, and that it has no RSVP for Intro to Linux Workshop.
5. Prep a second order to cancel in step 11: log in with the **guest** login (Seng's account), add 1 Club T-Shirt to the cart, check out, then **log out**.
6. For step 16, have a phone ready with the site open, or know how to turn on the phone view in DevTools (390px wide).

## Logins

Blu has the emails and passwords. Each one is a team member's account, so their name shows on screen.

| Login | Account | Sees |
| --- | --- | --- |
| **Member** | Dylan's account | Member prices, free member RSVPs |
| **Officer** | Blu's account | Member prices and every officer page |
| **Guest** | Seng's account (a normal sign-up, no membership) | Regular prices only |

## Into the demo (slide 5, "Let's see it work")

The demo follows Dylan as the member and Blu as the officer through a single event. Dylan tells his part in first person ("I"), starting as a member opening the site for the first time. It goes from the day it's announced to the night it happens, in the same order as the chips on slide 5: **Shop → Cart → Checkout → RSVP → My orders → Officer view**.

Say: Let's see it work. I'm a member of the club, and I just heard Capture the Flag Night was announced. I've never been on the club's site before, so let's start there.

## Demo click path (about 12 minutes)

### Shop: my first time on the site

Say: I open the site to check out CTF Night. I'm not even logged in yet, and I can already look around.

| # | Do this | Show this |
| --- | --- | --- |
| 1 | Signed out, open the site | The first thing I see is the club's merch, with real photos and a price on everything. I didn't even know the club had merch. |
| 2 | Sidebar: **Events** | There's Capture the Flag Night, with every other upcoming event, each with where and when and its own banner. |

### Cart and Checkout: I sign up and grab a hoodie

Say: I'm going. And while I'm here, that hoodie looked pretty good too.

| # | Do this | Show this |
| --- | --- | --- |
| 3 | Open **Capture the Flag Night**, **Add to cart**. Then Merch → **Club Hoodie**, **Add to cart** | My ticket and the hoodie go in the same cart, and the **Cart** count goes up with each one. |
| 4 | Sidebar: **Cart**, then **Checkout** | To check out, it asks me to **Log in**. |
| 5 | Log in with the **member** login (Dylan's account) | I'm a member, so my prices drop: hoodie $35 → $28, ticket $10 → $5. My membership just paid off. A student who isn't a member can do all of this too, at the regular price. |
| 6 | **Place order** | **"Your order is reserved."** My hoodie and my seat are held, and I'll pay in person. |

### RSVP and My orders: I plan my week

Say: While I'm on the site, I notice the club has a free Linux workshop that week too.

| # | Do this | Show this |
| --- | --- | --- |
| 7 | Events → **Intro to Linux Workshop**, click **RSVP** | It's free for members, so it's one click: "You're going." My seat is counted right away. |
| 8 | Header: **My orders** | Both events are under **Upcoming events**, and my hoodie and CTF ticket are under **Orders**. Everything I signed up for, in one place. |

### Officer view: the night of the event

Say: Now fast forward to Capture the Flag Night. Blu is the officer at the door, and I walk up.

| # | Do this | Show this |
| --- | --- | --- |
| 9 | **Log out**, log in with the **officer** login (Blu's account), sidebar: **Orders** | The officer pulls up Orders. Every order is in one list, including mine, and can be filtered by Pending, Paid, Picked up and Canceled. |
| 10 | On Dylan's order, **Mark paid** and confirm. Then **Mark picked up** and confirm | I pay and grab my hoodie. The officer marks it **Paid**, then **Picked up**, and the site records which officer did it and when: "Marked picked up by" Blu's name and the time. |
| 11 | On Seng's order, **Cancel order**, then **Yes, cancel order** | Another student, who isn't a member, ordered a T-shirt but can't make it. The officer cancels it, and the T-shirt goes right back in stock. |
| 12 | Sidebar: **Manage events**, open **Capture the Flag Night**, click **Who's coming** | Before doors open, the officer checks who's coming. I'm on the list with my ticket, marked **Picked up**. |

### Officer view: after the event

Say: The night's over. The hoodie was a hit, and the officer has a little cleanup to do in the store.

| # | Do this | Show this |
| --- | --- | --- |
| 13 | Sidebar: **Product dashboard**, **Edit** on **Study Guide**, choose the photo file, **Save** | The officer adds a photo to the study guide for next week's workshop, and it shows in the store right away. |
| 14 | Back on the Product dashboard, **Remove product** on **Club Notebook** and confirm | The club is retiring the notebook, so the officer takes it off the store. It's marked **Removed**, with "Removed by" Blu's name and the time. |
| 15 | **Edit** on Club Notebook, tick **Show in the store**, **Save** | Nothing was deleted, so old orders still show the notebook. If the club ever brings it back, one checkbox puts it back in the store. |

### Anywhere, on a phone

Say: And I never needed a laptop for any of it.

| # | Do this | Show this |
| --- | --- | --- |
| 16 | Show the site on a phone (or the phone view in DevTools) | Merch, the cart, checkout and My orders all fit a phone, so I could have done the whole thing from my phone, right at the event. |

## Back to the slides

Say: So from my first click to the night of the event: I found the event, got my member price and signed up in a couple of minutes, and Blu ran the whole night from one screen. Back to the slides.

## Cheat sheet (don't show)

| If this comes up | What to do |
| --- | --- |
| Someone asks about paying online | Not yet. Orders are pay in person, and online payment is the next step. |
| A page is slow to load | Free tier waking up. Wait a few seconds, don't click twice. |
| Someone asks how members or officers get set up | Done in the database for now. A page for it is on the list. |
| Something breaks | Go back to **Merch** in the sidebar and keep going. A bad link shows a friendly page with buttons back. |
