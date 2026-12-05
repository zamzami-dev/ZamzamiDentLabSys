import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { vouchersService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type { VoucherDto, CashAccountDto } from '@/api/types';

export default function Vouchers() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<VoucherDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [typeFilter, setTypeFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<VoucherDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, accs] = await Promise.all([
        vouchersService.list(labId, {
          type: typeFilter || undefined,
          status: statusFilter || undefined,
          search: search || undefined,
          pageSize: 100,
        }),
        cashService.accounts(labId, true),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setAccounts(Array.isArray(accs) ? accs : []);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [labId, typeFilter, statusFilter]);

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  const today = new Date().toISOString().slice(0, 10);

  const fields: FieldDef[] = [
    {
      name: 'type',
      label: t('common.type'),
      type: 'select',
      required: true,
      options: [
        { value: 'Receipt', label: t('vouchers.receipt') },
        { value: 'Payment', label: t('vouchers.payment') },
      ],
    },
    { name: 'amount', label: t('common.amount'), type: 'number', required: true, min: 0.01, step: '0.01' },
    {
      name: 'cashAccountID',
      label: t('cash.account'),
      type: 'select',
      required: true,
      options: accountOptions,
    },
    { name: 'voucherDate', label: t('common.date'), type: 'date', required: true },
    { name: 'partyName', label: t('vouchers.partyName') },
    { name: 'reference', label: t('common.reference') },
    { name: 'description', label: t('common.description'), type: 'textarea' },
  ];

  const handleCreate = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        type: String(values.type),
        amount: Number(values.amount),
        cashAccountID: Number(values.cashAccountID),
        voucherDate: String(values.voucherDate || today),
        partyName: values.partyName ? String(values.partyName) : undefined,
        reference: values.reference ? String(values.reference) : undefined,
        description: values.description ? String(values.description) : undefined,
      };
      if (editing) {
        await vouchersService.update(editing.voucherID, payload);
      } else {
        await vouchersService.create({ labID: labId, ...payload });
      }
      setDialogOpen(false);
      setEditing(null);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const runAction = async (action: () => Promise<unknown>) => {
    setActionError(null);
    try {
      await action();
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.vouchers')}</h1>
        <div className="flex flex-wrap items-center gap-2">
          <input
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            onKeyDown={(e) => { if (e.key === 'Enter') void load(); }}
            placeholder={t('common.search')}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          />
          <select
            value={typeFilter}
            onChange={(e) => setTypeFilter(e.target.value)}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          >
            <option value="">{t('common.type')}: {t('common.all')}</option>
            <option value="Receipt">{t('vouchers.receipt')}</option>
            <option value="Payment">{t('vouchers.payment')}</option>
          </select>
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          >
            <option value="">{t('common.status')}: {t('common.all')}</option>
            <option value="Draft">{t('vouchers.statusDraft')}</option>
            <option value="Posted">{t('vouchers.statusPosted')}</option>
            <option value="Cancelled">{t('vouchers.statusCancelled')}</option>
          </select>
          <Button variant="outline" onClick={() => void load()}>{t('common.search')}</Button>
          <Button onClick={() => { setEditing(null); setFormError(null); setDialogOpen(true); }}>{t('common.add')}</Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('vouchers.number')}</th>
              <th className="p-3 text-start">{t('common.type')}</th>
              <th className="p-3 text-start">{t('common.amount')}</th>
              <th className="p-3 text-start">{t('cash.account')}</th>
              <th className="p-3 text-start">{t('vouchers.partyName')}</th>
              <th className="p-3 text-start">{t('common.date')}</th>
              <th className="p-3 text-start">{t('common.status')}</th>
              <th className="p-3 text-start">{t('common.actions')}</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td className="p-4" colSpan={8}>{t('common.loading')}</td></tr>
            ) : items.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
            ) : items.map((v) => (
              <tr key={v.voucherID} className="border-b last:border-0">
                <td className="p-3 font-mono">{v.voucherNumber}</td>
                <td className="p-3">{v.type === 'Receipt' ? t('vouchers.receipt') : t('vouchers.payment')}</td>
                <td className="p-3">{v.amount}</td>
                <td className="p-3">{v.cashAccountName}</td>
                <td className="p-3">{v.partyName || '-'}</td>
                <td className="p-3">{v.voucherDate}</td>
                <td className="p-3">{v.status}</td>
                <td className="p-3">
                  <div className="flex flex-wrap gap-2">
                    {v.status === 'Draft' && (
                      <>
                        <Button size="sm" variant="ghost" onClick={() => { setEditing(v); setFormError(null); setDialogOpen(true); }}>
                          {t('common.edit')}
                        </Button>
                        <Button size="sm" onClick={() => void runAction(() => vouchersService.post(v.voucherID))}>
                          {t('vouchers.post')}
                        </Button>
                        <Button size="sm" variant="outline" onClick={() => void runAction(() => vouchersService.delete(v.voucherID))}>
                          {t('common.delete')}
                        </Button>
                      </>
                    )}
                    {v.status === 'Posted' && (
                      <Button size="sm" variant="outline" onClick={() => void runAction(() => vouchersService.cancel(v.voucherID))}>
                        {t('vouchers.cancel')}
                      </Button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={(open) => { setDialogOpen(open); if (!open) setEditing(null); }}
        title={editing ? t('vouchers.editVoucher') : t('vouchers.newVoucher')}
        fields={fields}
        initialValues={
          editing
            ? {
                type: editing.type,
                amount: editing.amount,
                cashAccountID: String(editing.cashAccountID),
                voucherDate: editing.voucherDate.slice(0, 10),
                partyName: editing.partyName ?? '',
                reference: editing.reference ?? '',
                description: editing.description ?? '',
              }
            : { type: 'Payment', voucherDate: today }
        }
        onSubmit={handleCreate}
        submitting={submitting}
        error={formError}
      />
    </div>
  );
}
