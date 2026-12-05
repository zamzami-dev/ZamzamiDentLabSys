import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { salariesService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type { SalaryPaymentDto, SalaryEmployeeDto, CashAccountDto } from '@/api/types';

export default function Salaries() {
  const { t } = useTranslation();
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

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, accs, emps] = await Promise.all([
        salariesService.list(labId, { pageSize: 100 }),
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
  }, [labId]);

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  // Employee ids overlap between technicians and users, so the select encodes both.
  const employeeOptions = useMemo(
    () =>
      employees
        .filter((e) => e.isActive)
        .map((e) => ({
          value: `${e.employeeType}:${e.employeeID}`,
          label: `${e.employeeName} (${e.employeeType === 1 ? t('salaries.technician') : t('salaries.user')}) — ${e.monthlySalary}`,
        })),
    [employees, t],
  );

  const today = new Date().toISOString().slice(0, 10);
  const now = new Date();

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

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.salaries')}</h1>
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" onClick={() => { setGenerateError(null); setGenerateOpen(true); }}>
            {t('salaries.generate')}
          </Button>
          <Button onClick={() => setDialogOpen(true)}>{t('common.add')}</Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}
      {success && <p className="text-sm text-emerald-600">{success}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('common.id')}</th>
              <th className="p-3 text-start">{t('salaries.number')}</th>
              <th className="p-3 text-start">{t('salaries.employee')}</th>
              <th className="p-3 text-start">{t('common.type')}</th>
              <th className="p-3 text-start">{t('salaries.period')}</th>
              <th className="p-3 text-start">{t('salaries.netAmount')}</th>
              <th className="p-3 text-start">{t('common.date')}</th>
              <th className="p-3 text-start">{t('common.status')}</th>
              <th className="p-3 text-start">{t('common.actions')}</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td className="p-4" colSpan={9}>{t('common.loading')}</td></tr>
            ) : items.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={9}>{t('common.noData')}</td></tr>
            ) : items.map((s) => (
              <tr key={s.salaryPaymentID} className="border-b last:border-0">
                <td className="p-3">{s.salaryPaymentID}</td>
                <td className="p-3 font-mono">{s.salaryNumber}</td>
                <td className="p-3">{s.employeeName || s.employeeID}</td>
                <td className="p-3">{s.paymentType}</td>
                <td className="p-3">{s.periodYear}/{String(s.periodMonth).padStart(2, '0')}</td>
                <td className="p-3">{s.netAmount}</td>
                <td className="p-3">{s.paymentDate}</td>
                <td className="p-3">{s.status}</td>
                <td className="p-3">
                  <div className="flex flex-wrap gap-2">
                    {s.status === 'Pending' && (
                      <Button
                        size="sm"
                        variant="outline"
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
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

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
