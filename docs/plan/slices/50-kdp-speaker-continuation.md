# Slice 50: find the speaker of continued quotes and "thought" lines

**Status:** built (rebuild of Happy Birthday Seagull, item 4, follows the merge)
**Touches:** `src/PrintTheDamnBook.Core/Kdp/Styling/StoryQuotes.cs`, `src/PrintTheDamnBook.Core/Kdp/Styling/StoryLexicon.cs`, `src/PrintTheDamnBook.Kdp/Styling/KdpStyleSetup.cs` and `KdpStyleSheetWriter.cs` (warning text), `tests/PrintTheDamnBook.Core.Tests/` (Kdp styling tests)

## Why

On Happy Birthday Seagull the report said quotes on story pages 7, 10, 12, 14 and 16 had no speaker, and they stayed in ink. The owner: "they all
have a clear speaker. why couldnt you find them?" (2026-12-07). Read from the book's text and `StoryQuotes.cs`:

- Page 7: `"…so much!" said Kathryn. "And now your friends are coming over…"`: the second quote is cut off from "said Kathryn" by the full stop,
  so the finder gives it no speaker.
- Pages 10 and 14: `"…" thought Seagull. "…"`: "thought" is not a speech verb, and the second quote has the page 7 problem.
- Page 16: `"Hooray!" everyone cheered.`; page 12: `"…" everybody sang.`: no single cast name.

## Decisions

- **A continued quote keeps its speaker:** a quote with no attribution of its own, in the same paragraph right after a quote whose speaker is
  known, with only its attribution clause between them (`"…" said Kathryn. "…"`), gets that speaker. A quote after narration that names
  another character, or after a new paragraph, does not.
- **"thought" and "cheered" are speech verbs** (with "thinks"/"cheers"), so `thought Seagull` attributes like `said Seagull`. A thought is
  styled like speech.
- **Group quotes stay in ink** for now (`everybody sang`, `everyone cheered`): no single colour fits; the owner has not chosen a group colour.
  The report's warning for them should say "a group" rather than "a pronoun or no attribution".
- The rest of R5 stays as it is.

## Items

1. Core `StoryLexicon`: add thought, thinks, cheered, cheers to `SpeechVerbs`.
2. Core `StoryQuotes`: continued-quote rule above; unit tests from the HBS text of pages 7, 10, 14 (continued quote gets Kathryn / Seagull),
   page 16 and 12 (group: null), and a negative case (a quote after narration naming another character keeps its own result).
3. The warning text for an unattributed quote names group quotes as "a group" (where it is built).
4. Rebuild Happy Birthday Seagull (en) in `D:\print-the-damn-book-worktrees\kdp-hbs\tmp\kdp-out\Happy Birthday Seagull v2.hd-en` with
   `--other-books D:/high-res-books --books-out D:/print-the-damn-book-worktrees/kdpbuild/tmp/kdp-out --previews`; the warning lists only pages 12
   and 16.

## Review

- High: D:\print-the-damn-book-worktrees\reviews\s50-high.md (6 fixed, 1 skipped)
- Medium: D:\print-the-damn-book-worktrees\reviews\s50-medium.md (3 fixed)
- Check: D:\print-the-damn-book-worktrees\reviews\s50-check.md (3 fixed, 3 skipped)
- Check 2: D:\print-the-damn-book-worktrees\reviews\s50-check2.md (2 fixed)
- Check 3: D:\print-the-damn-book-worktrees\reviews\s50-check3.md (0 important, 3 nits skipped: rare wordings `cheered Seagull on` keeps HasVerb, `quietly thought Seagull` finds no speaker, a reply after the attribution is the known limit above)

#### From review

- Skipped #7 (`reviews/s50-high.md`): "The `**Touches:**` line omits `src/PrintTheDamnBook.Kdp/StyleSheet/KdpStyleSheetWriter.cs` and `src/PrintTheDamnBook.Kdp/Styling/KdpStyleSetup.cs` (Item 3)." - the caller fixed Touches itself and the Review section is filled at ship.
- Skipped #2 (`reviews/s50-check.md`): "StoryQuotes.cs:29, important: a continued quote also inherits IsSong." - intended behaviour: high-review #3 asked that a continued sung quote stays a song; only the exact attribution clause may sit between the quotes, so a spoken reply cannot inherit.
- Skipped #3 (`reviews/s50-check.md`): "StoryVoices.cs:59, nit: IsAttribution false for any clause whose only verbs" - intended behaviour: the high-review #4 fix restored the old refrain behaviour for those clauses.
- Skipped #6 (`reviews/s50-check.md`): "StoryQuotes.cs:24, nit: `"Are you coming?" asked Kathryn. "Yes!"` gives "Yes!"" - known limit: the slice's Decisions only cover a quote continued by its own speaker.
