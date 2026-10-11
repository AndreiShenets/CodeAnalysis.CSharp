# Issue tracker: GitHub

Implementation work lives in GitHub Issues. Binding specs live in `docs/specs/`; issues link to those specs rather than replacing them. Use the `gh` CLI for all tracker operations.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body-file <body-file>`.
- **Edit an issue or PR body**: `gh issue edit <number> --body-file <body-file>` / `gh pr edit <number> --body-file <body-file>`. Use body files to preserve Markdown formatting in PowerShell.
- **Read an issue**: `gh issue view <number> --comments`, filtering comments by `jq` and also fetching labels.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with appropriate `--label` and `--state` filters.
- **Comment on an issue**: `gh issue comment <number> --body "..."`
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Close**: `gh issue close <number> --comment "..."`

Infer the repo from `git remote -v`; `gh` does this automatically when run inside a clone.

## Coverage mapping

- Keep file-level test mappings in the coverage audit or implementation ticket, separate from behavioral specs.
- Add test-method-level mappings selectively for large families when useful.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number> --comments` and `gh pr diff <number>` for the diff.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either: resolve with `gh pr view 42` and fall back to `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue. For `/to-spec`, record agreed binding behavior in `docs/specs/` and link the delivery issue to it. Every implementation ticket created from a spec must link to that spec.

## When a skill says "fetch the relevant ticket"

Run `gh issue view <number> --comments`.

## Task relationships

Used by `/to-tickets`, `/implement-spec`, and `/wayfinder`.

- **Parent / sub-issue**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards. If the installed CLI lacks these flags, use `gh api --method POST repos/<owner>/<repo>/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>`, where the database id is obtained as described below. Where sub-issues aren't enabled, add the child to a task list in the parent body and put `Part of #<parent>` at the top of the child body.
- **Blocking**: GitHub's **native issue dependencies**, the canonical, UI-visible representation. Add an edge with `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`, where `<blocker-db-id>` is the blocker's numeric **database id** (`gh api repos/<owner>/<repo>/issues/<n> --jq .id`, _not_ the `#number` or `node_id`). GitHub reports `issue_dependencies_summary.blocked_by` (open blockers only, the live gate). Where dependencies aren't available, fall back to a `Blocked by: #<n>, #<n>` line at the top of the child body. A ticket is unblocked when every blocker is closed.
- **Ready frontier**: list the spec's or map's open tickets, using the parent's sub-issues / task list when available. Fetch each ticket's dependency summary with `gh api repos/<owner>/<repo>/issues/<n>`; drop any with an open blocker (`issue_dependencies_summary.blocked_by > 0`, or an open issue in the `Blocked by` line).

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body. `gh issue create --label wayfinder:map`.
- **Child ticket**: an issue linked to the map using **Parent / sub-issue** above. Type labels: `wayfinder:research`, `wayfinder:prototype`, `grilling`, or `wayfinder:task`. Apply [activity and readiness labels](triage-labels.md) independently of map membership. Once claimed, the ticket is assigned to the driving dev.
- **Frontier query**: use **Ready frontier** above, drop assigned tickets; first in map order wins.
- **Claim**: `gh issue edit <n> --add-assignee @me`, the session's first write.
- **Resolve**: `gh issue comment <n> --body "<answer>"`, then `gh issue close <n>`, then append a context pointer (gist + link) to the map's Decisions-so-far.
