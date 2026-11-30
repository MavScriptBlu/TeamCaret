# Frontend Documentation

Frontend documentation for the CCOS Blazor WebAssembly application.

## Contents

- [Merch photos](#merch-photos): where the product pictures live and how a product gets one

## Merch photos

The store shows real Cyber Cougars merch photos on the product cards, the product page, the
officer product list, and as the banner across the top of the Merch page.

- The files live in `frontend/CCOS.Web/wwwroot/Images/Merch/`. They're JPEGs shrunk down to
  800-1600px wide so the store loads fast.
- The database doesn't have an image field yet, so `Services/ProductPhotos.cs` picks the photo
  from words in the product name. That means a product an officer adds later still gets a photo
  if its name says what it is.

| Words in the name | Photo |
| --- | --- |
| hoodie, hoody, sweatshirt, crewneck | `club-hoodie.jpg` (plus `logo-closeup.jpg` on the product page) |
| shirt, tee, tshirt | `logo-closeup.jpg` |
| sticker, decal | `sticker-pack.jpg` |
| notebook, notepad, journal | `club-notebook.jpg` |
| tumbler, bottle, cup | `club-tumbler.jpg` |
| hat, cap, beanie | `club-hat.jpg` |

- `merch-lineup.jpg` (everything laid out together) is the banner on `/Products`.
- No match means no photo: the card and product page keep the gray placeholder icon.
- Matching is on whole words and ignores case, so "TRUCKER HAT" gets the hat but "Chatbot
  Workshop" doesn't.
- To add a photo: drop the JPEG in `Images/Merch/`, add a `ProductPhoto` and a `PhotoRule` line
  in `ProductPhotos.cs`, and add it to `ProductPhotosTests.EveryPhoto_FileExistsInWwwroot`.
- When the team adds an image field to products, this lookup can turn into the fallback for
  products that don't have one.

## Tech Stack

- **Framework**: Blazor WebAssembly (.NET 10.0)
- **Styling**: CSS (consider adding component library)
- **State**: Blazor component state + service injection

## Folder Structure (in codebase)

```
frontend/
├── Components/     # Reusable Blazor components
├── Pages/          # Page-level components (routed)
├── Services/       # HTTP clients and business logic
├── Shared/         # Shared layouts and nav
└── wwwroot/        # Static assets
```

## Adding Documentation

When documenting frontend features, consider:
- Component API and props
- State management patterns
- Styling conventions
- Accessibility requirements
