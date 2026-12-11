# Domain docs

This repository uses a single domain context.

## Before exploring

- Read root `GLOSSARY.md`.
- Read relevant decisions under `docs/adr/`.
- If either is absent, proceed silently. Domain modeling creates them
  when terminology or decisions are resolved.

## Vocabulary and decisions

Use glossary terms in issues, proposals, hypotheses, and test names.
For missing concepts, reconsider invented terminology or note a gap
for domain modeling.

Surface conflicts with existing ADRs explicitly, identifying the ADR
and explaining why its decision should be reconsidered.

### A glossary describes only the current terms

A `GLOSSARY.md` defines each term as it is now. It keeps no history and links to no ADR. A former or confusing name goes into the _Avoid_ list of the term that replaces it. The reason for a term goes into an ADR.

## ADR filenames

For new platform-wide and application-specific ADRs, use `YYYY_MM_DD_HH_mm-slug.md`, where the timestamp is the creation time in UTC (24-hour clock, zero-padded fields). Example: `2026_10_08_14_35-widget-sandbox-isolation.md`.

This repository convention overrides the domain-modeling skill's sequential numbering. Keep the skill's content template unchanged. Reference ADRs by their actual filenames or Markdown links rather than assuming a numeric identifier.

## Change a merged ADR only by recreating it

Fix a typo, a broken link or the formatting of an ADR on `develop` or `main` in place, when the fix changes no wording and no meaning. Any other change, a rewording included, recreates the ADR:

1. Ask the user first and wait for explicit permission.
2. Move the file with `git mv` to a new name with the current UTC timestamp, then edit it there. Git shows the rename with only the changed lines, and `git log --follow` keeps its history.
3. Under the title, add "Replaces [`<old file name>`](<permalink to the old file at its last commit>)." and a list of changes, one line each: "- Changed on <date> (<ticket>): <what changed>." Keep the earlier "Replaces" lines and changes.
4. Keep the unchanged text word for word. Change only the words that the new decision changes, and never rephrase for style or clarity. Put a dropped approach in Considered Options ("we did X and dropped it because…"). When another agent recreates an ADR, it applies only what a later decision literally says, and returns each other new or changed sentence as a proposal.
5. In the same PR, point each link to the old file in `docs/`, `apps/*/docs/` and the glossaries to the new file.

A new decision that changes an existing ADR updates that ADR this way. Give the new decision its own ADR only when it stands on its own, and link the two. When an ADR only changes other ADRs, fold its content into them, delete it, and add "Folds in [`<file name>`](<permalink>)." under the "Replaces" line of each. Never keep a superseded ADR with a "Superseded by" line. This is how this repository applies the domain-modeling skill's "write a new ADR and delete the old one".

## Flag ADR conflicts

If proposed work contradicts an existing ADR, surface the conflict explicitly rather than silently overriding the decision.
