import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { expensesService } from '../api/services';
import type { ExpenseDto } from '../api/types';
import { Button } from '@/components/ui/button';

export default function Expenses() {
  const { t } = useTranslation();
  const [items, setItems] = useState<ExpenseDto[]>([]);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      const res = await expensesService.list(1, { page: 1, pageSize: 25 });
      setItems(res.items ?? []);
    } catch {
      setItems([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('nav.expenses')}</h1>
        <Button onClick={() => void load()} disabled={loading}>{t('common.refresh', { defaultValue: 'Refresh' })}</Button>
      </div>
      <div className="rounded-lg border bg-card">
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b bg-muted/50">
              <tr>
                <th className="p-3 text-start">{t('common.id', { defaultValue: 'ID' })}</th>
                <th className="p-3 text-start">{t('common.reference', { defaultValue: 'Reference' })}</th>
                <th className="p-3 text-start">{t('common.amount', { defaultValue: 'Amount' })}</th>
                <th className="p-3 text-start">{t('common.date', { defaultValue: 'Date' })}</th>
                <th className="p-3 text-start">{t('common.category', { defaultValue: 'Category' })}</th>
                <th className="p-3 text-start">{t('common.status', { defaultValue: 'Status' })}</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td className="p-4" colSpan={6}>{t('common.loading')}</td></tr>
              ) : items.length === 0 ? (
                <tr><td className="p-4 text-muted-foreground" colSpan={6}>{t('common.noData')}</td></tr>
              ) : items.map((e) => (
                <tr key={e.expenseID} className="border-b last:border-0">
                  <td className="p-3">{e.expenseID}</td>
                  <td className="p-3">{e.reference}</td>
                  <td className="p-3">{e.amount}</td>
                  <td className="p-3">{e.date}</td>
                  <td className="p-3">{e.categoryName}</td>
                  <td className="p-3">{e.status}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
