### Slice 52 — Amazon KDP: a tracked per-book QR code, the elinsoft address and the paperback's own month

**Status:** built

**Touches:** `src/PrintTheDamnBook.Core/Kdp/` (`KdpCoverWording`, `KdpFrontMatterWording`, a new `KdpTrackedLink`), the place in `src/PrintTheDamnBook.Kdp/` where a book's credits are read for the KDP build, `src/PrintTheDamnBook.Kdp/Cover/KdpCoverDocument.cs`, `src/PrintTheDamnBook.Kdp/Styling/KdpMatterPages.cs`, tests in `tests/PrintTheDamnBook.Core.Tests/Kdp/` and `tests/PrintTheDamnBook.Kdp.Tests/`.

**Migrations:** none

**Depends on:** Slice 46 (merged).

#### Why

The owner (2026-12-09, Happy Birthday Seagull): "Change the qr code and the url. the url should be elinsoft.co.uk/dino. the qr code should be pointing to the go.elinsoft that we are using to track how people are ending up in our apps and it should say the category is books and say the name of the book." And: the book says November 2026 although it is December and the book is still being updated.

The printed date came from the store book's `added` date (ReadTheStupidText `book.json` `added: 2026-11-29`, packed as `BackCover.Month: 2026-11`). The app's back cover keeps that date; the paperback gets its own.

#### Decisions (owner 2026-12-09; desk details)

1. The printed short address on the Dino page is `elinsoft.co.uk/dino` (one constant, `KdpCoverWording.DinoShortAddress`), on every book.
2. The QR code (back cover and last interior page) opens a go.elinsoft campaign link: `https://go.elinsoft.co.uk/books/paperback-<name>-<lang>-<yymm>?q=1`.
   - `books` is the existing go.elinsoft target for the paperbacks section of the Dino page (ReadTheStupidText `worker/campaign-links.ts`, `TARGETS.books`), so the category is books with no Worker change.
   - The slug must match the Worker's pattern `<channel>-<audience>-<lang>-<yymm>[-<n>]` (each part `a-z0-9`, at most 64 characters in all), or every scan is counted as `other` and the book's name is lost. So the book's name is one part with no hyphens: `paperback-happybirthdayseagull-en-2612`. The owner's examples (`book/Happy-Birthday-Seagull`, `book-happy-birthday-seagull`) would be a 404 (no `book` target) or counted as `other`.
   - `<name>`: the book's title, lower-cased, letters `a-z` and digits only (accents folded: é → e). When that leaves fewer than 3 characters (a title in Arabic or Persian script, Japanese, Chinese, Russian), the book id, letters and digits only (lower-case, hyphens dropped, so a slug id like `freddy-and-the-slipper` gives `freddyandtheslipper`), instead. Either name is cut to 30 characters so the QR stays version 5; the whole slug is also cut to at most 64 characters.
   - `<lang>`: the build's language code, primary part, lower-case (`en`, `fa`).
   - `<yymm>`: the paperback's month (decision 3).
   - The QR is still made only by QRCoder `PngByteQRCode` (`KdpQrCode.Png`). The longer URL must still scan at the printed size; a test decodes nothing, but checks the PNG is made and the module count is reported.
3. The paperback's month is the month the KDP files are built (UTC), not the store book's `added` month. It replaces the month and year in the credits used by the KDP interior (date line, © year) and the back cover credits, in one place, before any wording is built. The clock is passed in (`TimeProvider` or a `DateOnly`), never read inside Core. A rebuild in a later month moves the date and the QR month with it.
4. All URL, slug and month maths live in Core (`KdpTrackedLink`, a pure function of title, book id, language and month). The Kdp project only draws the PNG of the URL it is given.

#### Items

- [x] `KdpTrackedLink.For(title, bookId, language, month)` returns the URL of decision 2.
- [x] `KdpCoverWording.DinoShortAddress` = `elinsoft.co.uk/dino`; `DinoReaderUrl` is no longer used for the QR (renamed `DinoPageUrl`, kept only as the plain fallback when a QR is drawn with no tracked link, e.g. in tests).
- [x] Back cover QR (`KdpCoverDocument.BackQr`) and Dino page QR (`KdpMatterPages.Dino`) draw the tracked link of the book being built.
- [x] The KDP credits carry the build month (decision 3), with the clock injected (`KdpExportRequest.Clock`, a `TimeProvider`, null = system; `KdpEdition.WithMonth` in Core applies it once after the book is read).
- [x] `check-report.md` names the QR link and the printed month, so the owner can read them without opening the PDF (an `## Edition` section).

#### Tests

- Core: slug for "Happy Birthday Seagull", en, 2026-12 → `https://go.elinsoft.co.uk/books/paperback-happybirthdayseagull-en-2612?q=1`; the slug part (without `?q=1`) matches `^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})$` and is ≤ 64 chars; accented title folds; an Arabic-script title falls back to the id prefix; a very long title is cut to fit 64; `fa-IR` → `fa`.
- Core: the front matter's date line for credits made 2026-11 and a build month of 2026-12 reads "December 2026"; the © line reads the build year.
- Kdp: the QR PNG for a tracked link is made (non-empty); the Dino page address text is `elinsoft.co.uk/dino`.
- Update the existing tests that assert `dinoreader.sirous.uk` for the KDP wording (`KdpCoverWordingAndBandTests`, `KdpFrontPagesTests`, `KdpCoverRedesignTests`). Leave the store client tests (`DinoStoreCatalog`, `dinoreader.sirous.uk` API host) untouched.

#### Not yet verified

- A phone scan of the printed QR on the proof copy.

#### Built (2026-12-09)

- `KdpTrackedLink` (slug: title folded to a-z0-9 with ß→ss, ø→o etc.; non-Latin titles use the book id folded the same way; name at most 30 characters so the link stays at most 84 bytes, QR version 5 at ECC M). `KdpEdition.WithMonth` puts the build month on the credits once in `KdpExporter` (`KdpExportRequest.Clock`, system clock by default).
- `check-report.md` has an `## Edition` section with the printed month and the QR link.
- Happy Birthday Seagull (en) rebuilt with it: the Dino page reads `elinsoft.co.uk/dino`, credits and back cover read "December 2026", QR link `https://go.elinsoft.co.uk/books/paperback-happybirthdayseagull-en-2612?q=1`. The owner accepted that book's inner pages on 2026-12-09 ("the inner pages are good").
- Tests: 1340 passed (Core 986, App 78, Kdp 276); format clean.
- Kept as is (owner asked for the book's name): each language edition's name comes from its own title, so scans of one book in two languages are counted under different names.

#### Lift to CLAUDE.md (index pass)

- Replace "The Dino page's short address is the one constant `dinoreader.sirous.uk`" with: the Dino page prints `elinsoft.co.uk/dino`; the QR codes open the per-book go.elinsoft link built only by Core `KdpTrackedLink`; the printed month and © year are the build month (`KdpEdition`), not the store book's `added` month. (Slice 52)

## Review

- High pass: `D:\print-the-damn-book-worktrees\reviews\s52-high.md` (1 important: id fallback kept only hex digits; 4 nits; all fixed).
- Medium pass: `D:\print-the-damn-book-worktrees\reviews\s52-medium.md` (1 important: 12-character id cut made books collide, fixed with the 30-character cap; nits fixed except per-language names, kept, and CLAUDE.md, left for the index pass).
