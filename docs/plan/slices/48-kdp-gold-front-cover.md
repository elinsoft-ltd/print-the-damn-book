### Slice 48 — Amazon KDP: a gold storybook title and the author's name on the front cover

*Built 2026-12-07 on `feat/kdp-gold-front-cover`, merged as PR #114 (0b78160), look on a printed proof not yet checked.*

**Touches:** `src/PrintTheDamnBook.App/Fonts/` (two new OFL font files and their licence), `src/PrintTheDamnBook.App/Services/FontLicences.cs`,
`src/PrintTheDamnBook.Kdp/KdpFonts.cs`, `src/PrintTheDamnBook.Kdp/PrintTheDamnBook.Kdp.csproj`, `src/PrintTheDamnBook.Kdp/Cover/`,
`src/PrintTheDamnBook.Core/Kdp/` (cover wording, text-box maths, `KdpBookSettings`), `src/PrintTheDamnBook.Cli/`,
`tests/PrintTheDamnBook.Core.Tests/`, `tests/PrintTheDamnBook.Kdp.Tests/`, `.claude/agents/kdp-crop-check.md`, `.claude/skills/kdp-crop/`,
`docs/plan/slices/48-kdp-gold-front-cover.md` (new)

**Migrations:** none

**Depends on:** Slice 37, 41, 45 (merged).

#### Why

Owner, 2026-12-07, building Happy Birthday Seagull: "the skill for the front cover is aweful! it should use better font, and gold color
instead of black. and should write the authors name in the same page", with a photo of six classic children's paperback covers as the
look: a big decorative title at the top in warm gold with a dark edge, and the author's name in spaced capitals near the bottom of the
front, in the same gold. Owner: "fix the skill".

This replaces Slice 37's rule "the front carries the title only" (CLAUDE.md, Rules: cover words): the front now carries the title and
the author line. The back keeps its credit lines.

#### Decisions (desk, 2026-12-07)

- **Fonts:** title in **Cinzel Decorative Bold**, author line in **Cinzel Bold** (both SIL Open Font License 1.1, Google Fonts,
  `github.com/google/fonts` `ofl/cinzeldecorative` and `ofl/cinzel`; Cinzel is a variable font there: use a static Bold instance, or
  the variable file only if QuestPDF/SkiaSharp embeds the Bold weight correctly, checked by `KdpPdfInspector.CheckFonts` and a test).
  Files go in the App's `Fonts/` with `Cinzel-LICENSE.txt`, linked into the Kdp project as embedded resources like Andika (never a
  second copy), registered in `KdpFonts`, listed in `Services/FontLicences`. Latin-script titles only: a title with characters Cinzel
  lacks (Arabic script, CJK) keeps today's `StoryFont.For(title)` font; the gold colour and the author line still apply.
- **Colour:** the front title and the author line are always gold **#F2C94C** with a dark shadow. The shadow is the existing soft
  shadow (`KdpSoftShadow`, one blurred PNG under the real text) in **#2B1A05** unless the saved choice gives a shadow colour; the saved
  `text` colour of `covers.front.text` is ignored for the front from now on (old `kdp.json` files still read). The back cover and the
  Dino block keep the agent's colours.
- **Author line:** the book's author names (the same names the back credit's story line uses: Core `BackCoverWording` / `DinoCredits`
  `StoryBy`; for a retold book, the reteller's name), upper-case, joined with " & ", e.g. "ASHKAN SIROUS", "ELHAM SHAFIEI GOL & ASHKAN
  SIROUS". Built only in Core (new `KdpCoverWording.FrontAuthorLine` or the like), never in the Kdp project. A book with no author name
  has no author line (report warning). Letter-spacing about 0.1 em.
- **Placement:** the author line has its own box, `covers.front.author` in `kdp.json` (`box` as fractions of the trim panel, plus
  `forOffsetPx` like `text`), set only by a new CLI flag `--author-text front=<left>,<top>,<width>,<height>` (and `=clear`). Box maths in
  Core `KdpTextBoxMaths` (safe margin; must not overlap the title box). With no saved box (or an unusable one, a "fallback" warning)
  the line goes in a bottom band: centred, its baseline about 0.55 in above the trim's bottom edge, inside the safe margin.
- **Size:** the title is fitted to its box at the largest size that fits (as today); the author line at the largest of 22/20/18/16/14 pt
  that fits its box on one line (shrinking a cover line is allowed; this is not story text).
- **Crop agent and skill:** `kdp-crop-check` answers a new line `front author | box=<left>,<top>,<width>,<height> | <reason>` (no
  colours: they are fixed), placed by the same rule as every block (largest calm area, never over a character or animal, no overlap with
  the title), preferring the lower part of the window like the photo. Its `front text` line keeps its format; the skill passes its
  shadow colour only. `kdp-crop` passes `--author-text`. The report (`check-report.md`, `## Cover`) names the author line and its source.
- Only books built from now on change. No other book is rebuilt by this slice.

#### Tests

- Core: author line wording (one author, two authors, retold book, none); author box maths (safe margin, overlap with the title box
  refused, fallback band position); `kdp.json` round trip with and without `covers.front.author`, old files still read.
- Kdp: the cover PDF embeds every font (Cinzel Decorative, Cinzel); the front words are drawn in #F2C94C; the author text appears once
  in the PDF's text layer; a CJK title falls back to its story font.

#### Built

- [x] Gold #F2C94C Cinzel Decorative Bold title, Cinzel Bold author line in spaced capitals, both with the dark soft shadow.
- [x] `covers.front.author` box in `kdp.json`, set by the CLI `--author-text`.
- [x] Fallback author band at the bottom, then at the top; the calm-band title fallback avoids the author band.
- [x] `IsCinzelSafe` built from both fonts' cmaps, with a drift test (`KdpCinzelCoverageTests.cs`).
- [x] Report facts when the title or author falls back to the story font or to a fallback place.
- [x] `kdp-crop-check` answers a `front author` line; the `kdp-crop` skill passes `--author-text`.

#### Changed while building

- Cinzel is a variable font upstream and QuestPDF would not embed it, so a static Bold instance (wght=700) was made with fonttools `varLib.instancer` for both fonts.
- Two licence files: `Cinzel-LICENSE.txt` and `CinzelDecorative-LICENSE.txt`.
- The fallback author band is 0.45 in tall (baseline about 0.65 in up, not 0.55): a 0.3 in band forced 14 pt.
- `KdpTextFit.cs`, `KdpExporter.cs` and `KdpCheckReport.cs` changed, outside the Touches line.
- A book with no author gets `KdpCover.NoAuthorWarning`.
- A CJK title cannot render at all in QuestPDF today (pre-existing, not changed here).

#### Review

Findings files (outside the repo):

- `D:\print-the-damn-book-worktrees\reviews\gold-cover-high.md` (high pass)
- `D:\print-the-damn-book-worktrees\reviews\gold-cover-medium.md` (medium pass)

*From review:*

- review read: `D:/print-the-damn-book-worktrees/reviews/gold-cover-high.md` findings 6/6 "IsCinzelSafe accepts code points the bundled Cinzel fonts lack"
- High #1, #2, #4, #6 fixed.
- Skipped #3 (`reviews/gold-cover-high.md`): "Turkish/Azeri i must become" - the coordinator skipped it: every author in `kdp/catalog.json` is an English-spelled name with no dotted or dotless i, and only English KDP books are built today, so invariant upper-casing gives the right line for every book that can reach this code; a Turkish or Azeri author would need a culture on the author record, which nothing holds yet.
- Skipped #5 (`reviews/gold-cover-high.md`): "no contrast warning on a pale band" - the coordinator skipped it; the Decisions fix the front colour as always gold #F2C94C.
- review read: `D:/print-the-damn-book-worktrees/reviews/gold-cover-medium.md` findings 5/5 "author line can still print over a saved title box"
- Medium #1, #4, #5 fixed.
- Skipped #2 (`reviews/gold-cover-medium.md`): "a saved front text colour is silently ignored" - by design: the user asked "gold color instead of black", and the Colour decision says the saved `text` colour of `covers.front.text` is ignored for the front from now on.
- Skipped #3 (`reviews/gold-cover-medium.md`): "fallback title is always gold" - by design: the user asked "gold color instead of black", and the Colour decision fixes the front title as always gold #F2C94C with a dark shadow.

#### Changed after merge

- 2026-12-07, owner feedback while building Happy Birthday Seagull: the first agent pick for the front title box was 0.35 wide and came out at about 30% of the cover, too small. The front title box must now be at least 0.70 of the window wide (a classic paperback title spanning the cover). Balloons, flags, masts, bunting, sails and sky count as scenery the title may sit over; never a character's face or an animal. If no calm area that wide exists, the agent picks the widest scenery strip of at least 0.70 and says so, rather than a small empty patch. Applied in `.claude/agents/kdp-crop-check.md` and `.claude/skills/kdp-crop/SKILL.md`.

#### For CLAUDE.md (lifted 2026-12-07)

- Replace "The front carries the title only; the credits are on the back." with "The front carries the gold Cinzel title and the author line (Slice 48: docs/plan/slices/48-kdp-gold-front-cover.md); the credits are on the back."

#### Not yet verified

- [owner] The look on a printed proof.
- [session] The `kdp-crop-check` `front author` line has not yet run on a real book; it runs first on Happy Birthday Seagull in this session.
