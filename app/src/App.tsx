import { Routes, Route, Navigate } from 'react-router';
import { AppLayout } from '@/components/layout/AppLayout';
import { ProtectedRoute } from '@/auth/ProtectedRoute';
import Login from '@/pages/Login';
import Dashboard from '@/pages/Dashboard';
import Cases from '@/pages/Cases';
import Clinics from '@/pages/Clinics';
import Dentists from '@/pages/Dentists';
import Patients from '@/pages/Patients';
import Products from '@/pages/Products';
import Materials from '@/pages/Materials';
import Inventory from '@/pages/Inventory';
import Invoices from '@/pages/Invoices';
import Payments from '@/pages/Payments';
import Technicians from '@/pages/Technicians';
import WorkStages from '@/pages/WorkStages';
import Settings from '@/pages/Settings';

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<Dashboard />} />
          <Route path="/cases" element={<Cases />} />
          <Route path="/clinics" element={<Clinics />} />
          <Route path="/dentists" element={<Dentists />} />
          <Route path="/patients" element={<Patients />} />
          <Route path="/products" element={<Products />} />
          <Route path="/materials" element={<Materials />} />
          <Route path="/inventory" element={<Inventory />} />
          <Route path="/invoices" element={<Invoices />} />
          <Route path="/payments" element={<Payments />} />
          <Route path="/technicians" element={<Technicians />} />
          <Route path="/work-stages" element={<WorkStages />} />
          <Route path="/settings" element={<Settings />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
