### Slice 39 — Amazon KDP: languages, keeping published books up to date, series and cross-links

*Planned 2026-11-20 with the owner (interactive session, RefineScope). Merged 2026-12-07 with the old Slices 33 and 40
(owner decision, 2026-12-07: one request is one slice; a part that must wait for another part stays in the same slice).
Nothing was built for 39, 33 or 40 at the merge (their items were all open, no open PR); 40 items A and B were taken over by Slice 43.*

**Touches:** `tools/kdp-robot/` (new, from Slice 38), `kdp/catalog.json` (new, from Slice 38), `kdp/listings/`, `kdp/author/` (new),
`.claude/skills/kdp-listing/`, `.claude/skills/kdp-publish/` (new, from Slice 38),
`src/PrintTheDamnBook.Core/Kdp/` (including `KdpFrontMatterWording.cs` and `KdpPagePlan.cs`, new, from an earlier KDP slice),
`src/PrintTheDamnBook.Kdp/` (new, from an earlier KDP slice), `tests/PrintTheDamnBook.Core.Tests/Kdp/`,
`tests/PrintTheDamnBook.Kdp.Tests/`, `docs/plan/slices/39-kdp-robot-languages-and-updates.md`

**Migrations:** none

**Depends on:** Slice 38 (the robot and catalog); Slices 27–31 (the KDP build); Slice 32 for Farsi/Arabic (Kindle only); ReadTheStupidText
Slice 423 (the short links) before the QR codes point at them. Slice 37 overlaps (`src/PrintTheDamnBook.Kdp/` cover drawing): run after it.
The old Slice 33 and 40 parts are in this file under their own headings below; their "starts after" links to each other are dropped.

#### Why

Every book exists in 15 languages (`en` plus `ar da de es fa fi fr ja nb nl pt ru sv zh`, from
`content/dino/love-from-seagull-island/translations/` in ReadTheStupidText), and the owner will add books and languages
over time. Adding a language or fixing a description must be one command, not a day in the KDP website.

#### Decisions

Approved by the owner, 2026-11-20: **all languages from day one** (RefineScope answer 1, "agree. handles all
languages"). This lifts the "English first, other languages only after the first two paperbacks sell" gate on the paperback-language work (now the "From Slice 33" part below). Kindle (Slice 32) keeps its gate.

Decided by this planning session, 2026-11-20:
- **Languages KDP cannot print are skipped and listed, not forced.** The "From Slice 33" part below records that KDP prints no Arabic or Farsi
  paperbacks; those wait for the Kindle edition (Slice 32's gate). Chinese and Japanese paperback support is checked on
  KDP's supported-languages help page (cite URL and date here) before they are built. The robot reads the language list
  from the catalog and refuses a language KDP's list does not have.
- **Listings in every language** come from `kdp-listing` (title from `titles.json`, description and keywords written
  in that language, `check-listing.mjs` passing). No owner review round: the skill writes, checks and the robot drafts.
- **`sync`**: for every book and language in the catalog, read the live KDP page, compare it with the repo, and change
  only the fields that differ. A live book's edits stay as KDP's unpublished changes; the owner presses Publish. A field
  edited on KDP by hand that the repo doesn't know is shown in the summary and never overwritten without the owner's
  word in that session.
- **`sync --dry-run`** prints the differences and touches nothing.
- A new book or language is added by a catalog line plus its listing; `sync` creates the draft.

#### Work

- [ ] A. KDP supported-languages check for paperbacks (help page, dated), written into the catalog checker.
- [ ] B. `kdp-listing` writes and checks a listing for each supported language of each book.
- [ ] C. `sync` and `sync --dry-run` in the robot, field by field against `kdp/state/`; tests for "only changed fields",
  "hand edit on KDP is reported, not overwritten".
- [ ] D. `kdp-publish` skill gains "all languages of a book" and "everything in the catalog" runs, one title at a time,
  with one combined summary and a direct link per title.

#### Verification

- Unit tests for the diff and the unsupported-language refusal.
- Live `[session]`, owner signed in: `sync --dry-run` lists every book and language with its difference; `sync` on one
  second language of Freddy makes a draft; a second `sync --dry-run` shows no difference for it.

#### From Slice 33: other languages, right-to-left, Farsi/Arabic Kindle

*Old Slice 33, planned 2026-11-19 from the Scope Inbox doc
[2026-11-18-amazon-kdp-export.md](https://drive.google.com/file/d/16B6KoIGXtHRXaRS8VvQcopP5RyJhcUIM/view?usp=drivesdk)
(milestone 7). Same gate as Slice 32: starts only when the owner says the first two paperbacks sold enough (doc's kill
rule, 2026-11-18). The paperback-language part was unparked by the owner, 2026-11-20 (see Decisions above and below).*

**Why.** The Dino books exist in several languages. KDP prints paperbacks in many of them, but not in Farsi or Arabic (Kindle only;
KDP's Arabic page says paperback publishing for Arabic isn't currently available).

**Decisions (Slice 33)**

- Approved by the owner, 2026-11-20 (RefineScope for the KDP robot, answer 1, "agree. handles all languages"): the
  paperback languages are no longer parked behind the sales gate; they are built for the robot (the Slice 39 part above). Farsi and
  Arabic Kindle keep Slice 32's gate.
- Approved (doc): KDP-supported languages first (es, fr, de, pt, ...); Farsi/Arabic as Kindle only; a bilingual
  English–Farsi print via IngramSpark is later and not in this slice.
- Decided by this planning session, 2026-11-19: text comes from the `.dino` `Translations` through the same path as
  Slice 25's language switch; front and back matter wording per language in Core `KdpFrontMatterWording`; right-to-left
  books mirror the spread through Core `TextDirection` and use Vazirmatn via `StoryFont.For`, with Farsi digits from
  `PageNumbering.DigitsFor`. Arabic shaping in QuestPDF is checked with Vazirmatn first (QuestPDF supports content
  direction; shaping quality unconfirmed on 2026-11-19); if it fails, shaping moves to `SkiaSharp.HarfBuzz`.

**Work (Slice 33)**

- [ ] 33-A. Per-language front/back matter wording, unit tested.
- [ ] 33-B. Right-to-left page plan and rendering; a Farsi Freddy Kindle file.
- [ ] 33-C. `kdp-listing` writes listings per language.

**Verification (Slice 33)**

- Unit tests on both platforms; a Spanish Freddy paperback PDF and a Farsi Freddy Kindle file built, with the contact
  sheet checked by `kdp-visual-check` `[session]`.
- `[owner]` Upload one non-English paperback draft and the Farsi Kindle draft; KDP's warnings are written here.

#### From Slice 40: series, "Also by" page, author page, and a short link to the Dino app

*Old Slice 40, planned 2026-11-20 with the owner (interactive session, RefineScope). Items A and B were taken over by Slice 43
(`43-kdp-robot-full-draft.md`: its item C, done there); this slice keeps C, D and E.*

**Why.** The owner wants readers of one book to find the others: books of the same series linked, other books named, and the Dino
app reachable from every book, with a link that survives a future domain change.

**Decisions (Slice 40)**

Approved by the owner, 2026-11-20 (RefineScope):
- **Series "Little Seagull’s Big Adventures"** (answer 3) holds X Marks the Treasure and Love from Seagull Island. Each
  language gets its own series, numbered, so readers of one language see only books in that language.
- **Short links** (answer 4, "yes"): books print `https://dinoreader.sirous.uk/book/<book-id>`, which forwards to the
  Dino app page; if the owner buys a domain later, only the forward changes, never a printed book or a listing.
- Not objected to (defaults given with the answers): every book gets an **"Also by Elham Shafiei Gol and Ashkan Sirous"**
  page inside, with a QR code per book; the robot keeps the authors' **Amazon author page** (Author Central) up to date;
  **no web links in book descriptions** (KDP's link rules for Kindle books allow links only when they help the reader
  and ban other ebook stores, https://kdp.amazon.com/en_US/help/topic/GQ6JQ7FM6C72HE4X; no rule found for the description
  field, 2026-11-20).

Decided by this planning session, 2026-11-20 (open points the owner can change):
- The other 14 books keep series "Dino Stories" (the Freddy listing's existing series, Slice 31), unless the owner names
  other groups.
- Series order: Love from Seagull Island is book 1 and X Marks the Treasure book 2 until the owner says otherwise.
- The series name in other languages is translated by `kdp-listing` like the titles and stored in the catalog.

**Work (Slice 40)**

- [ ] 40-A. Catalog: series name per language and number per book; checker refuses two books with the same number in one
  series and language. (Taken over by Slice 43 item C, 2026-11-20; kept here as written.)
- [ ] 40-B. Robot: series fields on *Paperback Details* (KDP's "Add series details", https://kdp.amazon.com/en_US/help/topic/G201097560),
  and the series page description in KDP's series manager. (Taken over by Slice 43 item C; kept here as written.)
- [ ] 40-C. "Also by" page: Core `Kdp/` decides the page list (other books in the same language from the catalog, the
  series first) and where it sits in the page plan, keeping the page count even and within KDP's limits; the Kdp project
  draws it with a QR code per book to its short link (QRCoder `PngByteQRCode`, CLAUDE.md). Tests for order, page count
  and that each QR code decodes to its short link.
- [ ] 40-D. Back-cover QR code (Slice 36) points at `https://dinoreader.sirous.uk/book/<book-id>` once ReadTheStupidText
  Slice 423 is live (checked by a request returning the forward).
- [ ] 40-E. Author page: bio per language in `kdp/author/<lang>.md`; robot command `author` opens
  https://author.amazon.com, claims any book not yet on the page, and updates the bio; summary like Slice 38's.

**Verification (Slice 40)**

- Unit tests for 40-A and 40-C.
- Live `[session]`: `curl -sI https://dinoreader.sirous.uk/book/love-from-seagull-island` shows the forward; the two series
  books' drafts show the series and numbers; the author page lists the published books.
- `[owner]` publishes the drafts. The series page appears on Amazon about 72 hours after the books are live
  (https://kdp.amazon.com/help/topic/G83483M7NAQMBX46); checked by this repo's next live-checks session `[chrome]`.

#### Not yet verified

_(none yet; Slices 33 and 40 had none either)_
