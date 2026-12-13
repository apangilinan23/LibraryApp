/** Formats a Date as a value usable by <input type="datetime-local">. */
export function toDateTimeLocalValue(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return (
    `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
    `T${pad(date.getHours())}:${pad(date.getMinutes())}`
  );
}

/** Converts an <input type="datetime-local"> or <input type="date"> value to an ISO 8601 UTC timestamp. */
export function toIsoTimestamp(value: string): string {
  return new Date(value.length === 10 ? `${value}T00:00:00` : value).toISOString();
}
