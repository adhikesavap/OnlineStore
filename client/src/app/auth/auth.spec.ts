import { HttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { fillCart, openApp, pageOf, signInAs } from '../testing/open-app';
import { returnTo } from './return-to';
import { Session, User } from './session';

const user: User = { id: 7, name: 'Asha', email: 'asha@example.com', role: 'Customer' };
const signedIn = { token: 'new-token', expiresAtUtc: '2999-01-01T00:00:00Z', user };

describe('Signing in', () => {
  beforeEach(() => localStorage.clear());

  it('goes back to the page that asked for it', async () => {
    const app = await openApp('/orders');
    expect(app.address).toBe('/login?returnUrl=%2Forders');

    await app.type('Email', 'asha@example.com');
    await app.type('Password', 'a-long-password');
    await app.submit();
    const login = await app.answer('POST', '/api/auth/login', signedIn);
    expect(login.request.body).toEqual({ email: 'asha@example.com', password: 'a-long-password' });
    expect(app.address).toBe('/orders');
    expect(app.text).toContain('Asha');
  });

  it('stays on the page and says why when the password is wrong', async () => {
    const app = await openApp('/login');
    await app.type('Email', 'asha@example.com');
    await app.type('Password', 'wrong');
    await app.submit();
    await app.refuse('POST', '/api/auth/login', 401, 'Email or password is incorrect.');
    expect(app.text).toContain('Email or password is incorrect.');
    expect(app.address).toBe('/login');
  });

  it('is remembered after a refresh, until it runs out', () => {
    signInAs('Customer', 5);
    expect(TestBed.inject(Session).user()?.name).toBe('Asha');

    TestBed.resetTestingModule(); // a new page load
    signInAs('Customer', -1);
    expect(TestBed.inject(Session).user()).toBeNull();
  });

  it('starts signed out when what is stored is broken', () => {
    localStorage.setItem('session', 'oops');
    expect(TestBed.inject(Session).user()).toBeNull();
  });

  it('empties the cart on signing out', async () => {
    signInAs('Customer');
    fillCart([1, 2]);
    const app = await openApp('/orders');
    await app.click('Sign out');
    expect(app.button('Cart, 0 items')).toBeTruthy();
    expect(localStorage.getItem('session')).toBeNull();
  });
});

describe('Pages that need a sign-in', () => {
  beforeEach(() => localStorage.clear());

  it('sends customers away from the admin page', async () => {
    signInAs('Customer');
    const app = await openApp('/manage-products');
    expect(app.address).toBe('/products');
    expect(app.text).not.toContain('Manage');
  });

  it('lets admins in', async () => {
    signInAs('Admin');
    const app = await openApp('/manage-products');
    expect(app.address).toBe('/manage-products');
  });
});

describe('The token', () => {
  beforeEach(() => localStorage.clear());

  it('goes to our own API and nowhere else', async () => {
    signInAs('Customer');
    const app = await openApp('/orders');
    const ours = app.request('GET', '/api/orders').request;
    expect(ours.headers.get('Authorization')).toBe('Bearer a-token');

    TestBed.inject(HttpClient).get('https://example.com/api/orders').subscribe();
    const theirs = app.request('GET', 'https://example.com/api/orders').request;
    expect(theirs.headers.has('Authorization')).toBe(false);
  });

  it('asks for a new sign-in once the API stops accepting it', async () => {
    signInAs('Customer');
    const app = await openApp('/orders');
    await app.refuse('GET', '/api/orders', 401);
    expect(app.address).toBe('/login?returnUrl=%2Forders&expired=true');
    expect(app.text).toContain('Your sign-in has run out');
  });

  it('keeps you signed in when one thing is not allowed', async () => {
    signInAs('Customer');
    const app = await openApp('/orders');
    await app.refuse('GET', '/api/orders', 403);
    expect(app.address).toBe('/orders');
    expect(app.text).toContain('Asha');
  });
});

describe('returnTo', () => {
  it.each(['https://evil.example', '//evil.example', '/\\evil.example', 'javascript:alert(1)'])(
    'ignores %s',
    (address) => {
      expect(returnTo(address, user)).toBe('/products');
    },
  );

  it('accepts a page of this app', () => {
    expect(returnTo('/orders?page=2', user)).toBe('/orders?page=2');
  });

  it('starts admins on the page they work in', () => {
    expect(returnTo(undefined, { ...user, role: 'Admin' })).toBe('/manage-products');
  });
});

describe('Order history', () => {
  beforeEach(() => localStorage.clear());

  it('confirms the order that was just placed', async () => {
    signInAs('Customer');
    const app = await openApp('/orders?placed=41');
    const line = { productId: 1, productName: 'Chilli Powder', unitPrice: 10.3, quantity: 3 };
    const order = { id: 41, placedAt: '2026-12-24T11:46:00Z', deliveryAddress: 'x', phone: 'y' };
    await app.answer('GET', '/api/orders', pageOf([{ ...order, total: 30.9, lines: [line] }]));
    expect(app.text).toContain('Order 41 is placed. Keep ₹30.90 ready');
  });
});
