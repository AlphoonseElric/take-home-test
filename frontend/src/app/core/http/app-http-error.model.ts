/** Normalized shape every failed HTTP call surfaces as, regardless of what the server sent. */
export interface AppHttpError {
  message: string;
  status?: number;
  fieldErrors?: Record<string, string[]>;
  correlationId?: string;
}
