# TODOs

## Nice to have

### Better form validation

- [ ] Show clear, field-level error messages, starting with the Create an account form
- [ ] Show which password rules are met as the user types, not only after submit
- [ ] Use plain wording in errors (for example, "Add a symbol" instead of "non alphanumeric character")

### Accessibility

- [ ] Screen readers: check form labels, and add ARIA attributes where native HTML isn't enough
- [ ] Screen readers: link hints and errors to their fields (`aria-describedby`, `aria-invalid`) and announce new errors
- [ ] Screen readers: check landmarks, heading order, and button and link names
- [ ] Images: add meaningful alt text, and use `alt=""` for decorative images
- [ ] Keyboard: make every action reachable by keyboard, in a logical tab order
- [ ] Keyboard: show a visible focus indicator and add a "Skip to content" link
- [ ] Keyboard: manage focus in menus and dialogs (Escape closes, focus returns to the trigger)

### What's already in place (code review, not screen reader tested)

- Form fields have labels or `aria-label`s
- Visible focus outlines; the hidden image file inputs show focus on their drop area
- The menu and event options close on Escape and return focus
- Confirmation dialogs use native `showModal()`, focus the safe button, and return focus on close
- Product photos have alt text; decorative icons use `aria-hidden`

Specific gaps are marked with `TODO:` comments in `frontend/CCOS.Web`.

## Final sweep (not now)

- [ ] Replace `var` and short names in older code to match `docs/CODING_STANDARDS.md` (C#, Razor and JavaScript; skip libraries and migrations)
