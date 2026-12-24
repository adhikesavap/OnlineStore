import { HttpErrorResponse } from '@angular/common/http';

/** What the API sends when it refuses something (RFC 9457 problem details). */
interface ProblemDetails {
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Turns a failed request into one sentence for the user. */
export function problemMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500) {
    const problem = error.error as ProblemDetails | null;
    const message = problem?.detail ?? Object.values(problem?.errors ?? {})[0]?.[0];
    if (message) {
      return message;
    }
  }
  return "Something went wrong and we couldn't reach the store. Please try again.";
}
