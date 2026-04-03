import type { TextPart } from "@opencode-ai/sdk/v2";
import type { TuiPlugin, TuiPluginModule } from "@opencode-ai/plugin/tui";

type TimingPoint = {
    atMs: number;
};

type SessionTiming = {
    start?: TimingPoint;
    continue?: TimingPoint;
};

const sessionTimings = new Map<string, SessionTiming>();
const latestAssistantTextPartBySession = new Map<string, TextPart>();

const footerLinePrefixes = [
    "Session start:",
    "Session continue:",
    "Elapsed:"
];

function formatDuration(totalMs: number): string {
    const totalSeconds = Math.max(0, Math.floor(totalMs / 1000));
    const days = Math.floor(totalSeconds / 86_400);
    const hours = Math.floor((totalSeconds % 86_400) / 3_600);
    const minutes = Math.floor((totalSeconds % 3_600) / 60);
    const seconds = totalSeconds % 60;

    const parts =
        [
            days > 0 ? `${days}d` : "",
            hours > 0 ? `${hours}h` : "",
            minutes > 0 ? `${minutes}m` : "",
            seconds > 0 || totalSeconds === 0 ? `${seconds}s` : "",
        ]
            .filter(Boolean);

    return parts.join(" ");
}

function formatLocalTimestamp(timestampMs: number): string {
    const formatter =
        new Intl.DateTimeFormat(
            undefined,
            {
                year: "numeric",
                month: "2-digit",
                day: "2-digit",
                hour: "2-digit",
                minute: "2-digit",
                second: "2-digit",
                hour12: false,
            }
        );

    const parts = formatter.formatToParts(new Date(timestampMs));
    const values = new Map(parts.map((part) => [part.type, part.value]));

    return [
        `${values.get("year")}-${values.get("month")}-${values.get("day")}`,
        `${values.get("hour")}:${values.get("minute")}:${values.get("second")}`,
    ]
        .filter(Boolean)
        .join(" ");
}

function createTimingPoint(timestampMs: number): TimingPoint {
    return {
        atMs: timestampMs,
    };
}

function ensureSessionTiming(sessionID: string): SessionTiming {
    const existing = sessionTimings.get(sessionID);
    if (existing) {
        return existing;
    }

    const timing: SessionTiming = {};
    sessionTimings.set(sessionID, timing);
    return timing;
}

function setTimingPoint(sessionID: string, key: keyof SessionTiming, timestampMs: number = Date.now()): SessionTiming {
    const timing = ensureSessionTiming(sessionID);
    timing[key] = createTimingPoint(timestampMs);
    return timing;
}

function ensureContinueTiming(sessionID: string, timestampMs = Date.now()): SessionTiming {
  const timing = ensureSessionTiming(sessionID);
  if (!timing.continue) {
    timing.continue = createTimingPoint(timestampMs);
  }

  return timing;
}

function buildFooterText(timing: SessionTiming, nowMs: number): string {
    const lines: string[] = [];
    const line = (label: string, value: string) => `${label}: \`${value}\``;

    if (timing.start) {
        lines.push(line("Session start", formatLocalTimestamp(timing.start.atMs)));
        lines.push(line("Elapsed", formatDuration(nowMs - timing.start.atMs)));
    }

    if (
        timing.continue
        && (
            !timing.start
            || (timing.continue.atMs - timing.start.atMs > 1000) // More than 1 second
        )
    ) {
        lines.push(line("Session continue", formatLocalTimestamp(timing.continue.atMs)));
        lines.push(line("Elapsed since continue", formatDuration(nowMs - timing.continue.atMs)));
    }

    return lines.join("\n");
}

function hasFooterLine(line: string): boolean {
    return footerLinePrefixes.some((prefix) => line.startsWith(prefix));
}

function stripExistingFooter(text: string): string {
    const lines = text.split("\n");
    let footerStart = -1;

    for (let index = lines.length - 1; index >= 0; index -= 1) {
        const trimmed = lines[index]?.trim() ?? "";

        if (hasFooterLine(trimmed)) {
            footerStart = index;
            continue;
        }

        break;
    }

    if (footerStart === -1) {
        return text;
    }

    return lines.slice(0, footerStart).join("\n");
}

function syncSessionStartFromHistory(api: Parameters<TuiPlugin>[0], sessionID: string): SessionTiming {
    const timing = ensureSessionTiming(sessionID);

    if (!timing.start) {
        const firstMessage = api.state.session.messages(sessionID).find(() => true);

        if (firstMessage) {
            timing.start = createTimingPoint(firstMessage.time.created);
        }
    }

    return timing;
}

async function appendIdleFooter(api: Parameters<TuiPlugin>[0], sessionID: string) {
    const timing = syncSessionStartFromHistory(api, sessionID);
    const lastPart = latestAssistantTextPartBySession.get(sessionID);

    if (!timing || !lastPart) {
        return;
    }

    const baseText = stripExistingFooter(lastPart.text);
    const nextText = `${baseText}\n\n${buildFooterText(timing, Date.now())}`;

    const newLastPart: TextPart =
        {
            ...lastPart,
            text: nextText,
        };

    await api.client.part.update(
        {
            sessionID,
            messageID: lastPart.messageID,
            partID: lastPart.id,
            part: newLastPart,
        }
    );

    latestAssistantTextPartBySession.set(sessionID, newLastPart);
}

export const ElapsedTimeTuiPlugin: TuiPlugin = async (api) => {
    const unsubscribers = [
        api.event.on(
            "session.updated",
            (event) => {
                syncSessionStartFromHistory(api, event.properties.sessionID);
                ensureContinueTiming(event.properties.sessionID);
            }
        ),
        api.event.on(
            "tui.session.select",
            (event) => {
                syncSessionStartFromHistory(api, event.properties.sessionID);
                setTimingPoint(event.properties.sessionID, "continue");
            }
        ),
        api.event.on(
            "session.deleted",
            (event) => {
                sessionTimings.delete(event.properties.sessionID);
                latestAssistantTextPartBySession.delete(event.properties.sessionID);
            }
        ),
        api.event.on(
            "message.updated",
            (event) => {
                syncSessionStartFromHistory(api, event.properties.sessionID);
                ensureContinueTiming(event.properties.sessionID);
            }
        ),
        api.event.on(
            "message.part.updated",
            (event) => {
                if (event.properties.part.type === "text") {
                    latestAssistantTextPartBySession.set(event.properties.sessionID, event.properties.part);
                }
            }
        ),
        api.event.on(
            "session.idle",
            async (event) => {
                await appendIdleFooter(api, event.properties.sessionID);
            }
        )
    ];

    api.lifecycle.onDispose(
        () => {
            for (const unsubscribe of unsubscribers) {
                unsubscribe();
            }
        }
    );
};

const pluginModule: TuiPluginModule = {
    id: "@onv/opencode-plugin-elapsed-time",
    tui: ElapsedTimeTuiPlugin,
};

export default pluginModule;
