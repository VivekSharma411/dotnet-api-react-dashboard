/** Matches DashboardEndpoints.LowStockThreshold in the API. */
export const LOW_STOCK_THRESHOLD = 10;

const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
const count = new Intl.NumberFormat('en-US');

export const formatMoney = (value: number) => money.format(value);
export const formatCount = (value: number) => count.format(value);

export type StockStatus = 'out' | 'low' | 'ok';

export function stockStatus(stock: number): StockStatus {
  if (stock <= 0) return 'out';
  if (stock < LOW_STOCK_THRESHOLD) return 'low';
  return 'ok';
}

export const stockLabel: Record<StockStatus, string> = {
  out: 'Out of stock',
  low: 'Low stock',
  ok: 'In stock',
};

/** True when a JWT expiry (ISO string) is in the past, with a small safety margin. */
export function isExpired(expiresAt: string, now: Date = new Date(), marginMs = 30_000): boolean {
  const time = Date.parse(expiresAt);
  return Number.isNaN(time) || time - marginMs <= now.getTime();
}
