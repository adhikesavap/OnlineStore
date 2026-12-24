import { TestBed } from '@angular/core/testing';
import { fillCart } from '../testing/open-app';
import { Cart } from './cart';

describe('Cart', () => {
  beforeEach(() => localStorage.clear());

  it('counts items, not products', () => {
    const cart = TestBed.inject(Cart);
    cart.add(1);
    cart.add(1);
    cart.add(2);
    expect(cart.count()).toBe(3);
    expect(cart.quantityOf(1)).toBe(2);
  });

  it('takes a product out when its quantity reaches zero', () => {
    const cart = TestBed.inject(Cart);
    cart.add(1);
    cart.setQuantity(1, 0);
    expect(cart.items()).toEqual([]);
  });

  it('stops at 99 of one product', () => {
    const cart = TestBed.inject(Cart);
    cart.setQuantity(1, 500);
    cart.add(1);
    expect(cart.quantityOf(1)).toBe(99);
  });

  it('is still there after a refresh', () => {
    TestBed.inject(Cart).setQuantity(5, 2);
    TestBed.tick();
    TestBed.resetTestingModule(); // a new page load
    expect(TestBed.inject(Cart).quantityOf(5)).toBe(2);
  });

  it.each([
    ['is not JSON', 'oops'],
    ['is not a list', '{"productId":1}'],
    [
      'has impossible items',
      '[null, {"productId":"1","quantity":2}, {"productId":1,"quantity":-3}]',
    ],
  ])('starts empty when what is stored %s', (_case, stored) => {
    localStorage.setItem('cart', stored);
    expect(TestBed.inject(Cart).items()).toEqual([]);
  });

  it('keeps the good items when one is broken', () => {
    fillCart([1, 2], [2, 0]);
    expect(TestBed.inject(Cart).items()).toEqual([{ productId: 1, quantity: 2 }]);
  });
});
