import { useCallback, useEffect, useState } from 'react';
import { api, ApiError, type DashboardSummary, type Paged, type Product, type ProductInput, type Session } from '../lib/api';
import { formatCount, formatMoney, stockLabel, stockStatus } from '../lib/format';
import { ProductForm } from './ProductForm';

const PAGE_SIZE = 8;

type Editing = { mode: 'create' } | { mode: 'edit'; product: Product } | null;

export function Dashboard({ session, onSignOut }: { session: Session; onSignOut: () => void }) {
  const isAdmin = session.role === 'admin';
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [data, setData] = useState<Paged<Product> | null>(null);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<Editing>(null);
  // Bumping this re-runs the data effect (after a save or delete).
  const [reloadKey, setReloadKey] = useState(0);
  const reload = () => setReloadKey((k) => k + 1);

  // Wait until typing pauses before querying the API.
  useEffect(() => {
    const id = setTimeout(() => {
      setDebouncedSearch(search.trim());
      setPage(1);
    }, 300);
    return () => clearTimeout(id);
  }, [search]);

  const handleError = useCallback(
    (err: unknown) => {
      if (err instanceof ApiError && err.status === 401) onSignOut();
      else setError(err instanceof Error ? err.message : 'Something went wrong.');
    },
    [onSignOut],
  );

  useEffect(() => {
    // Ignore responses from an older request (e.g. the user kept typing).
    let current = true;
    Promise.all([
      api.summary(session.token),
      api.products(session.token, { search: debouncedSearch, page, pageSize: PAGE_SIZE }),
    ])
      .then(([s, p]) => {
        if (!current) return;
        setSummary(s);
        setData(p);
        setError(null);
      })
      .catch((err: unknown) => {
        if (current) handleError(err);
      });
    return () => {
      current = false;
    };
  }, [session.token, debouncedSearch, page, reloadKey, handleError]);

  async function save(input: ProductInput) {
    if (editing?.mode === 'edit') await api.updateProduct(session.token, editing.product.id, input);
    else await api.createProduct(session.token, input);
    setEditing(null);
    reload();
  }

  async function remove(product: Product) {
    if (!window.confirm(`Delete "${product.name}"? This can't be undone.`)) return;
    try {
      await api.deleteProduct(session.token, product.id);
      // Step back a page if the last item on this page was deleted.
      if (data && data.items.length === 1 && page > 1) setPage(page - 1);
      else reload();
    } catch (err) {
      handleError(err);
    }
  }

  const pages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1;

  return (
    <div className="layout">
      <header className="topbar">
        <strong>Inventory admin</strong>
        <div className="user">
          <span>
            {session.name} <span className={`badge role-${session.role}`}>{session.role}</span>
          </span>
          <button className="link" onClick={onSignOut}>
            Sign out
          </button>
        </div>
      </header>

      <main className="content">
        {error && (
          <p className="alert" role="alert">
            {error}
          </p>
        )}

        <section className="stats" aria-label="Summary">
          <Stat label="Products" value={summary ? formatCount(summary.totalProducts) : '–'} />
          <Stat label="Units in stock" value={summary ? formatCount(summary.totalUnits) : '–'} />
          <Stat label="Inventory value" value={summary ? formatMoney(summary.inventoryValue) : '–'} />
          <Stat label="Low stock" value={summary ? String(summary.lowStock) : '–'} tone={summary?.lowStock ? 'warn' : undefined} />
          <Stat label="Out of stock" value={summary ? String(summary.outOfStock) : '–'} tone={summary?.outOfStock ? 'danger' : undefined} />
        </section>

        {summary && summary.categories.length > 0 && (
          <section className="card">
            <h2>Stock by category</h2>
            <ul className="bars">
              {summary.categories.map((c) => (
                <li key={c.category}>
                  <span className="bar-label">{c.category}</span>
                  <span className="bar-track">
                    <span className="bar-fill" style={{ width: `${(c.units / Math.max(summary.totalUnits, 1)) * 100}%` }} />
                  </span>
                  <span className="bar-value">{formatCount(c.units)}</span>
                </li>
              ))}
            </ul>
          </section>
        )}

        <section className="card">
          <div className="toolbar">
            <h2>Products</h2>
            <input
              type="search"
              placeholder="Search name or SKU"
              aria-label="Search products"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            {isAdmin && (
              <button className="primary" onClick={() => setEditing({ mode: 'create' })}>
                Add product
              </button>
            )}
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Name</th>
                  <th>SKU</th>
                  <th>Category</th>
                  <th className="num">Price</th>
                  <th className="num">Stock</th>
                  {isAdmin && <th aria-label="Actions" />}
                </tr>
              </thead>
              <tbody>
                {data?.items.map((p) => {
                  const status = stockStatus(p.stock);
                  return (
                    <tr key={p.id}>
                      <td>{p.name}</td>
                      <td className="mono">{p.sku}</td>
                      <td>{p.category}</td>
                      <td className="num">{formatMoney(p.price)}</td>
                      <td className="num">
                        {formatCount(p.stock)} <span className={`badge stock-${status}`}>{stockLabel[status]}</span>
                      </td>
                      {isAdmin && (
                        <td className="actions">
                          <button className="link" onClick={() => setEditing({ mode: 'edit', product: p })}>
                            Edit
                          </button>
                          <button className="link danger" onClick={() => void remove(p)}>
                            Delete
                          </button>
                        </td>
                      )}
                    </tr>
                  );
                })}
                {data && data.items.length === 0 && (
                  <tr>
                    <td colSpan={isAdmin ? 6 : 5} className="empty">
                      No products match “{debouncedSearch}”.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          <nav className="pager" aria-label="Pagination">
            <button disabled={page <= 1} onClick={() => setPage(page - 1)}>
              Previous
            </button>
            <span className="muted">
              Page {page} of {pages} · {data ? formatCount(data.total) : 0} products
            </span>
            <button disabled={page >= pages} onClick={() => setPage(page + 1)}>
              Next
            </button>
          </nav>
        </section>
      </main>

      {editing && (
        <ProductForm
          initial={editing.mode === 'edit' ? editing.product : undefined}
          onSubmit={save}
          onCancel={() => setEditing(null)}
        />
      )}
    </div>
  );
}

function Stat({ label, value, tone }: { label: string; value: string; tone?: 'warn' | 'danger' }) {
  return (
    <div className={`card stat ${tone ?? ''}`}>
      <span className="muted">{label}</span>
      <strong>{value}</strong>
    </div>
  );
}
