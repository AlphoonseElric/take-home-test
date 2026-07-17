export const environment = {
  production: true,
  // Matches the port docker-compose exposes the API on. A real deployment would inject this
  // at build/deploy time rather than hardcode it; see frontend/README.md.
  apiUrl: 'http://localhost:8080',
};
