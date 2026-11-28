// Typed client for the Inventory API. Errors come back as RFC 7807 problem
// details, which are turned into ApiError with per-field messages.

export const API_URL: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5080';

export type Role = 'admin' | 'viewer';

export interface Session {
  token: string;
  expiresAt: string;
  email: string;
  name: string;
  role: Role;
}

export interface Product {
  id: number;
  name: string;
  sku: string;
  category: string;
  price: number;
  stock: number;
  updatedAt: string;
}

export interface ProductInput {
  name: string;
  sku: string;
  category: string;
  price: number;
  stock: number;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface DashboardSummary {
  totalProducts: number;
  totalUnits: number;
  inventoryValue: number;
  lowStock: number;
  outOfStock: number;
  categories: { category: string; products: number; units: number }[];
}

export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

/** Builds an ApiError from a response status and its (possibly empty) JSON body. */
export function toApiError(status: number, body: unknown): ApiError {
  const problem = (body && typeof body === 'object' ? body : {}) as {
    title?: unknown;
    detail?: unknown;
    errors?: unknown;
  };
  const fieldErrors: Record<string, string[]> = {};
  if (problem.errors && typeof problem.errors === 'object') {
    for (const [key, value] of Object.entries(problem.errors as Record<string, unknown>)) {
      if (Array.isArray(value)) fieldErrors[key.toLowerCase()] = value.map(String);
    }
  }
  const fallback =
    status === 401 ? 'Your session has expired. Please sign in again.'
    : status === 403 ? "You don't have permission to do that."
    : status === 404 ? 'Not found.'
    : status >= 500 ? 'The server had a problem. Please try again.'
    : 'Request failed.';
  const firstFieldError = Object.values(fieldErrors)[0]?.[0];
  const message =
    (typeof problem.detail === 'string' && problem.detail) ||
    (status === 400 && firstFieldError) ||
    (typeof problem.title === 'string' && status !== 400 && problem.title) ||
    fallback;
  return new ApiError(status, message, fieldErrors);
}

/** Query string with empty values left out. */
export function buildQuery(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') search.set(key, String(value));
  }
  const text = search.toString();
  return text ? `?${text}` : '';
}

async function request<T>(path: string, options: { method?: string; body?: unknown; token?: string } = {}): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, {
      method: options.method ?? 'GET',
      headers: {
        ...(options.body !== undefined ? { 'Content-Type': 'application/json' } : {}),
        ...(options.token ? { Authorization: `Bearer ${options.token}` } : {}),
      },
      body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    });
  } catch {
    throw new ApiError(0, `Can't reach the API at ${API_URL}. Is it running?`);
  }

  if (response.status === 204) return undefined as T;
  const body: unknown = await response.json().catch(() => null);
  if (!response.ok) throw toApiError(response.status, body);
  return body as T;
}

export const api = {
  login: (email: string, password: string) =>
    request<Session>('/api/auth/login', { method: 'POST', body: { email, password } }),

  summary: (token: string) => request<DashboardSummary>('/api/dashboard/summary', { token }),

  products: (token: string, params: { search?: string; page?: number; pageSize?: number }) =>
    request<Paged<Product>>(`/api/products${buildQuery(params)}`, { token }),

  createProduct: (token: string, input: ProductInput) =>
    request<Product>('/api/products', { method: 'POST', body: input, token }),

  updateProduct: (token: string, id: number, input: ProductInput) =>
    request<Product>(`/api/products/${id}`, { method: 'PUT', body: input, token }),

  deleteProduct: (token: string, id: number) =>
    request<void>(`/api/products/${id}`, { method: 'DELETE', token }),
};
