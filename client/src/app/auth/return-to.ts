import { User } from './session';

/**
 * Where to go after signing in. The return address comes from the address bar, where anyone
 * can write anything, so it only counts if it is a path inside this app.
 */
export function returnTo(returnUrl: string | undefined, user: User): string {
  if (returnUrl && /^\/(?![/\\])/.test(returnUrl)) {
    return returnUrl;
  }
  return user.role === 'Admin' ? '/manage-products' : '/products';
}
