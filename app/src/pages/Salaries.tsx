import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { salariesService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type { SalaryPaymentDto, CashAccountDto } from '@/api/types';

export default function Salaries() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<SalaryPaymentDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [payingId, setPayingId] = useState<number | null>(null);
  const [payFormError, setPayFormError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, accs] = await Promise.all([
        salariesService.list(labId, { pageSize: 100 }),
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
  }, [labId]);

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  const today = new Date().toISOString().slice(0, 10);
  const now = new Date();

  const createFields: FieldDef[] = [
    { name: 'employeeID', label: t('salaries.employee'), type: 'number', required: true, min: 1 },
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

  const handleCreate = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const basic = Number(values.basicSalary ?? 0);
      const allowances = Number(values.allowances ?? 0);
      const deductions = Number(values.deductions ?? 0);
      await salariesService.create({
        labID: labId,
        employeeID: Number(values.employeeID),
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

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.salaries')}</h1>
        <Button onClick={() => setDialogOpen(true)}>{t('common.add')}</Button>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('common.id')}</th>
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
              <tr><td className="p-4" colSpan={7}>{t('common.loading')}</td></tr>
            ) : items.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={7}>{t('common.noData')}</td></tr>
            ) : items.map((s) => (
              <tr key={s.salaryPaymentID} className="border-b last:border-0">
                <td className="p-3">{s.salaryPaymentID}</td>
                <td className="p-3">{s.paymentType}</td>
                <td className="p-3">{s.periodYear}/{String(s.periodMonth).padStart(2, '0')}</td>
                <td className="p-3">{s.netAmount}</td>
                <td className="p-3">{s.paymentDate}</td>
                <td className="p-3">{s.status}</td>
                <td className="p-3">
                  <div className="flex flex-wrap gap-2">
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
        open={payingId !== null}
        onOpenChange={(open) => { if (!open) setPayingId(null); }}
        title={t('salaries.paySalary')}
        fields={payFields}
        initialValues={{ paymentDate: today }}
        onSubmit={handlePay}
        submitting={submitting}
        error={payFormError}
      />
    </div>
  );
}
