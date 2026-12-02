export type StringTable = Record<string, string>;

export function isStringTable(value: unknown): value is StringTable {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) {
    return false;
  }
  for (const [k, v] of Object.entries(value)) {
    if (k.length === 0 || typeof v !== 'string') {
      return false;
    }
  }
  return true;
}

export function getString(table: StringTable, key: string): string {
  const value = table[key];
  return value !== undefined ? value : `[missing:${key}]`;
}

export function formatString(
  template: string,
  params: Record<string, string | number>,
): string {
  return template.replace(/\{([a-zA-Z0-9_]+)\}/g, (match, name: string) => {
    const replacement = params[name];
    return replacement !== undefined ? String(replacement) : match;
  });
}
