import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent } from '@/components/ui/card';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { FilterBar, FilterField, filterControlClass } from '@/components/common/FilterBar';
import { Pagination, usePagination } from '@/components/common/Pagination';
import { vouchersService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { cn } from '@/lib/utils';
import type { VoucherDto, CashAccountDto } from '@/api/types';
import { ExportButtons } from '@/features/printing/ExportButtons';
import { DocumentActions } from '@/features/printing/DocumentActions';
import { buildVoucherPrintModel } from '@/features/printing/documentModels';
import type { PrintColumn } from '@/features/printing/types';

const STATUS_COLORS: Record<string, string> = {
  Draft: 'bg-slate-100 text-slate-700 border-slate-200',
  Posted: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Cancelled: 'bg-rose-100 text-rose-700 border-rose-200',
};

const STATUSES = ['Draft', 'Posted', 'Cancelled'];

interface VoucherFilters {
  type: string;
  status: string;
  search: string;
}

const EMPTY_FILTERS: VoucherFilters = { type: '', status: '', search: '' };

export default function Vouchers() {
  const { t, i18n } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<VoucherDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [draft, setDraft] = useState<VoucherFilters>(EMPTY_FILTERS);
  const [filters, setFilters] = useState<VoucherFilters>(EMPTY_FILTERS);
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
          type: filters.type || undefined,
          status: filters.status || undefined,
          search: filters.search || undefined,
          pageSize: 200,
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
  }, [labId, filters]);

  const pagination = usePagination(items, 25);

  const accountOptions = useMemo(
    () => accounts.map((a) => ({
      value: String(a.cashAccountID),
      label: `${a.name} (${t(`cash.accountTypes.${a.type.toLowerCase()}`, a.type)})`,
    })),
    [accounts, t],
  );

  const today = new Date().toISOString().slice(0, 10);

  const voucherColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'voucherNumber', label: t('vouchers.number') },
      {
        key: 'type',
        label: t('common.type'),
        format: (v) => (v === 'Receipt' ? t('vouchers.receipt') : t('vouchers.payment')),
      },
      { key: 'amount', label: t('common.amount'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'cashAccountName', label: t('cash.account') },
      { key: 'partyName', label: t('vouchers.partyName') },
      { key: 'voucherDate', label: t('common.date'), format: (v) => date(String(v)) },
      {
        key: 'status',
        label: t('common.status'),
        format: (v) => t(`vouchers.statuses.${v}`, String(v)),
      },
    ],
    [t, money, date],
  );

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
        <div className="flex items-center gap-2">
          <ExportButtons
            title={t('vouchers.title')}
            columns={voucherColumns}
            rows={items as unknown as Record<string, unknown>[]}
            fileName={t('vouchers.title')}
          />
          <Button onClick={() => { setEditing(null); setFormError(null); setDialogOpen(true); }}>
            {t('vouchers.newVoucher')}
          </Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <FilterBar
        actions={
          <>
            <Button variant="outline" onClick={() => { setDraft(EMPTY_FILTERS); setFilters(EMPTY_FILTERS); }}>
              {t('common.resetFilters')}
            </Button>
            <Button onClick={() => setFilters({ ...draft })}>{t('common.applyFilters')}</Button>
          </>
        }
      >
        <FilterField label={t('common.type')} htmlFor="voucher-type">
          <select
            id="voucher-type"
            value={draft.type}
            onChange={(e) => setDraft({ ...draft, type: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('common.type')}: {t('common.all')}</option>
            <option value="Receipt">{t('vouchers.receipt')}</option>
            <option value="Payment">{t('vouchers.payment')}</option>
          </select>
        </FilterField>
        <FilterField label={t('common.status')} htmlFor="voucher-status">
          <select
            id="voucher-status"
            value={draft.status}
            onChange={(e) => setDraft({ ...draft, status: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('common.status')}: {t('common.all')}</option>
            {STATUSES.map((status) => (
              <option key={status} value={status}>{t(`vouchers.statuses.${status}`)}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.search')} htmlFor="voucher-search">
          <input
            id="voucher-search"
            type="search"
            value={draft.search}
            onChange={(e) => setDraft({ ...draft, search: e.target.value })}
            onKeyDown={(e) => { if (e.key === 'Enter') setFilters({ ...draft }); }}
            placeholder={t('vouchers.searchPlaceholder')}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
      </FilterBar>

      <Card>
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t('vouchers.number')}</TableHead>
                <TableHead>{t('common.type')}</TableHead>
                <TableHead className="text-end">{t('common.amount')}</TableHead>
                <TableHead>{t('cash.account')}</TableHead>
                <TableHead>{t('vouchers.partyName')}</TableHead>
                <TableHead>{t('common.date')}</TableHead>
                <TableHead>{t('common.status')}</TableHead>
                <TableHead>{t('common.actions')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {loading ? (
                <TableRow><TableCell colSpan={8} className="p-4">{t('common.loading')}</TableCell></TableRow>
              ) : pagination.total === 0 ? (
                <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noFilterResults')}</TableCell></TableRow>
              ) : pagination.paged.map((v) => (
                <TableRow key={v.voucherID}>
                  <TableCell className="font-mono">{v.voucherNumber}</TableCell>
                  <TableCell>
                    <Badge variant="outline">
                      {v.type === 'Receipt' ? t('vouchers.receipt') : t('vouchers.payment')}
                    </Badge>
                  </TableCell>
                  <TableCell className="text-end tabular-nums">{money(v.amount)}</TableCell>
                  <TableCell>{v.cashAccountName}</TableCell>
                  <TableCell>{v.partyName || '—'}</TableCell>
                  <TableCell className="tabular-nums">{date(v.voucherDate)}</TableCell>
                  <TableCell>
                    <Badge variant="outline" className={STATUS_COLORS[v.status] ?? ''}>
                      {t(`vouchers.statuses.${v.status}`, v.status)}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <div className="flex flex-wrap gap-1">
                      <DocumentActions document={buildVoucherPrintModel(v, i18n.language)} />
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
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Pagination
        page={pagination.page}
        totalPages={pagination.totalPages}
        total={pagination.total}
        pageSize={pagination.pageSize}
        onPageChange={pagination.setPage}
        onPageSizeChange={pagination.setPageSize}
      />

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
