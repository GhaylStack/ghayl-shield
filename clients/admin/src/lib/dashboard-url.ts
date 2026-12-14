/**
 * The destination receives a short-lived support token in its URL fragment.
 * Keep dashboard subpaths, but never infer a destination from the operator URL
 * or send a secure console's handoff to an insecure origin.
 */
export function dashboardDestination(value: unknown, allowHttp: boolean): string | null {
  if (typeof value !== "string" || !/^https?:\/\//i.test(value) || /[?#\\]/.test(value)) {
    return null;
  }
  try {
    const url = new URL(value);
    if (url.username || url.password || (url.protocol === "http:" && !allowHttp)) return null;
    return url.href.replace(/\/+$/, "");
  } catch {
    return null;
  }
}
