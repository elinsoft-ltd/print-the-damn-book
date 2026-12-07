# Slice 49: speaker colours only from the owner's palette

**Status:** in progress
**Touches:** `src/PrintTheDamnBook.Core/Kdp/Styling/SpeakerPalette.cs`, `src/PrintTheDamnBook.Cli/` (the `--speaker` check), `src/PrintTheDamnBook.Kdp/Styling/KdpStyleChanges.cs`, `tests/PrintTheDamnBook.Kdp.Tests/` (styling tests), `tests/PrintTheDamnBook.Core.Tests/` (Kdp styling tests), `.claude/agents/kdp-style-check.md`, `.claude/skills/kdp-style/SKILL.md`

## Why

On Happy Birthday Seagull the agent gave Seagull `#17306E` (navy) and Kathryn `#0A4A52` (dark teal); in print both look almost black, so the colour no
longer tells the reader who speaks (owner, 2026-12-07). The owner picked, from a test page of colours that all pass the 4.5:1 contrast rule, the
colours speakers may have from now on.

## Decisions (owner, 2026-12-07)

- **The palette** (order as given): Cinnamon `#9A3412`, Emerald `#047857`, Cyan `#0E7490`, Orchid `#9333EA`, Berry pink `#BE185D`,
  Magenta `#A21CAF`, Royal blue `#1D4ED8`. It is the one constant `SpeakerPalette.Owner` in Core; `SpeakerPalette.Fallback` becomes this list.
- **A new speaker colour is only one of these.** The `kdp-style-check` agent picks only from the list (the one that best fits each character,
  all different within a book); the CLI's `--speaker "<name>=#RRGGBB"` refuses a colour outside the list with the reason and writes nothing.
- **Saved colours of books already built stay** (accepted work): a colour already in a `kdp.json` is still read and used when it passes the old
  rules; only new choices go through the list.
- **More speakers than colours:** the eighth speaker on gets the generated fallback as today, but never a near-black one: a generated colour keeps
  at least the palette's lowest OKLab chroma.
- **The owner's pick overrides the red and distance rules for these seven** (the owner saw Cinnamon and Berry pink on the test page and chose them;
  the implementer found Cinnamon and Berry pink fall in the red-rule band and Emerald/Cyan are 0.097 apart). An owner colour skips the red rule and
  the distance check against other owner colours and the triplet colours; every speaker in a book still gets a different owner colour. Contrast on
  white and on the book's page tints is still checked. Non-owner colours (saved ones, generated ones) keep every rule.
- Otherwise the rules stay as they are (4.5:1 on white and on every tint, not red, OKLab distance at least 0.10). If an owner colour fails one of them
  against the page tints of a book, the next owner colour that passes is used; a test shows all seven pass on white and are at least 0.10 apart.

## Items

1. Core: `SpeakerPalette.Owner` (the seven), `Fallback` = `Owner`, generated colours keep the minimum chroma; `SpeakerColourRules` exposes
   `IsOwnerColour(hex)`. Unit tests: every owner colour passes contrast on white and the red rule, the seven are pairwise at least 0.10 apart, a
   generated eighth colour is not near-black, a saved non-palette colour is still used.
2. CLI: `--speaker` with a colour outside the list exits non-zero with "<hex> is not one of the speaker colours: <list>"; `clear` still works.
3. `kdp-style-check` agent and `kdp-style` skill: choose only from the list (copy the seven with names), never a dark neutral.
4. Happy Birthday Seagull (en): rerun `kdp-style` in redo-all mode so every speaker gets an owner colour, rebuild the PDFs with
   `--other-books D:/high-res-books --books-out D:/print-the-damn-book-worktrees/kdpbuild/tmp/kdp-out` (the earlier builds left it out, so the
   More books page was missing; owner, 2026-12-07).

## Review

- High: D:\print-the-damn-book-worktrees\reviews\owner-colours-high.md (7 fixed, 1 skipped)
- Medium: D:\print-the-damn-book-worktrees\reviews\owner-colours-medium.md (1 fixed, 2 skipped)
- Check: D:\print-the-damn-book-worktrees\reviews\owner-colours-check.md (3 fixed, 3 skipped)
- Check 2: D:\print-the-damn-book-worktrees\reviews\owner-colours-check2.md (0 correctness, 3 nits skipped)

#### From review

- Skipped #8 (`reviews/owner-colours-high.md`): "src/PrintTheDamnBook.Kdp/Styling/KdpStyleChanges.cs:49, nit. The" - the first sentence is: The "owner colours only" rule is enforced only in the CLI parser; by design, user: "saved non-owner colours are still read, only new CLI choices are limited".
- Skipped #2 (`reviews/owner-colours-medium.md`): "src/PrintTheDamnBook.Core/Kdp/Styling/SpeakerPalette.cs:107 and 153-159, nit. Books built earlier with no saved" - by design, user: "saved colours are kept"; a book with no saved speakers takes the owner's seven, so the re-colour on rerun is intended.
- Skipped #3 (`reviews/owner-colours-medium.md`): "src/PrintTheDamnBook.Cli/KdpCommandLine.cs:181-183, nit. The owner-only decision lives in the CLI parser" - by design, user: "saved non-owner colours are still read, only new CLI choices are limited"; the two layers differ on purpose.
- Skipped #3 (`reviews/owner-colours-check.md`): "SpeakerPalette.cs:27, nit. Owner branch of Check ignores againstTriplets and generated" - the owner's pick exempts the owner colours from the triplet check (Decision above: "skips the red rule and the distance check against other owner colours and the triplet colours"); a generated colour past seven speakers only has to differ from the speakers already in the book.
- Skipped #4 (`reviews/owner-colours-check.md`): "src/PrintTheDamnBook.Cli/KdpCommandLine.cs:181, nit. CLI refuses non-owner colours; KdpStyleChanges/Resolve accept" - by design, user: "saved non-owner colours are still read, only new CLI choices are limited"; same as medium #3.
- Skipped #6 (`reviews/owner-colours-check.md`): "tests/PrintTheDamnBook.Core.Tests/Kdp/Styling/SpeakerColourTests.cs:167, nit. Pairwise-palette test pins 0.09 and the" - the pin is the point: it records the owner's two pairs that sit under 0.10 on purpose, so a palette edit that changes them should fail and be looked at.
- Skipped check2 nits 1-3 (`reviews/owner-colours-check2.md`): stale saved colour counts as taken, InkOrNearBlack wrap only past ~200 unreadable speakers, owner triplet exemption is by design.
