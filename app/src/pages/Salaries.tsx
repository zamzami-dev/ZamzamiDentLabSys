import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Table, Button, message } from 'antd';
import { salariesService } from '../api/services';
import type { SalaryPaymentDto, PaginatedList } from '../api/types';

const SalariesPage: React.FC = () => {
  const { t } = useTranslation();
  const [salaries, setSalaries] = useState<SalaryPaymentDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [filters, setFilters] = useState<{ employeeId?: number; search?: string }>({});

  const loadSalaries = async () => {
    setLoading(true);
    try {
      const response = await salariesService.list(1, { page, pageSize, ...filters });
      setSalaries(response.items);
      setPage(response.page);
      setPageSize(response.pageSize);
    } catch (error) {
      message.error(t('errors.loadFailed'));
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async (id: number) => {
    if (window.confirm(t('common.confirmDelete'))) {
      // TODO: implement delete
    }
  };

  useEffect(() => {
    loadSalaries();
  }, [page, pageSize, filters]);

  return (
    <div className="page-wrapper">
      <div className="page-title">
        <h1>{t('salaries.title')}</h1>
        <Button
          type="primary"
          style={{ marginBottom: 16 }}
          onClick={loadSalaries}
          disabled={loading}
        >
          {loading ? t('common.loading') : t('salaries.reload')}
        </Button>
      </div>

      {loading ? (
        <div>{t('common.loadingData')}</div>
      ) : (
        <div className="ant-table-wrapper">
          <Table
            dataSource={salaries}
            columns={[
              {
                title: t('salary.salaryPaymentID'),
                dataIndex: 'salaryPaymentID',
                key: 'salaryPaymentID',
              },
              {
                title: t('salary.paymentType'),
                dataIndex: 'paymentType',
                key: 'paymentType',
              },
              {
                title: t('salary.periodYear'),
                dataIndex: 'periodYear',
                key: 'periodYear',
              },
              {
                title: t('salary.periodMonth'),
                dataIndex: 'periodMonth',
                key: 'periodMonth',
              },
              {
                title: t('salary.basicSalary'),
                dataIndex: 'basicSalary',
                key: 'basicSalary',
              },
              {
                title: t('salary.allowances'),
                dataIndex: 'allowances',
                key: 'allowances',
              },
              {
                title: t('salary.deductions'),
                dataIndex: 'deductions',
                key: 'deductions',
              },
              {
                title: t('salary.netAmount'),
                dataIndex: 'netAmount',
                key: 'netAmount',
              },
              {
                title: t('salary.paymentDate'),
                dataIndex: 'paymentDate',
                key: 'paymentDate',
              },
              {
                title: t('salary.status'),
                dataIndex: 'status',
                key: 'status',
              },
              {
                title: t('common.actions'),
                render: (text: any, record: SalaryPaymentDto) => (
                  <React.Fragment>
                    <Button
                      size="small"
                      danger
                      onClick={() => handleDelete(record.salaryPaymentID)}
                    >
                      {t('common.delete')}
                    </Button>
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

export default SalariesPage;