# Issue tracker: GitHub

Track work in GitHub Issues using the `gh` CLI. Infer the repository from its Git remote.

Before the first `gh issue create` of a session, verify that `gh repo view --json nameWithOwner` targets this repository. If it does not, pass `--repo <owner>/<repo>` and confirm with the user before filing elsewhere.

## Operations

- Create: `gh issue create --title "..." --body-file <file>`.
- Read: `gh issue view <number> --json number,title,body,labels,comments`.
- List: `gh issue list --state open --json number,title,body,labels`.
- Edit descriptions: `gh issue edit <number> --body-file <file>`.
- Comment: `gh issue comment <number> --body-file <file>`.
- Apply/remove labels: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`.
- **Sub-issue**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>`. Check with `gh api repos/{owner}/{repo}/issues/<child>/parent --jq .number`.
- **Blocking**: `gh issue create --blocked-by <n>,<n> ...`, or `gh issue edit <child> --add-blocked-by <blocker>`. A ticket is unblocked when every blocker is closed.
- **Count open blockers**: `gh api repos/{owner}/{repo}/issues/<n> --jq .issue_dependencies_summary.blocked_by`; 0 means startable.
- **Set status**: `gh api --method PATCH 'repos/{owner}/{repo}/issues/<number>' -f 'status=<status>' --jq '.status.name'`, where `<status>` is an open status: `Backlog`, `Todo`, `In progress`, or `In review`. The command prints the resulting status; confirm it matches. `gh issue edit` has no status flag.
- **Close**: post the explanation with `gh issue comment <number> --body-file <file>`, then run `gh issue close <number>`. On an already-closed issue, `gh issue close --comment` drops the comment and still exits 0.

## Pull requests as a triage surface

**PRs as a request surface: no.**

## When a skill says "publish to the issue tracker"

Create a GitHub issue.

For every `IMPLEMENT:` ticket derived from a spec issue, make the spec its native parent:

1. Check `gh api repos/{owner}/{repo}/issues/<ticket>/parent --jq .number`. If it returns the spec number, the link is complete.
2. Otherwise, add it as described under **Sub-issue** in Operations.
3. Check the parent again. If it does not return the spec number, report the failure rather than treating the ticket as published.

A `Parent: #<spec>` line in the body does not replace this relationship. Keep blocking dependencies separate from the parent relationship.

## Issue work operations

Used whenever a session works on a GitHub issue.

- **Claim**: before any work on an open issue, as the session's first write to it:
  1. `gh issue edit <n> --add-assignee '@me'`. Assign first: assignment can move the issue to `Todo`.
  2. Set the status to `In progress` (see **Set status** under Operations).
  3. For an `IMPLEMENT:` ticket, read its parent spec with `gh api 'repos/{owner}/{repo}/issues/<n>/parent' --jq '{url, status: .status.name}'`. When the spec status is `Backlog` or `Todo`, run `gh api --method PATCH '<url>' -f 'status=In progress' --jq '.status.name'` with the returned `url`.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

This repository uses labels without the `wayfinder:` prefix. Wherever the wayfinder skill names a `wayfinder:<type>` label, use the label from this table:

| Wayfinder label       | Label in this repository |
| --------------------- | ------------------------ |
| `wayfinder:map`       | `map`                    |
| `wayfinder:research`  | `research`               |
| `wayfinder:prototype` | `prototype`              |
| `wayfinder:grilling`  | `grilling`               |
| `wayfinder:task`      | `task`                   |

- **Map**: a single issue labelled `map`, holding the Notes / Decisions-so-far / Fog body.
- **Child ticket**: a native sub-issue of the map (see **Sub-issue** under Operations), labelled `research`, `prototype`, `grilling`, or `task`.
- **Blocking**: follow **Blocking** under Operations.
- **Frontier query**: list the map's open sub-issues, then drop any with an open blocker (see **Count open blockers**) or an assignee. The first remaining child in map order wins.
- **Claim**: follow the claim operation under [Issue work operations](#issue-work-operations).
- **Resolve**: comment the outcome, close the ticket, then append a gist and link to the map's Decisions-so-far.

## Naming convention for skill-created tickets

Tickets created via wayfinder, `/to-spec`, or `/to-tickets` must be prefixed in the title so their origin is visible at a glance. The prefixes are reserved for tickets authored by skills. Use the corresponding prefix from the ticket's type:

| Ticket type          | Title prefix |
| -------------------- | ------------ |
| `map`                | `WAYFINDER:` |
| `research`           | `RESEARCH:`  |
| `prototype`          | `PROTOTYPE:` |
| `grilling`           | `GRILL:`     |
| `task`               | `TASK:`      |
| `/to-spec` result    | `SPEC:`      |
| `/to-tickets` result | `IMPLEMENT:` |

Examples:

- `RESEARCH: Survey Roslyn trivia handling for directive lines`
- `PROTOTYPE: Try one-pass wrapping of long argument lists`
- `GRILL: Where should chopped binary operators go?`
- `TASK: Register the missing syntax kinds in the formatter registry`
- `SPEC: Chop long binary expressions`
- `IMPLEMENT: Indent chopped binary operators in argument lists`
- `WAYFINDER: Design the member access chain formatting`
