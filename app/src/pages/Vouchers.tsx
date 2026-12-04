import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Table, Button, message } from 'antd';
import { vouchersService } from '../api/services';
import type { VoucherDto, PaginatedList } from '../api/types';

const VouchersPage: React.FC = () => {
  const { t } = useTranslation();
  const [vouchers, setVouchers] = useState<VoucherDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [filters, setFilters] = useState<{ type?: string; status?: string; search?: string }>({});

  const loadVouchers = async () => {
    setLoading(true);
    try {
      const response = await vouchersService.list(1, { page, pageSize, ...filters });
      setVouchers(response.items);
      setPage(response.page);
      setPageSize(response.pageSize);
    } catch (error) {
      message.error(t('errors.loadFailed'));
    } finally {
      setLoading(false);
    }
  };

  const handlePost = async (id: number) => {
    try {
      await vouchersService.post(id);
      message.success(t('vouchers.postSuccess'));
      loadVouchers();
    } catch (error) {
      message.error(t('errors.operationFailed'));
    }
  };

  const handleCancel = async (id: number) => {
    try {
      await vouchersService.cancel(id);
      message.success(t('vouchers.cancelSuccess'));
      loadVouchers();
    } catch (error) {
      message.error(t('errors.operationFailed'));
    }
  };

  useEffect(() => {
    loadVouchers();
  }, [page, pageSize, filters]);

  return (
    <div className="page-wrapper">
      <div className="page-title">
        <h1>{t('vouchers.title')}</h1>
        <Button
          type="primary"
          style={{ marginBottom: 16 }}
          onClick={loadVouchers}
          disabled={loading}
        >
          {loading ? t('common.loading') : t('vouchers.reload')}
        </Button>
      </div>

      {loading ? (
        <div>{t('common.loadingData')}</div>
      ) : (
        <div className="ant-table-wrapper">
          <Table
            dataSource={vouchers}
            columns={[
              {
                title: t('voucher.voucherID'),
                dataIndex: 'voucherID',
                key: 'voucherID',
              },
              {
                title: t('voucher.type'),
                dataIndex: 'type',
                key: 'type',
              },
              {
                title: t('voucher.amount'),
                dataIndex: 'amount',
                key: 'amount',
              },
              {
                title: t('voucher.reference'),
                dataIndex: 'reference',
                key: 'reference',
              },
              {
                title: t('voucher.status'),
                dataIndex: 'status',
                key: 'status',
              },
              {
                title: t('voucher.voucherDate'),
                dataIndex: 'voucherDate',
                key: 'voucherDate',
              },
              {
                title: t('common.actions'),
                render: (text: any, record: VoucherDto) => (
                  <React.Fragment>
                    {record.Status !== 'Posted' && (
                      <Button
                        size="small"
                        primary
                        onClick={() => handlePost(record.VoucherID)}
                      >
                        {t('vouchers.post')}
                      </Button>
                    )}
                    {record.Status !== 'Cancelled' && (
                      <Button
                        size="small"
                        danger
                        onClick={() => handleCancel(record.VoucherID)}
                      >
                        {t('vouchers.cancel')}
                      </Button>
                    )}
                    <Button
                      size="small"
                      default
                      onClick={() => window.alert(t('common.viewDetail'))}
                    >
                      {t('common.view')}
                    </Button>
                  </React.Fragment>
                ),
              },
            ]}
            pagination={false}
            loading={loading}
          />
        </div>
      )}
    </div>
  );
};

export default VouchersPage;