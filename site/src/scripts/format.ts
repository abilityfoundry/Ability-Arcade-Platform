/**
 * A date and time for a list row, such as "Sep 27, 2026, 3:00 PM". Empty
 * when the value is missing or isn't a date, so the row leaves it out rather
 * than showing "Invalid Date".
 */
export function formatWhen(iso: string): string {
  if (!iso) return "";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "";
  return new Intl.DateTimeFormat("en", {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(date);
}
