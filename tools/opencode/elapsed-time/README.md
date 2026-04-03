# OpenCode Elapsed Time Plugin

This package provides a small OpenCode TUI plugin that appends elapsed-time information to the last assistant message when the session becomes idle.

## What it does

- Tracks separate `start` and `continue` timing anchors per session
- Appends timing information to the last assistant text message when the session reaches `session.idle` or `session.status = idle`

## Timing behavior

- `Session start` is derived from the first message in the current session history
- `Session continue` is recorded when the session is updated, receives messages, or is selected in the TUI
- Displayed timestamps use the user's local date and time, for example `2026-03-31 10:32:08`

The footer prints only the available values, in this order:

- `Session start`
- `Elapsed`
- `Session continue`
- `Elapsed since continue`

Example when both are available:

```text
Session start: 2026-03-31 10:32:08
Elapsed: 5m 30s
Session continue: 2026-03-31 10:37:08
Elapsed since continue: 5m 30s
```

Example when only continue is available:

```text
Session continue: 2026-03-31 10:32:08
Elapsed since continue: 5m 30s
```

## Notes

The installed OpenCode TUI SDK exposes a `part.update()` API. This plugin uses it to append timing information to the last assistant text part after the session becomes idle.

## Local development

In this repo, local OpenCode config lives under `.opencode/`.

Load the plugin from `.opencode/tui.json` using a relative path or `file://` path:

```json
{
  "$schema": "https://opencode.ai/tui.json",
  "plugin": [
    "../tools/opencode/elapsed-time"
  ]
}
```

Relative paths are resolved from the config file location. In this repo, `../tools/opencode/elapsed-time` works from `.opencode/tui.json`.

## Published package usage

For a published npm package, use the package name in `.opencode/tui.json` instead of a `file://` path.

## Validate

```bash
bun install
bun run typecheck
```
