import { HttpErrorResponse } from '@angular/common/http';
import { problemMessage } from './problem';

const failure = (status: number, error: unknown) => new HttpErrorResponse({ status, error });

describe('problemMessage', () => {
  it('uses the reason the API gives', () => {
    expect(problemMessage(failure(409, { detail: 'Only 2 left.' }))).toBe('Only 2 left.');
  });

  it('uses the first broken rule when a form is refused', () => {
    const refused = failure(400, { errors: { Phone: ['Enter a phone number.'], Address: ['…'] } });
    expect(problemMessage(refused)).toBe('Enter a phone number.');
  });

  it.each([
    ['the server broke', failure(500, { detail: 'NullReferenceException at line 12' })],
    ['there is no connection', failure(0, new ProgressEvent('error'))],
    ['the answer is not JSON', failure(404, '<html>Not found</html>')],
    ['something else was thrown', new Error('oops')],
  ])('shows a general message when %s', (_case, error) => {
    expect(problemMessage(error)).toContain('Something went wrong');
  });
});
