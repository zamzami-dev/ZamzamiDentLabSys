import { Routes, Route, Navigate } from 'react-router';
import { AppLayout } from '@/components/layout/AppLayout';
import { ProtectedRoute } from '@/auth/ProtectedRoute';
import { AdminRoute } from '@/auth/AdminRoute';
import Login from '@/pages/Login';
import Dashboard from '@/pages/Dashboard';
import Cases from '@/pages/Cases';
import Requests from '@/pages/Requests';
import Clinics from '@/pages/Clinics';
import Dentists from '@/pages/Dentists';
import Patients from '@/pages/Patients';
import Products from '@/pages/Products';
import Materials from '@/pages/Materials';
import Suppliers from '@/pages/Suppliers';
import Inventory from '@/pages/Inventory';
import Invoices from '@/pages/Invoices';
import Payments from '@/pages/Payments';
import Technicians from '@/pages/Technicians';
import WorkStages from '@/pages/WorkStages';
import Users from '@/pages/Users';
import Roles from '@/pages/Roles';
import Permissions from '@/pages/Permissions';
import Settings from '@/pages/Settings';
import Cash from '@/pages/Cash';
import Expenses from '@/pages/Expenses';
import Salaries from '@/pages/Salaries';
import Vouchers from '@/pages/Vouchers';
import Purchases from '@/pages/Purchases';
import Custody from '@/pages/Custody';
import Balances from '@/pages/Balances';

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<Dashboard />} />
          <Route path="/cases" element={<Cases />} />
          <Route path="/requests" element={<Requests />} />
          <Route path="/clinics" element={<Clinics />} />
          <Route path="/dentists" element={<Dentists />} />
          <Route path="/patients" element={<Patients />} />
          <Route path="/products" element={<Products />} />
          <Route path="/materials" element={<Materials />} />
          <Route path="/suppliers" element={<Suppliers />} />
          <Route path="/inventory" element={<Inventory />} />
          <Route path="/invoices" element={<Invoices />} />
          <Route path="/payments" element={<Payments />} />
          <Route path="/expenses" element={<Expenses />} />
          <Route path="/salaries" element={<Salaries />} />
          <Route path="/vouchers" element={<Vouchers />} />
          <Route path="/purchases" element={<Purchases />} />
          <Route path="/custody" element={<Custody />} />
          <Route path="/balances" element={<Balances />} />
          <Route path="/cash" element={<Cash />} />
          <Route path="/technicians" element={<Technicians />} />
          <Route path="/work-stages" element={<WorkStages />} />
          <Route element={<AdminRoute />}>
            <Route path="/users" element={<Users />} />
            <Route path="/roles" element={<Roles />} />
            <Route path="/permissions" element={<Permissions />} />
          </Route>
          <Route path="/settings" element={<Settings />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
