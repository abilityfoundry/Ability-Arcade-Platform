/*
  Per-game progress charts for a Player, from GET /v1/me/progress or
  GET /v1/caretaker/players/{playerId}/progress. The Player's dashboard and
  the Caretaker's player list both draw them with renderProgress.

  Every chart is an SVG picture for sighted readers plus a visually hidden
  table of the same numbers, so a screen reader gets the values, not a shape.
  Only numbers the games record are drawn; nothing is scored or combined here
  beyond adding up a day's minutes and levels.
*/
import type {
  PlayerProgress,
  ProgressLevel,
  ProgressSession,
} from "./api-types";
import { GAMES, gameLabel } from "../data/games";

type LevelKey = Exclude<keyof ProgressLevel, "game" | "timestamp">;

interface Series {
  name: string;
  values: (number | null)[];
}

interface ChartSpec {
  title: string;
  kind: "bars" | "lines";
  labels: string[];
  series: Series[];
}

interface LevelChart {
  title: string;
  series: { name: string; key: LevelKey }[];
}

const TIME_PER_LEVEL: LevelChart = {
  title: "Time per level (seconds)",
  series: [{ name: "Seconds", key: "duration_sec" }],
};

/** The numbers each game records when a level is finished (EventPayloads.cs). */
const LEVEL_CHARTS: Record<string, LevelChart[]> = {
  monster_mash: [
    TIME_PER_LEVEL,
    {
      title: "Attempts per level",
      series: [{ name: "Attempts", key: "attempts" }],
    },
    {
      title: "Failed mixes per level",
      series: [{ name: "Failed mixes", key: "failed_mix_count" }],
    },
  ],
  music_cafe: [
    {
      title: "Notes missed per level",
      series: [
        { name: "Notes", key: "note_count" },
        { name: "Missed", key: "notes_missed" },
      ],
    },
    TIME_PER_LEVEL,
  ],
  cloudy_garden: [
    {
      title: "Rain per level",
      series: [
        { name: "Hits", key: "rain_hits" },
        { name: "Misses", key: "rain_misses" },
      ],
    },
    {
      title: "Flowers per level",
      series: [
        { name: "In level", key: "flowers_in_level" },
        { name: "Watered", key: "flowers_watered" },
      ],
    },
    TIME_PER_LEVEL,
  ],
};

const SERIES_COLORS = ["var(--color-blue-ink)", "var(--color-orange-ink)"];

/* --- Days ------------------------------------------------------------- */

/** The viewer's own calendar day, as YYYY-MM-DD. */
function dayKey(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, "0");
  const d = String(date.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

function dayLabel(key: string): string {
  const [y, m, d] = key.split("-").map(Number);
  return new Intl.DateTimeFormat("en", {
    month: "short",
    day: "numeric",
  }).format(new Date(y, m - 1, d));
}

/** Every day from the first one played to today, so a day off shows as a gap. */
function daysFrom(firstIso: string, now = new Date()): string[] {
  const first = new Date(firstIso);
  const cursor = new Date(
    first.getFullYear(),
    first.getMonth(),
    first.getDate(),
  );
  const keys: string[] = [];
  while (cursor <= now) {
    keys.push(dayKey(cursor));
    cursor.setDate(cursor.getDate() + 1);
  }
  return keys;
}

function perDay(
  days: string[],
  items: { iso: string; amount: number }[],
): number[] {
  const totals = new Map(days.map((d) => [d, 0]));
  for (const item of items) {
    const key = dayKey(new Date(item.iso));
    if (totals.has(key)) totals.set(key, (totals.get(key) ?? 0) + item.amount);
  }
  return days.map((d) => Math.round((totals.get(d) ?? 0) * 10) / 10);
}

/* --- Drawing ------------------------------------------------------------ */

const SVG_NS = "http://www.w3.org/2000/svg";
const W = 360;
const H = 190;
const PAD = { top: 10, right: 8, bottom: 24, left: 34 };

function svgEl<K extends keyof SVGElementTagNameMap>(
  tag: K,
  attrs: Record<string, string | number>,
): SVGElementTagNameMap[K] {
  const el = document.createElementNS(SVG_NS, tag);
  for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, String(v));
  return el;
}

/** A round top for the y axis, so the gridlines land on plain numbers. */
function niceMax(max: number): number {
  if (max <= 0) return 1;
  const step = 10 ** Math.floor(Math.log10(max));
  for (const m of [1, 2, 2.5, 5, 10]) if (m * step >= max) return m * step;
  return 10 * step;
}

function formatNumber(n: number): string {
  return Number.isInteger(n) ? String(n) : n.toFixed(1);
}

function drawChart(spec: ChartSpec): SVGSVGElement {
  const svg = svgEl("svg", {
    viewBox: `0 0 ${W} ${H}`,
    class: "chart-svg",
    "aria-hidden": "true",
    focusable: "false",
  });
  const innerW = W - PAD.left - PAD.right;
  const innerH = H - PAD.top - PAD.bottom;
  const all = spec.series.flatMap((s) =>
    s.values.filter((v): v is number => v !== null),
  );
  const top = niceMax(Math.max(0, ...all));
  const y = (v: number) => PAD.top + innerH - (v / top) * innerH;
  const n = spec.labels.length;

  // Counts get whole-number gridlines: no "0.5 levels".
  const whole = all.every((v) => Number.isInteger(v));
  const ticks =
    whole && top / 2 !== Math.round(top / 2) ? [0, top] : [0, top / 2, top];
  for (const tick of ticks) {
    svg.appendChild(
      svgEl("line", {
        x1: PAD.left,
        x2: W - PAD.right,
        y1: y(tick),
        y2: y(tick),
        class: tick === 0 ? "chart-axis" : "chart-grid",
      }),
    );
    const label = svgEl("text", {
      x: PAD.left - 8,
      y: y(tick) + 4,
      class: "chart-tick",
      "text-anchor": "end",
    });
    label.textContent = formatNumber(tick);
    svg.appendChild(label);
  }

  const first = svgEl("text", { x: PAD.left, y: H - 8, class: "chart-tick" });
  first.textContent = spec.labels[0] ?? "";
  svg.appendChild(first);
  if (n > 1) {
    const last = svgEl("text", {
      x: W - PAD.right,
      y: H - 8,
      class: "chart-tick",
      "text-anchor": "end",
    });
    last.textContent = spec.labels[n - 1];
    svg.appendChild(last);
  }

  if (spec.kind === "bars") {
    const slot = innerW / Math.max(n, 1);
    const barW = Math.max(1, Math.min(32, slot * 0.7));
    spec.series[0].values.forEach((v, i) => {
      if (!v) return;
      const bar = svgEl("rect", {
        x: PAD.left + i * slot + (slot - barW) / 2,
        y: y(v),
        width: barW,
        height: Math.max(1, y(0) - y(v)),
        rx: Math.min(3, barW / 2),
        fill: SERIES_COLORS[0],
      });
      const tip = svgEl("title", {});
      tip.textContent = `${spec.labels[i]}: ${formatNumber(v)}`;
      bar.appendChild(tip);
      svg.appendChild(bar);
    });
    return svg;
  }

  const x = (i: number) =>
    n === 1 ? PAD.left + innerW / 2 : PAD.left + (i / (n - 1)) * innerW;
  spec.series.forEach((s, si) => {
    const color = SERIES_COLORS[si % SERIES_COLORS.length];
    let d = "";
    s.values.forEach((v, i) => {
      if (v === null) return;
      d += `${d ? "L" : "M"}${x(i).toFixed(1)},${y(v).toFixed(1)}`;
    });
    if (d)
      svg.appendChild(
        svgEl("path", {
          d,
          fill: "none",
          stroke: color,
          "stroke-width": 2.5,
          "stroke-linejoin": "round",
        }),
      );
    s.values.forEach((v, i) => {
      if (v === null) return;
      const dot = svgEl("circle", {
        cx: x(i),
        cy: y(v),
        r: n > 40 ? 2 : 3.5,
        fill: color,
      });
      const tip = svgEl("title", {});
      tip.textContent = `${spec.labels[i]}: ${s.name} ${formatNumber(v)}`;
      dot.appendChild(tip);
      svg.appendChild(dot);
    });
  });
  return svg;
}

function numbersTable(spec: ChartSpec): HTMLTableElement {
  const table = document.createElement("table");
  table.className = "sr-only";
  const caption = document.createElement("caption");
  caption.textContent = spec.title;
  const head = document.createElement("tr");
  for (const text of [
    spec.kind === "bars" ? "Day" : "Finished",
    ...spec.series.map((s) => s.name),
  ]) {
    const th = document.createElement("th");
    th.scope = "col";
    th.textContent = text;
    head.appendChild(th);
  }
  const thead = document.createElement("thead");
  thead.appendChild(head);
  const tbody = document.createElement("tbody");
  spec.labels.forEach((label, i) => {
    // Days with nothing played are gaps in the bars; listing them only adds noise.
    if (spec.kind === "bars" && !spec.series[0].values[i]) return;
    const tr = document.createElement("tr");
    const th = document.createElement("th");
    th.scope = "row";
    th.textContent = label;
    tr.appendChild(th);
    for (const s of spec.series) {
      const td = document.createElement("td");
      const v = s.values[i];
      td.textContent = v === null ? "—" : formatNumber(v);
      tr.appendChild(td);
    }
    tbody.appendChild(tr);
  });
  table.append(caption, thead, tbody);
  return table;
}

function chartFigure(spec: ChartSpec): HTMLElement {
  const figure = document.createElement("figure");
  figure.className = "chart";
  const caption = document.createElement("figcaption");
  caption.className = "chart-title";
  caption.textContent = spec.title;
  figure.appendChild(caption);
  if (spec.series.length > 1) {
    const legend = document.createElement("div");
    legend.className = "chart-legend";
    legend.setAttribute("aria-hidden", "true");
    spec.series.forEach((s, i) => {
      const key = document.createElement("span");
      key.style.setProperty(
        "--swatch",
        SERIES_COLORS[i % SERIES_COLORS.length],
      );
      key.textContent = s.name;
      legend.appendChild(key);
    });
    figure.appendChild(legend);
  }
  figure.append(drawChart(spec), numbersTable(spec));
  return figure;
}

/* --- Per game ------------------------------------------------------------ */

function gameCharts(
  game: string,
  sessions: ProgressSession[],
  levels: ProgressLevel[],
): ChartSpec[] {
  const firstIso = [sessions[0]?.started_at, levels[0]?.timestamp]
    .filter((v): v is string => !!v)
    .sort()[0];
  const charts: ChartSpec[] = [];
  if (firstIso) {
    const days = daysFrom(firstIso);
    const labels = days.map(dayLabel);
    charts.push({
      title: "Minutes played per day",
      kind: "bars",
      labels,
      series: [
        {
          name: "Minutes",
          values: perDay(
            days,
            sessions.map((s) => ({
              iso: s.started_at,
              amount: (s.duration_sec ?? 0) / 60,
            })),
          ),
        },
      ],
    });
    charts.push({
      title: "Levels finished per day",
      kind: "bars",
      labels,
      series: [
        {
          name: "Levels",
          values: perDay(
            days,
            levels.map((l) => ({ iso: l.timestamp, amount: 1 })),
          ),
        },
      ],
    });
  }
  if (levels.length) {
    const labels = levels.map((l) => dayLabel(dayKey(new Date(l.timestamp))));
    for (const chart of LEVEL_CHARTS[game] ?? []) {
      const series = chart.series.map((s) => ({
        name: s.name,
        values: levels.map((l) => l[s.key]),
      }));
      if (series.every((s) => s.values.every((v) => v === null))) continue;
      charts.push({ title: chart.title, kind: "lines", labels, series });
    }
  }
  return charts;
}

/**
 * Draws one section per game the Player has played in the window, in the
 * Games page's order. Returns how many games had something to show.
 */
export function renderProgress(
  container: HTMLElement,
  progress: PlayerProgress,
  headingLevel: 3 | 4 = 3,
): number {
  container.replaceChildren();
  const known = GAMES.map((g) => g.id);
  const played = [
    ...new Set([
      ...progress.sessions.map((s) => s.game),
      ...progress.levels.map((l) => l.game),
    ]),
  ].sort((a, b) => {
    const ia = known.indexOf(a);
    const ib = known.indexOf(b);
    return (ia < 0 ? known.length : ia) - (ib < 0 ? known.length : ib);
  });

  for (const game of played) {
    const charts = gameCharts(
      game,
      progress.sessions.filter((s) => s.game === game),
      progress.levels.filter((l) => l.game === game),
    );
    if (!charts.length) continue;
    const section = document.createElement("section");
    section.className = "progress-game";
    const heading = document.createElement(`h${headingLevel}`);
    heading.textContent = gameLabel(game);
    const grid = document.createElement("div");
    grid.className = "chart-grid";
    for (const spec of charts) grid.appendChild(chartFigure(spec));
    section.append(heading, grid);
    container.appendChild(section);
  }
  return container.childElementCount;
}
