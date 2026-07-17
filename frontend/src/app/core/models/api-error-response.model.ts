/** Mirrors the ApiResponse<object?> body the backend's ExceptionHandlingMiddleware returns on every error. */
export interface ApiErrorResponse {
  code: string;
  message: string;
  data: null;
  correlationId?: string;
  errors?: Record<string, string[]>;
}
