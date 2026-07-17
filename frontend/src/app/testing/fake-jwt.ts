/** Test-only helper to build a syntactically valid (unsigned) JWT with a given payload. */
export function fakeJwt(payload: Record<string, unknown>): string {
  const header = base64url(JSON.stringify({ alg: 'none', typ: 'JWT' }));
  const body = base64url(JSON.stringify(payload));
  return `${header}.${body}.signature`;
}

export function futureExpirySeconds(): number {
  return Math.floor(Date.now() / 1000) + 3600;
}

export function pastExpirySeconds(): number {
  return Math.floor(Date.now() / 1000) - 10;
}

function base64url(input: string): string {
  return btoa(input).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
