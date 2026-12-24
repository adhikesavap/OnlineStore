/**
 * Adds up prices in whole paise. In plain JavaScript 89.5 * 3 + 499.1 can come out a hair
 * off, and the API refuses an order whose total isn't exact.
 */
export function totalOf(lines: { price: number; quantity: number }[]): number {
  const paise = lines.reduce((sum, line) => sum + Math.round(line.price * 100) * line.quantity, 0);
  return paise / 100;
}
