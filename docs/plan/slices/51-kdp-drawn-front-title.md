### Slice 51 — Amazon KDP: a front cover whose picture already carries its title

**Status:** built

**Touches:** `src/PrintTheDamnBook.Core/Kdp/` (`KdpBookSettings` and its `kdp.json` read/write), `src/PrintTheDamnBook.Cli/KdpCommandLine.cs`,
`src/PrintTheDamnBook.Kdp/Cover/` (`KdpCover.cs`, `KdpCoverDocument.cs`, which also writes the report line),
`tests/PrintTheDamnBook.Core.Tests/Kdp/`, `tests/PrintTheDamnBook.Kdp.Tests/`, `.claude/skills/kdp-crop/SKILL.md`, `.claude/agents/kdp-crop-check.md`,
`docs/plan/slices/51-kdp-drawn-front-title.md` (new)

**Migrations:** none

**Depends on:** Slice 37, 48 (merged).

#### Why

Owner, 2026-12-07: the new Happy Birthday Seagull front picture has the title "HAPPY BIRTHDAY SEAGULL" drawn on a navy banner (made with ChatGPT).
The tool always adds Slice 48's gold title on top, so the cover would show the title twice. Owner: "the banner is better ... use the drawn banner."

#### Decisions (owner, 2026-12-07; desk details)

- **A per-book choice "the front picture carries its own title":** `kdp.json` `covers.front.text` gains `"drawnTitle": true` (with `forOffsetPx`, like
  every words choice), set only by the CLI: `--text front=drawn` (and `--text front=clear` removes it, as today). `back=drawn` is refused with the reason.
- **With it, the front draws no title at all** (no text, no shadow, no box needed). The author line (Slice 48) still draws as today: its saved
  `covers.front.author` box, else the bottom-band fallback. No title box means no title overlap check for the author box.
- **Crop guard:** the choice is kept only for the crop it was made for, like every words choice: if the front's `cropOffsetPx` differs from
  `forOffsetPx` the tool warns "made for another crop" and, since a doubled or missing title both look wrong, still draws no title but says
  so in the warning, so the owner looks at the window (the drawn banner may be cut).
- **Report:** `check-report.md` `## Cover` says `Front title: drawn in the picture (owner's choice)` instead of the title line; the PDF's text layer has
  no title text on the front (KDP matches the cover by eye; the owner chose this).
- **kdp-crop skill and kdp-crop-check agent:** when the front copy shows a title already lettered into the picture, the agent answers
  `front text | drawn | <reason>` and the skill passes `--text front=drawn`; the window must keep the whole drawn title (banner included) inside the
  safe margin. Its `front author` line is unchanged.
- Old `kdp.json` files still read; only books built from now on change.

#### Items

1. Core: `drawnTitle` in the front text choice, round trip, old files read, `back` refused.
2. CLI: `--text front=drawn`, usage text, error for `back=drawn`.
3. Kdp: no title drawn when chosen, author line still drawn, report line; stale-crop warning.
4. Skill and agent text.
5. Happy Birthday Seagull (en): rebuild in `D:\print-the-damn-book-worktrees\hbs3` with `--text front=drawn` (front offset 75 keeps the banner whole),
   then the page check of the cover.

#### Tests

- Core: round trip with and without `drawnTitle`; an old file with a box still reads; `back=drawn` refused.
- Kdp: with `drawnTitle` the front's text layer holds the author line once and no title text; without it, unchanged (title once).
- CLI: `--text front=drawn` parses; `--text back=drawn` fails with the reason.

#### Built (2026-12-08)

- Items 1-4 built; 1314 tests pass, format clean.
- Item 5: Happy Birthday Seagull (en) rebuilt in hbs3 with `--text front=drawn` (exit 0); report says
  `Front title: drawn in the picture (owner's choice)`, author line in the bottom band (fallback).
- Changed from the plan (review): with a drawn title the crop agent must still give a `front author` box clear of the banner, and a
  bottom-band fallback in drawn mode is a cover warning (the tool cannot see the banner). `KdpCoverText.Colors` throws for a drawn choice.
- **Not yet verified** (owner): the HBS front by eye, that the author line in the bottom band does not touch the drawn banner; no PDF
  rasteriser is installed here, so no agent looked at it.

## Review

- D:\print-the-damn-book-worktrees\reviews\s51-high.md (1 important, 4 nits; 1-4 fixed, 5 fixed in this file)
- D:\print-the-damn-book-worktrees\reviews\s51-medium.md (1 important, 4 nits; 1 and 5 fixed, 2-4 skipped as nits)
- D:\print-the-damn-book-worktrees\reviews\s51-check.md (no blockers; 2 low skipped: absence test, repeated note)
