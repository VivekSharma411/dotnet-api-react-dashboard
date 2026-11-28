import { describe, expect, it } from 'vitest';
import { buildQuery, toApiError } from './api';
import { formatMoney, isExpired, stockStatus } from './format';

describe('toApiError', () => {
  it('turns a validation problem into field errors and a readable message', () => {
    const err = toApiError(400, {
      title: 'One or more validation errors occurred.',
      errors: { Sku: ['Another product already uses this SKU.'], price: ["Price can't be negative."] },
    });
    expect(err.status).toBe(400);
    expect(err.fieldErrors).toEqual({
      sku: ['Another product already uses this SKU.'],
      price: ["Price can't be negative."],
    });
    expect(err.message).toBe('Another product already uses this SKU.');
  });

  it('uses the problem title for other errors', () => {
    expect(toApiError(401, { title: 'Invalid email or password.' }).message).toBe('Invalid email or password.');
  });

  it('falls back to a friendly message when the body is empty', () => {
    expect(toApiError(403, null).message).toBe("You don't have permission to do that.");
    expect(toApiError(500, 'oops').message).toBe('The server had a problem. Please try again.');
  });
});

describe('buildQuery', () => {
  it('skips empty values', () => {
    expect(buildQuery({ search: '', page: 2, pageSize: undefined })).toBe('?page=2');
    expect(buildQuery({})).toBe('');
  });

  it('encodes values', () => {
    expect(buildQuery({ search: 'usb c' })).toBe('?search=usb+c');
  });
});

describe('format', () => {
  it('classifies stock like the API', () => {
    expect(stockStatus(0)).toBe('out');
    expect(stockStatus(9)).toBe('low');
    expect(stockStatus(10)).toBe('ok');
  });

  it('formats money in USD', () => {
    expect(formatMoney(1234.5)).toBe('$1,234.50');
  });

  it('treats tokens about to expire as expired', () => {
    const now = new Date('2026-11-28T10:00:00Z');
    expect(isExpired('2026-11-28T10:00:10Z', now)).toBe(true);
    expect(isExpired('2026-11-28T11:00:00Z', now)).toBe(false);
    expect(isExpired('not-a-date', now)).toBe(true);
  });
});
