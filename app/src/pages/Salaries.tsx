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
import { salariesService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { cn } from '@/lib/utils';
import type { SalaryPaymentDto, SalaryEmployeeDto, CashAccountDto } from '@/api/types';

const STATUS_COLORS: Record<string, string> = {
  Pending: 'bg-amber-100 text-amber-700 border-amber-200',
  Paid: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Settled: 'bg-sky-100 text-sky-700 border-sky-200',
  Cancelled: 'bg-slate-100 text-slate-700 border-slate-200',
};

const STATUSES = ['Pending', 'Paid', 'Settled', 'Cancelled'];

interface SalaryFilters {
  periodYear: string;
  periodMonth: string;
  status: string;
  search: string;
}

export default function Salaries() {
  const { t } = useTranslation();
  const { money, date, monthName } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<SalaryPaymentDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [employees, setEmployees] = useState<SalaryEmployeeDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [payingId, setPayingId] = useState<number | null>(null);
  const [payFormError, setPayFormError] = useState<string | null>(null);
  const [editingItem, setEditingItem] = useState<SalaryPaymentDto | null>(null);
  const [editSubmitting, setEditSubmitting] = useState(false);
  const [editFormError, setEditFormError] = useState<string | null>(null);
  const [generateOpen, setGenerateOpen] = useState(false);
  const [generating, setGenerating] = useState(false);
  const [generateError, setGenerateError] = useState<string | null>(null);

  const now = new Date();
  const emptyFilters: SalaryFilters = {
    periodYear: String(now.getFullYear()),
    periodMonth: '',
    status: '',
    search: '',
  };
  const [draft, setDraft] = useState<SalaryFilters>(emptyFilters);
  const [filters, setFilters] = useState<SalaryFilters>(emptyFilters);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, accs, emps] = await Promise.all([
        salariesService.list(labId, {
          periodYear: filters.periodYear ? Number(filters.periodYear) : undefined,
          periodMonth: filters.periodMonth ? Number(filters.periodMonth) : undefined,
          status: filters.status || undefined,
          search: filters.search || undefined,
          pageSize: 200,
        }),
        cashService.accounts(labId, true),
        salariesService.employees(labId),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setAccounts(Array.isArray(accs) ? accs : []);
      setEmployees(Array.isArray(emps) ? emps : []);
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

  // Employee ids overlap between technicians and users, so the select encodes both.
  const employeeOptions = useMemo(
    () =>
      employees
        .filter((e) => e.isActive)
        .map((e) => ({
          value: `${e.employeeType}:${e.employeeID}`,
          label: `${e.employeeName} (${e.employeeType === 1 ? t('salaries.technician') : t('salaries.user')}) — ${money(e.monthlySalary)}`,
        })),
    [employees, t, money],
  );

  const today = new Date().toISOString().slice(0, 10);

  const createFields: FieldDef[] = [
    { name: 'employeeID', label: t('salaries.employee'), type: 'select', required: true, options: employeeOptions },
    {
      name: 'paymentType',
      label: t('common.type'),
      type: 'select',
      required: true,
      options: [
        { value: '1', label: t('salaries.types.baseSalary') },
        { value: '2', label: t('salaries.types.allowance') },
        { value: '3', label: t('salaries.types.deduction') },
        { value: '4', label: t('salaries.types.bonus') },
        { value: '5', label: t('salaries.types.overtime') },
      ],
    },
    { name: 'periodYear', label: t('salaries.year'), type: 'number', required: true, min: 2000, max: 2100 },
    { name: 'periodMonth', label: t('salaries.month'), type: 'number', required: true, min: 1, max: 12 },
    { name: 'basicSalary', label: t('salaries.basicSalary'), type: 'number', required: true, min: 0, step: '0.01' },
    { name: 'allowances', label: t('salaries.allowances'), type: 'number', min: 0, step: '0.01' },
    { name: 'deductions', label: t('salaries.deductions'), type: 'number', min: 0, step: '0.01' },
    {
      name: 'cashAccountID',
      label: t('cash.account'),
      type: 'select',
      required: true,
      options: accountOptions,
    },
    { name: 'paymentDate', label: t('common.date'), type: 'date', required: true },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const payFields: FieldDef[] = [
    {
      name: 'cashAccountID',
      label: t('cash.account'),
      type: 'select',
      required: true,
      options: accountOptions,
    },
    { name: 'paymentDate', label: t('common.date'), type: 'date', required: true },
  ];

  const generateFields: FieldDef[] = [
    { name: 'periodYear', label: t('salaries.year'), type: 'number', required: true, min: 2000, max: 2100 },
    { name: 'periodMonth', label: t('salaries.month'), type: 'number', required: true, min: 1, max: 12 },
  ];

  const editFields: FieldDef[] = [
    { name: 'allowances', label: t('salaries.allowances'), type: 'number', min: 0, step: '0.01' },
    { name: 'deductions', label: t('salaries.deductions'), type: 'number', min: 0, step: '0.01' },
  ];

  const handleCreate = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const [typePart, idPart] = String(values.employeeID ?? '').split(':');
      const basic = Number(values.basicSalary ?? 0);
      const allowances = Number(values.allowances ?? 0);
      const deductions = Number(values.deductions ?? 0);
      await salariesService.create({
        labID: labId,
        employeeID: Number(idPart),
        employeeType: Number(typePart),
        paymentType: Number(values.paymentType),
        periodYear: Number(values.periodYear),
        periodMonth: Number(values.periodMonth),
        basicSalary: basic,
        allowances,
        deductions,
        netAmount: basic + allowances - deductions,
        paymentDate: String(values.paymentDate || today),
        cashAccountID: Number(values.cashAccountID),
        notes: values.notes ? String(values.notes) : undefined,
      });
      setDialogOpen(false);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleGenerate = async (values: Record<string, unknown>) => {
    setGenerating(true);
    setGenerateError(null);
    setSuccess(null);
    try {
      const created = await salariesService.generate(
        Number(values.periodYear),
        Number(values.periodMonth),
      );
      setGenerateOpen(false);
      setSuccess(t('salaries.generated', { count: created }));
      await load();
    } catch (err) {
      setGenerateError(getErrorMessage(err));
    } finally {
      setGenerating(false);
    }
  };

  const handlePay = async (values: Record<string, unknown>) => {
    if (payingId === null) return;
    setSubmitting(true);
    setPayFormError(null);
    try {
      await salariesService.pay(payingId, {
        cashAccountID: Number(values.cashAccountID),
        paymentDate: String(values.paymentDate || today),
      });
      setPayingId(null);
      await load();
    } catch (err) {
      setPayFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleCancel = async (id: number) => {
    setActionError(null);
    try {
      await salariesService.cancel(id);
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  const handleEdit = async (values: Record<string, unknown>) => {
    if (!editingItem) return;
    setEditSubmitting(true);
    setEditFormError(null);
    try {
      await salariesService.update(editingItem.salaryPaymentID, {
        allowances: Number(values.allowances ?? 0),
        deductions: Number(values.deductions ?? 0),
      });
      setEditingItem(null);
      await load();
    } catch (err) {
      setEditFormError(getErrorMessage(err));
    } finally {
      setEditSubmitting(false);
    }
  };

  const yearOptions = useMemo(() => {
    const current = now.getFullYear();
    return Array.from({ length: 6 }, (_, index) => current - 3 + index);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.salaries')}</h1>
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" onClick={() => { setGenerateError(null); setGenerateOpen(true); }}>
            {t('salaries.generate')}
          </Button>
          <Button onClick={() => setDialogOpen(true)}>{t('salaries.newSalary')}</Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}
      {success && <p className="text-sm text-emerald-600">{success}</p>}

      <FilterBar
        actions={
          <>
            <Button variant="outline" onClick={() => { setDraft(emptyFilters); setFilters(emptyFilters); }}>
              {t('common.resetFilters')}
            </Button>
            <Button onClick={() => setFilters({ ...draft })}>{t('common.applyFilters')}</Button>
          </>
        }
      >
        <FilterField label={t('salaries.year')} htmlFor="salary-year">
          <select
            id="salary-year"
            value={draft.periodYear}
            onChange={(e) => setDraft({ ...draft, periodYear: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('salaries.filters.allYears')}</option>
            {yearOptions.map((year) => (
              <option key={year} value={year}>{year}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('salaries.month')} htmlFor="salary-month">
          <select
            id="salary-month"
            value={draft.periodMonth}
            onChange={(e) => setDraft({ ...draft, periodMonth: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('salaries.filters.allMonths')}</option>
            {Array.from({ length: 12 }, (_, index) => index + 1).map((month) => (
              <option key={month} value={month}>{monthName(month)}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.status')} htmlFor="salary-status">
          <select
            id="salary-status"
            value={draft.status}
            onChange={(e) => setDraft({ ...draft, status: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('salaries.filters.allStatuses')}</option>
            {STATUSES.map((status) => (
              <option key={status} value={status}>{t(`salaries.statuses.${status}`)}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.search')} htmlFor="salary-search">
          <input
            id="salary-search"
            type="search"
            value={draft.search}
            onChange={(e) => setDraft({ ...draft, search: e.target.value })}
            onKeyDown={(e) => { if (e.key === 'Enter') setFilters({ ...draft }); }}
            placeholder={t('common.search')}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
      </FilterBar>

      <Card>
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t('salaries.number')}</TableHead>
                <TableHead>{t('salaries.employee')}</TableHead>
                <TableHead>{t('common.type')}</TableHead>
                <TableHead>{t('salaries.period')}</TableHead>
                <TableHead className="text-end">{t('salaries.netAmount')}</TableHead>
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
              ) : pagination.paged.map((s) => (
                <TableRow key={s.salaryPaymentID}>
                  <TableCell className="font-mono">{s.salaryNumber}</TableCell>
                  <TableCell>{s.employeeName || s.employeeID}</TableCell>
                  <TableCell>{t(`salaries.paymentTypes.${s.paymentType}`, s.paymentType)}</TableCell>
                  <TableCell className="tabular-nums">{monthName(s.periodMonth)} {s.periodYear}</TableCell>
                  <TableCell className="text-end font-medium tabular-nums">{money(s.netAmount)}</TableCell>
                  <TableCell className="tabular-nums">{date(s.paymentDate)}</TableCell>
                  <TableCell>
                    <Badge variant="outline" className={STATUS_COLORS[s.status] ?? ''}>
                      {t(`salaries.statuses.${s.status}`, s.status)}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <div className="flex flex-wrap gap-1">
                      {s.status === 'Pending' && (
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => { setEditFormError(null); setEditingItem(s); }}
                        >
                          {t('common.edit')}
                        </Button>
                      )}
                      {s.status === 'Pending' && (
                        <Button size="sm" onClick={() => setPayingId(s.salaryPaymentID)}>
                          {t('salaries.pay')}
                        </Button>
                      )}
                      {s.status !== 'Cancelled' && (
                        <Button size="sm" variant="outline" onClick={() => void handleCancel(s.salaryPaymentID)}>
                          {t('common.cancel')}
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
        onOpenChange={setDialogOpen}
        title={t('salaries.newSalary')}
        fields={createFields}
        initialValues={{
          paymentType: '1',
          periodYear: now.getFullYear(),
          periodMonth: now.getMonth() + 1,
          paymentDate: today,
        }}
        onSubmit={handleCreate}
        submitting={submitting}
        error={formError}
      />

      <EntityFormDialog
        open={generateOpen}
        onOpenChange={setGenerateOpen}
        title={t('salaries.generateTitle')}
        fields={generateFields}
        initialValues={{
          periodYear: now.getFullYear(),
          periodMonth: now.getMonth() + 1,
        }}
        onSubmit={handleGenerate}
        submitting={generating}
        error={generateError}
        submitLabel={t('salaries.generate')}
      />

      <EntityFormDialog
        open={payingId !== null}
        onOpenChange={(open) => { if (!open) setPayingId(null); }}
        title={t('salaries.paySalary')}
        fields={payFields}
        initialValues={{ paymentDate: today }}
        onSubmit={handlePay}
        submitting={submitting}
        error={payFormError}
      />

      <EntityFormDialog
        open={editingItem !== null}
        onOpenChange={(open) => { if (!open) setEditingItem(null); }}
        title={`${t('common.edit')} - ${editingItem?.salaryNumber ?? ''}`}
        fields={editFields}
        initialValues={{
          allowances: editingItem?.allowances ?? 0,
          deductions: editingItem?.deductions ?? 0,
        }}
        onSubmit={handleEdit}
        submitting={editSubmitting}
        error={editFormError}
      />
    </div>
  );
}
