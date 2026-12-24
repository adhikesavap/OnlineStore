/**
 * Adds up prices in whole paise. In plain JavaScript 10.3 * 3 comes out as 30.900000000000002,
 * and the API refuses an order whose total isn't exact.
 */
export function totalOf(lines: { price: number; quantity: number }[]): number {
  const paise = lines.reduce((sum, line) => sum + Math.round(line.price * 100) * line.quantity, 0);
  return paise / 100;
}
