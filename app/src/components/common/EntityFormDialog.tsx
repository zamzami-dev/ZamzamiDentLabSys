import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { cn } from '@/lib/utils';
import { z } from 'zod';

export type FieldType = 'text' | 'number' | 'date' | 'select' | 'textarea' | 'checkbox' | 'password';

export interface FieldDef {
  name: string;
  label: string;
  type?: FieldType;
  required?: boolean;
  options?: { value: string; label: string }[];
  placeholder?: string;
  min?: number;
  max?: number;
  step?: string;
  minLength?: number;
  maxLength?: number;
  email?: boolean;
  phone?: boolean;
  pattern?: RegExp;
  patternMessage?: string;
  /** Reject dates before today. */
  dateNotPast?: boolean;
  /** Reject dates after today. */
  dateNotFuture?: boolean;
  /** Require a date strictly after today (matches the API due-date rules). */
  dateAfterToday?: boolean;
  /** Show this field only when the predicate is true for the current form values. */
  visibleWhen?: (values: Record<string, unknown>) => boolean;
  validate?: (value: unknown, values: Record<string, unknown>) => string | null;
}

/**
 * Optional Zod schema for form-level validation.
 * When provided, takes precedence over field-level validation.
 */
export type FormSchema = z.ZodSchema<Record<string, unknown>>;

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
const PHONE_RE = /^[+0-9()\-\s]{6,30}$/;

export function validateField(
  field: FieldDef,
  value: unknown,
  values: Record<string, unknown>,
  t: (key: string, options?: Record<string, unknown>) => string,
): string | null {
  const type = field.type ?? 'text';
  const isEmpty =
    value === undefined ||
    value === null ||
    (typeof value === 'string' && value.trim() === '');

  if (field.required && isEmpty) {
    return t('validation.required', { field: field.label });
  }
  if (isEmpty) return null;

  if (type === 'number') {
    const number = Number(value);
    if (!Number.isFinite(number)) return t('validation.number', { field: field.label });
    if (field.min !== undefined && number < field.min) {
      return t('validation.min', { field: field.label, min: field.min });
    }
    if (field.max !== undefined && number > field.max) {
      return t('validation.max', { field: field.label, max: field.max });
    }
  }

  if (type === 'date' && typeof value === 'string') {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return t('validation.invalidDate', { field: field.label });

    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const day = new Date(date);
    day.setHours(0, 0, 0, 0);

    if (field.dateAfterToday && day <= today) {
      return t('validation.afterToday', { field: field.label });
    }
    if (field.dateNotPast && day < today) {
      return t('validation.pastDate', { field: field.label });
    }
    if (field.dateNotFuture && day > today) {
      return t('validation.futureDate', { field: field.label });
    }
  }

  if (typeof value === 'string') {
    const text = value.trim();
    if (field.minLength !== undefined && text.length < field.minLength) {
      return t('validation.minLength', { field: field.label, min: field.minLength });
    }
    if (field.maxLength !== undefined && text.length > field.maxLength) {
      return t('validation.maxLength', { field: field.label, max: field.maxLength });
    }
    if (field.email && !EMAIL_RE.test(text)) {
      return t('validation.email', { field: field.label });
    }
    if (field.phone && !PHONE_RE.test(text)) {
      return t('validation.phone', { field: field.label });
    }
    if (field.pattern && !field.pattern.test(text)) {
      return field.patternMessage ?? t('validation.pattern', { field: field.label });
    }
  }

  return field.validate ? field.validate(value, values) : null;
}

interface EntityFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  fields: FieldDef[];
  initialValues: Record<string, unknown>;
  onSubmit: (values: Record<string, unknown>) => void | Promise<void>;
  submitting: boolean;
  error: string | null;
  submitLabel?: string;
  cancelLabel?: string;
  children?: React.ReactNode;
  /** Extra classes for the dialog surface, e.g. a wider max-width for forms with rich inputs. */
  contentClassName?: string;
  /** Optional Zod schema for form-level validation. Takes precedence over field-level validation. */
  schema?: FormSchema;
}

export function EntityFormDialog(props: EntityFormDialogProps) {
  // Mount the form only while the dialog is open so every opening starts from
  // fresh initial values without syncing state from props inside an effect.
  if (!props.open) return null;
  return <EntityFormDialogContent {...props} />;
}

function EntityFormDialogContent({
  open,
  onOpenChange,
  title,
  fields,
  initialValues,
  onSubmit,
  submitting,
  error,
  submitLabel,
  cancelLabel,
  children,
  contentClassName,
  schema,
}: EntityFormDialogProps) {
  const { t } = useTranslation();
  const submitText = submitLabel ?? t('common.save');
  const cancelText = cancelLabel ?? t('common.cancel');
  const [values, setValues] = useState<Record<string, unknown>>(initialValues);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [touched, setTouched] = useState<Record<string, boolean>>({});

  const visibleFields = (candidate: Record<string, unknown>) =>
    fields.filter((field) => !field.visibleWhen || field.visibleWhen(candidate));

  const runValidation = (candidate: Record<string, unknown>) => {
    // If schema is provided, use Zod for validation
    if (schema) {
      const result = schema.safeParse(candidate);
      if (result.success) return {};

      const next: Record<string, string> = {};
      for (const issue of result.error.issues) {
        const path = issue.path.join('.');
        // Only show errors for visible fields
        if (visibleFields(candidate).some((f) => f.name === path)) {
          if (!next[path]) next[path] = issue.message;
        }
      }
      return next;
    }

    // Fallback to field-level validation
    const next: Record<string, string> = {};
    for (const field of visibleFields(candidate)) {
      const message = validateField(field, candidate[field.name], candidate, t);
      if (message) next[field.name] = message;
    }
    return next;
  };

  const validateSingleField = (name: string, value: unknown, candidate: Record<string, unknown>) => {
    if (schema) {
      // For schema validation, we validate the whole form but only return error for this field
      const result = schema.safeParse(candidate);
      if (result.success) return null;
      for (const issue of result.error.issues) {
        const path = issue.path.join('.');
        if (path === name) return issue.message;
      }
      return null;
    }
    // Fallback to field-level validation
    const field = fields.find((item) => item.name === name);
    if (!field) return null;
    return validateField(field, value, candidate, t);
  };

  const setField = (name: string, value: unknown) => {
    const next = { ...values, [name]: value };
    setValues(next);

    if (touched[name] || errors[name]) {
      const message = validateSingleField(name, value, next);
      setErrors((prev) => {
        const updated = { ...prev };
        if (message) updated[name] = message;
        else delete updated[name];
        return updated;
      });
    }
  };

  const markTouched = (name: string) => {
    setTouched((prev) => ({ ...prev, [name]: true }));
    const message = validateSingleField(name, values[name], values);
    setErrors((prev) => {
      const updated = { ...prev };
      if (message) updated[name] = message;
      else delete updated[name];
      return updated;
    });
  };

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const nextErrors = runValidation(values);
    setErrors(nextErrors);
    setTouched(Object.fromEntries(fields.map((field) => [field.name, true])));

    if (Object.keys(nextErrors).length > 0) {
      const firstInvalid = visibleFields(values).find((field) => nextErrors[field.name]);
      if (firstInvalid) document.getElementById(firstInvalid.name)?.focus();
      return;
    }

    void onSubmit(values);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className={cn('max-w-lg max-h-[90vh] overflow-y-auto', contentClassName)}>
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit} noValidate className="space-y-4">
          {error && (
            <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
              {error}
            </div>
          )}

          {visibleFields(values).map((field) => {
            const fieldError = errors[field.name];
            return (
              <div key={field.name} className="space-y-2">
                <Label htmlFor={field.name}>
                  {field.label}
                  {field.required && <span className="ms-1 text-destructive">*</span>}
                </Label>
                {field.type === 'textarea' ? (
                  <Textarea
                    id={field.name}
                    value={String(values[field.name] ?? '')}
                    onChange={(e) => setField(field.name, e.target.value)}
                    onBlur={() => markTouched(field.name)}
                    placeholder={field.placeholder}
                    disabled={submitting}
                    aria-invalid={Boolean(fieldError)}
                    aria-describedby={fieldError ? `${field.name}-error` : undefined}
                  />
                ) : field.type === 'select' ? (
                  <select
                    id={field.name}
                    value={String(values[field.name] ?? '')}
                    onChange={(e) => setField(field.name, e.target.value)}
                    onBlur={() => markTouched(field.name)}
                    disabled={submitting}
                    aria-invalid={Boolean(fieldError)}
                    aria-describedby={fieldError ? `${field.name}-error` : undefined}
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm transition-colors focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
                  >
                    <option value="">{t('common.select')}</option>
                    {field.options?.map((opt) => (
                      <option key={opt.value} value={opt.value}>
                        {opt.label}
                      </option>
                    ))}
                  </select>
                ) : field.type === 'checkbox' ? (
                  <input
                    type="checkbox"
                    id={field.name}
                    checked={Boolean(values[field.name])}
                    onChange={(e) => setField(field.name, e.target.checked)}
                    disabled={submitting}
                    className="h-4 w-4 accent-primary"
                  />
                ) : (
                  <Input
                    id={field.name}
                    type={field.type ?? 'text'}
                    value={values[field.name] === undefined || values[field.name] === null ? '' : String(values[field.name])}
                    onChange={(e) => {
                      const raw = e.target.value;
                      if (field.type === 'number') {
                        setField(field.name, raw === '' ? '' : Number(raw));
                      } else {
                        setField(field.name, raw);
                      }
                    }}
                    onBlur={() => markTouched(field.name)}
                    placeholder={field.placeholder}
                    disabled={submitting}
                    min={field.min}
                    max={field.max}
                    step={field.step}
                    aria-invalid={Boolean(fieldError)}
                    aria-describedby={fieldError ? `${field.name}-error` : undefined}
                  />
                )}
                {fieldError && (
                  <p id={`${field.name}-error`} className="text-xs text-destructive">
                    {fieldError}
                  </p>
                )}
              </div>
            );
          })}

          {children}

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={submitting}
            >
              {cancelText}
            </Button>
            <Button type="submit" disabled={submitting}>
              {submitting ? t('common.saving') : submitText}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
