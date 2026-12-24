import { totalOf } from './money';

describe('totalOf', () => {
  it('is exact where plain JavaScript is not', () => {
    expect(10.3 * 3).not.toBe(30.9);
    expect(totalOf([{ price: 10.3, quantity: 3 }])).toBe(30.9);
  });

  it('adds up every line', () => {
    const lines = [
      { price: 1099.95, quantity: 3 },
      { price: 0.01, quantity: 99 },
    ];
    expect(totalOf(lines)).toBe(3300.84);
  });

  it('is zero for no lines', () => {
    expect(totalOf([])).toBe(0);
  });
});
