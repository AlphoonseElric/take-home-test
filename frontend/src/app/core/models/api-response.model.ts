/** Mirrors the envelope every backend response body is wrapped in. */
export interface ApiResponse<T> {
  code: string;
  message: string;
  data: T | null;
  correlationId?: string;
  errors?: Record<string, string[]>;
}
