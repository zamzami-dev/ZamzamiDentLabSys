import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { vouchersService } from '../api/services';
import type { VoucherDto } from '../api/types';
import { Button } from '@/components/ui/button';

export default function Vouchers() {
  const { t } = useTranslation();
  const [items, setItems] = useState<VoucherDto[]>([]);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      const res = await vouchersService.list(1, { page: 1, pageSize: 25 });
      setItems(res.items ?? []);
    } catch {
      setItems([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  const postVoucher = async (id: number) => {
    await vouchersService.post(id);
    await load();
  };

  const cancelVoucher = async (id: number) => {
    await vouchersService.cancel(id);
    await load();
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('nav.vouchers')}</h1>
        <Button onClick={() => void load()} disabled={loading}>{t('common.refresh', { defaultValue: 'Refresh' })}</Button>
      </div>
      <div className="rounded-lg border bg-card">
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b bg-muted/50">
              <tr>
                <th className="p-3 text-start">{t('common.id', { defaultValue: 'ID' })}</th>
                <th className="p-3 text-start">{t('common.type', { defaultValue: 'Type' })}</th>
                <th className="p-3 text-start">{t('common.amount', { defaultValue: 'Amount' })}</th>
                <th className="p-3 text-start">{t('common.date', { defaultValue: 'Date' })}</th>
                <th className="p-3 text-start">{t('common.status', { defaultValue: 'Status' })}</th>
                <th className="p-3 text-start">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td className="p-4" colSpan={6}>{t('common.loading')}</td></tr>
              ) : items.length === 0 ? (
                <tr><td className="p-4 text-muted-foreground" colSpan={6}>{t('common.noData')}</td></tr>
              ) : items.map((v) => (
                <tr key={v.voucherID} className="border-b last:border-0">
                  <td className="p-3">{v.voucherID}</td>
                  <td className="p-3">{v.type}</td>
                  <td className="p-3">{v.amount}</td>
                  <td className="p-3">{v.voucherDate}</td>
                  <td className="p-3">{v.status}</td>
                  <td className="p-3 flex gap-2">
                    {v.status !== 'Posted' && <Button size="sm" onClick={() => void postVoucher(v.voucherID)}>{t('vouchers.post', { defaultValue: 'Post' })}</Button>}
                    {v.status !== 'Cancelled' && <Button size="sm" variant="outline" onClick={() => void cancelVoucher(v.voucherID)}>{t('common.cancel')}</Button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
