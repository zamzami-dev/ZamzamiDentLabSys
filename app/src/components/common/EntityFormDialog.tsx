import { useEffect, useRef, useState } from 'react';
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

export type FieldType = 'text' | 'number' | 'date' | 'select' | 'textarea' | 'checkbox' | 'password';

export interface FieldDef {
  name: string;
  label: string;
  type?: FieldType;
  required?: boolean;
  options?: { value: string; label: string }[];
  placeholder?: string;
  min?: number;
  step?: string;
}

export function EntityFormDialog({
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
}: {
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
}) {
  const { t } = useTranslation();
  const submitText = submitLabel ?? t('common.save');
  const cancelText = cancelLabel ?? t('common.cancel');
  const [values, setValues] = useState<Record<string, unknown>>(initialValues);
  const wasOpen = useRef(false);

  // Only seed the form on the closed -> open transition. `initialValues` is a
  // fresh object on every parent render, so depending on it directly would
  // wipe whatever the user has typed.
  useEffect(() => {
    if (open && !wasOpen.current) setValues(initialValues);
    wasOpen.current = open;
  }, [open, initialValues]);

  const setField = (name: string, value: unknown) => {
    setValues((prev) => ({ ...prev, [name]: value }));
  };

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    void onSubmit(values);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4">
          {error && (
            <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
              {error}
            </div>
          )}

          {fields.map((field) => (
            <div key={field.name} className="space-y-2">
              <Label htmlFor={field.name}>
                {field.label}
                {field.required && <span className="text-destructive ml-1">*</span>}
              </Label>
              {field.type === 'textarea' ? (
                <Textarea
                  id={field.name}
                  value={String(values[field.name] ?? '')}
                  onChange={(e) => setField(field.name, e.target.value)}
                  placeholder={field.placeholder}
                  disabled={submitting}
                />
              ) : field.type === 'select' ? (
                <select
                  id={field.name}
                  value={String(values[field.name] ?? '')}
                  onChange={(e) => setField(field.name, e.target.value)}
                  disabled={submitting}
                  required={field.required}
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
                  placeholder={field.placeholder}
                  disabled={submitting}
                  min={field.min}
                  step={field.step}
                  required={field.required}
                />
              )}
            </div>
          ))}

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
