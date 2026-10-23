# Issue tracker: GitHub

Track work in GitHub Issues using the `gh` CLI. Infer the repository from its Git remote.

## Operations

- Create: `gh issue create --title "..." --body-file <file>`.
- Read: `gh issue view <number> --json number,title,body,labels,comments`.
- List: `gh issue list --state open --json number,title,body,labels`.
- Edit descriptions: `gh issue edit <number> --body-file <file>`.
- Comment: `gh issue comment <number> --body-file <file>`.
- Apply/remove labels: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`.
- Close: `gh issue close <number> --comment "..."`.

When a skill says to publish to the issue tracker, create a GitHub issue.
Link tickets created from a spec to that spec.

## Relationships

Use and verify native GitHub sub-issue and blocking relationships.
Use `gh api` when the installed CLI lacks the corresponding commands.
Relationship API payloads require issue database IDs, not issue numbers.

## Pull requests as a triage surface

**PRs as a request surface: no.**

## Wayfinding

- Create the map issue with `wayfinder:map`.
- Link child tickets as native sub-issues; label them
  `wayfinder:research`, `wayfinder:prototype`, `wayfinder:grilling`,
  or `wayfinder:task`.
- Select the first open, unassigned child in map order with no open blockers.
- Claim with `gh issue edit <number> --add-assignee @me` before implementation.
- Resolve by recording the outcome, closing the ticket, and linking the
  findings from the map.
