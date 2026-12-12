### Slice 53 — Amazon KDP: a front cover whose picture already carries its author line

**Status:** built (2026-12-12), merged as PR #125 (c9c99cf)

**Touches:** `src/PrintTheDamnBook.Core/Kdp/` (`KdpBookSettings` and its `kdp.json` read/write), `src/PrintTheDamnBook.Cli/KdpCommandLine.cs`,
`src/PrintTheDamnBook.Kdp/Cover/` (`KdpCoverDocument.cs`, which also writes the report line), `src/PrintTheDamnBook.Kdp/KdpExporter.cs`,
`tests/PrintTheDamnBook.Core.Tests/Kdp/`, `tests/PrintTheDamnBook.Kdp.Tests/`, `.claude/skills/kdp-crop/SKILL.md`, `.claude/agents/kdp-crop-check.md`,
`docs/plan/slices/53-kdp-drawn-front-author.md` (new)

**Migrations:** none

**Depends on:** Slice 48, 51 (merged).

#### Why

Owner, 2026-12-12: new front covers for Freddy and the Slipper, Love from Seagull Island and X Marks the Treasure! carry both the title and the
author names lettered into the picture. Slice 51 stops the tool drawing a second title, but the tool still draws its gold author line, so the
names show twice and the gold line lands on the characters. The owner chose square redraws of the three covers (private KDP copies, not put
into the books or the shop), which keep the drawn author line.

#### Decisions (owner, 2026-12-12; desk details)

- **A per-book choice "the front picture carries its own author line":** `kdp.json` `covers.front.author` gains `"drawn": true` (with
  `forOffsetPx`, like every words choice), set only by the CLI: `--author-text front=drawn`; `--author-text front=clear` removes it, as today.
- **With it, the front draws no author line** (no text, no box, no fallback band, no "bottom band unchecked" warning). The title follows its own
  choice unchanged (drawn or the gold title).
- **Crop guard:** as Slice 51: if the front's crop offset differs from `forOffsetPx`, warn "made for another crop" and still draw no author line.
- **Report:** `check-report.md` `## Cover` says `Front author line: drawn in the picture (owner's choice)`.
- **kdp-crop skill and kdp-crop-check agent:** when the front copy shows the author names already lettered into the picture, the agent answers
  `front author | drawn | <reason>` and the skill passes `--author-text front=drawn`; the window must keep them whole inside the safe margin.
- Old `kdp.json` files still read.

#### Items

1. Core: `drawn` in the front author choice, round trip, old files read.
2. CLI: `--author-text front=drawn`, usage text.
3. Kdp: no author line drawn when chosen, report line, stale-crop warning; no bottom-band warning in that case.
4. Skill and agent text.

#### Tests

- Core: round trip with and without `drawn`; an old file with an author box still reads.
- Kdp: with a drawn author the front's text layer holds no author text; with drawn title and drawn author the front holds no text at all; without it, unchanged.
- CLI: `--author-text front=drawn` parses.

#### Built (2026-12-12)

Items 1-4 built; 1347+ tests pass, `dotnet format` clean.

*Changed while building (after review):* a drawn author with the tool's gold title gives a cover warning (the tool cannot see the drawn names, so the calmest-band title is unchecked against them); a drawn author together with a box is refused when `kdp.json` is read; the kdp-crop skill keeps a saved drawn author outside redo-all mode.

*Used for real:* Freddy and the Slipper v14, Love from Seagull Island v8 and X Marks the Treasure! v21 (en) built from local copies with square drawn fronts, `--text front=drawn --author-text front=drawn`, exit 0; the covers were looked at by eye (title and names once, nothing cut).

## Review

- `reviews/drawn-author-high.md`: 1 important + 6 nits; #1-#5 and #7 fixed in code, #6 (this slice's status and the CLAUDE.md rule) done by the docs pass.
- `reviews/drawn-author-medium.md`: 4 nits, none taken.

*From review:*
- review read: `reviews/drawn-author-high.md` findings 7/7 "With a drawn author and a gold title, the title can land on the drawn author names."
- review read: `reviews/drawn-author-medium.md` findings 4/4 "Drawn-author warning fires on every build even with a chosen title box"
- Skipped #1 (`reviews/drawn-author-medium.md`): "Drawn-author warning fires on every build" - reconstructed: the warning is the fix for the high pass's finding 1 (the tool cannot see the drawn names), so it stays.
- Skipped #2 (`reviews/drawn-author-medium.md`): "Box lost [JsonRequired]" - reconstructed: the file itself says the read-time check already rejects a non-drawn author with no valid box, so nothing is silently lost.
- Skipped #3 (`reviews/drawn-author-medium.md`): "Doc comment omits the new" - reconstructed: comment-only nit, not taken.
- Skipped #4 (`reviews/drawn-author-medium.md`): "consistent with title-drawn behaviour, no action needed" - the finding itself asks for no action.

#### For CLAUDE.md (lifted 2026-12-12)

- The KDP cover rule gains: `--author-text front=drawn` (`kdp.json` `covers.front.author.drawn`) draws no author line; a drawn author never carries a box. (Slice 53: docs/plan/slices/53-kdp-drawn-front-author.md)
