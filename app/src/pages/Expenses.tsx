import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Table, Button, Tag, message } from 'antd';
import { expensesService } from '../api/services';
import type { ExpenseDto, PaginatedList } from '../api/types';

const ExpensesPage: React.FC = () => {
  const { t } = useTranslation();
  const [expenses, setExpenses] = useState<ExpenseDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [filters, setFilters] = useState<{ categoryId?: number; search?: string }>({});

  const loadExpenses = async () => {
    setLoading(true);
    try {
      const response = await expensesService.list(1, { page, pageSize, ...filters });
      setExpenses(response.items);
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
    loadExpenses();
  }, [page, pageSize, filters]);

  return (
    <div className="page-wrapper">
      <div className="page-title">
        <h1>{t('expenses.title')}</h1>
        <Button
          type="primary"
          style={{ marginBottom: 16 }}
          onClick={loadExpenses}
          disabled={loading}
        >
          {loading ? t('common.loading') : t('expenses.reload')}
        </Button>
      </div>

      {loading ? (
        <div>{t('common.loadingData')}</div>
      ) : (
        <div className="ant-table-wrapper">
          <Table
            dataSource={expenses}
            columns={[
              {
                title: t('expense.expenseID'),
                dataIndex: 'expenseID',
                key: 'expenseID',
              },
              {
                title: t('expense.reference'),
                dataIndex: 'reference',
                key: 'reference',
              },
              {
                title: t('expense.amount'),
                dataIndex: 'amount',
                key: 'amount',
              },
              {
                title: t('expense.date'),
                dataIndex: 'date',
                key: 'date',
              },
              {
                title: t('expense.categoryName'),
                dataIndex: 'categoryName',
                key: 'categoryName',
              },
              {
                title: t('expense.status'),
                dataIndex: 'status',
                key: 'status',
              },
              {
                title: t('expense.supplierName'),
                dataIndex: 'supplierName',
                key: 'supplierName',
              },
              {
                title: t('common.actions'),
                render: (text: any, record: ExpenseDto) => (
                  <React.Fragment>
                    <Button
                      size="small"
                      danger
                      onClick={() => handleDelete(record.expenseID)}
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
            ]
            }
            pagination={false}
            loading={loading}
          />
        </div>
      )}
    </div>
  );
};

export default ExpensesPage;