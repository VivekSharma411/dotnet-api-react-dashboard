import { useState, type FormEvent } from 'react';
import { ApiError, type Product, type ProductInput } from '../lib/api';

/** Add/edit dialog. Server-side validation errors are shown next to each field. */
export function ProductForm({
  initial,
  onSubmit,
  onCancel,
}: {
  initial?: Product;
  onSubmit: (input: ProductInput) => Promise<void>;
  onCancel: () => void;
}) {
  const [form, setForm] = useState({
    name: initial?.name ?? '',
    sku: initial?.sku ?? '',
    category: initial?.category ?? '',
    price: initial ? String(initial.price) : '',
    stock: initial ? String(initial.stock) : '',
  });
  const [errors, setErrors] = useState<Record<string, string[]>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const set = (key: keyof typeof form) => (e: { target: { value: string } }) =>
    setForm((f) => ({ ...f, [key]: e.target.value }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    setErrors({});
    setFormError(null);
    try {
      await onSubmit({
        name: form.name,
        sku: form.sku,
        category: form.category,
        price: Number(form.price || 0),
        stock: Math.trunc(Number(form.stock || 0)),
      });
    } catch (err) {
      if (err instanceof ApiError && Object.keys(err.fieldErrors).length > 0) setErrors(err.fieldErrors);
      else setFormError(err instanceof Error ? err.message : 'Could not save.');
    } finally {
      setSaving(false);
    }
  }

  const field = (key: keyof typeof form, label: string, props: Record<string, string> = {}) => (
    <label>
      {label}
      <input value={form[key]} onChange={set(key)} aria-invalid={Boolean(errors[key])} {...props} />
      {errors[key]?.map((m) => (
        <span key={m} className="field-error">
          {m}
        </span>
      ))}
    </label>
  );

  return (
    <div className="backdrop" role="presentation" onClick={onCancel}>
      <form
        className="card dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="product-form-title"
        onClick={(e) => e.stopPropagation()}
        onSubmit={submit}
        noValidate
      >
        <h2 id="product-form-title">{initial ? 'Edit product' : 'Add product'}</h2>
        {formError && (
          <p className="alert" role="alert">
            {formError}
          </p>
        )}
        {field('name', 'Name')}
        {field('sku', 'SKU', { placeholder: 'e.g. ACC-010' })}
        {field('category', 'Category', { placeholder: 'General' })}
        <div className="row">
          {field('price', 'Price (USD)', { type: 'number', min: '0', step: '0.01', inputMode: 'decimal' })}
          {field('stock', 'Stock', { type: 'number', min: '0', step: '1', inputMode: 'numeric' })}
        </div>
        <div className="dialog-actions">
          <button type="button" onClick={onCancel}>
            Cancel
          </button>
          <button className="primary" type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Save'}
          </button>
        </div>
      </form>
    </div>
  );
}
