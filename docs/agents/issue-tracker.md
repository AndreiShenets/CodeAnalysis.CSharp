# Issue tracker: GitHub

Track work in GitHub Issues using the `gh` CLI. Infer the repository from its Git remote.

## Operations

- Create: `gh issue create --title "..." --body-file <file>`.
- Read: `gh issue view <number> --json number,title,body,labels,comments`.
- List: `gh issue list --state open --json number,title,body,labels`.
- Edit descriptions: `gh issue edit <number> --body-file <file>`.
- Comment: `gh issue comment <number> --body-file <file>`.
- Apply/remove labels: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`.
- **Set status**: `gh api --method PATCH 'repos/{owner}/{repo}/issues/<number>' -f 'status=<status>' --jq '.status.name'`, where `<status>` is an open status: `Backlog`, `Todo`, `In progress`, or `In review`. The command prints the resulting status; confirm it matches. `gh issue edit` has no status flag.
- Close: `gh issue close <number> --comment "..."`.

When a skill says to publish to the issue tracker, create a GitHub issue.
Link tickets created from a spec to that spec.

## Relationships

Use and verify native GitHub sub-issue and blocking relationships.
Use `gh api` when the installed CLI lacks the corresponding commands.
Relationship API payloads require issue database IDs, not issue numbers.

## Pull requests as a triage surface

**PRs as a request surface: no.**

## Issue work operations

Used whenever a session works on a GitHub issue.

- **Claim**: before any work on an open issue, as the session's first write to it: `gh issue edit <n> --add-assignee '@me'`, then set the status to `In progress` (see **Set status** under Operations). Assign first: assignment can move the issue to `Todo`.

## Wayfinding

- Create the map issue with `wayfinder:map`.
- Link child tickets as native sub-issues; label them
  `wayfinder:research`, `wayfinder:prototype`, `wayfinder:grilling`,
  or `wayfinder:task`.
- Select the first open, unassigned child in map order with no open blockers.
- **Claim**: follow the claim operation under [Issue work operations](#issue-work-operations).
- Resolve by recording the outcome, closing the ticket, and linking the
  findings from the map.

## Naming convention for skill-created tickets

Tickets created via wayfinder, `/to-spec`, or `/to-ticket` must be prefixed in the title so their origin is visible at a glance. Use the corresponding prefix from the ticket's type:

| Ticket type           | Title prefix |
| --------------------- | ------------ |
| `wayfinder:map`       | `WAYFINDER:` |
| `wayfinder:research`  | `RESEARCH:`  |
| `wayfinder:prototype` | `PROTOTYPE:` |
| `wayfinder:grilling`  | `GRILL:`     |
| `wayfinder:task`      | `TASK:`      |
| `/to-spec` result     | `SPEC:`      |
| `/to-ticket` result   | `IMPLEMENT:` |

Examples:

- `RESEARCH: Evaluate DocumentDB partition-key strategies`
- `PROTOTYPE: Draft the agent configuration flow`
- `GRILL: How should agent credentials rotate?`
- `TASK: Add API contract validation`
- `SPEC: Define the agent runtime authentication capability`
- `IMPLEMENT: Add agent runtime authentication`
- `WAYFINDER: Design the agent extension model`
