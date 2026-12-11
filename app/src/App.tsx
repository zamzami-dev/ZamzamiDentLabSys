import { lazy, Suspense } from 'react';
import { Routes, Route, Navigate } from 'react-router';
import { AppLayout } from '@/components/layout/AppLayout';
import { ProtectedRoute } from '@/auth/ProtectedRoute';
import { AdminRoute } from '@/auth/AdminRoute';
import { PermissionRoute } from '@/auth/PermissionRoute';
import { LoadingState } from '@/components/common/AsyncState';
import Login from '@/pages/Login';

// Route-level code splitting keeps the initial bundle small: each page is
// loaded on demand instead of shipping the whole application up front.
const Dashboard = lazy(() => import('@/pages/Dashboard'));
const Cases = lazy(() => import('@/pages/Cases'));
const MyWork = lazy(() => import('@/pages/MyWork'));
const Requests = lazy(() => import('@/pages/Requests'));
const Clinics = lazy(() => import('@/pages/Clinics'));
const Dentists = lazy(() => import('@/pages/Dentists'));
const Patients = lazy(() => import('@/pages/Patients'));
const Products = lazy(() => import('@/pages/Products'));
const Materials = lazy(() => import('@/pages/Materials'));
const Suppliers = lazy(() => import('@/pages/Suppliers'));
const Inventory = lazy(() => import('@/pages/Inventory'));
const Invoices = lazy(() => import('@/pages/Invoices'));
const Payments = lazy(() => import('@/pages/Payments'));
const Technicians = lazy(() => import('@/pages/Technicians'));
const WorkStages = lazy(() => import('@/pages/WorkStages'));
const Pricing = lazy(() => import('@/pages/Pricing'));
const NotificationRules = lazy(() => import('@/pages/NotificationRules'));
const Users = lazy(() => import('@/pages/Users'));
const Roles = lazy(() => import('@/pages/Roles'));
const Permissions = lazy(() => import('@/pages/Permissions'));
const Settings = lazy(() => import('@/pages/Settings'));
const Profile = lazy(() => import('@/pages/Profile'));
const Cash = lazy(() => import('@/pages/Cash'));
const Expenses = lazy(() => import('@/pages/Expenses'));
const Salaries = lazy(() => import('@/pages/Salaries'));
const Vouchers = lazy(() => import('@/pages/Vouchers'));
const Purchases = lazy(() => import('@/pages/Purchases'));
const Custody = lazy(() => import('@/pages/Custody'));
const Balances = lazy(() => import('@/pages/Balances'));
const Reports = lazy(() => import('@/pages/Reports'));
const AuditLogs = lazy(() => import('@/pages/AuditLogs'));

export default function App() {
  return (
    <Suspense fallback={<LoadingState />}>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route element={<ProtectedRoute />}>
          <Route element={<AppLayout />}>
            <Route path="/" element={<Dashboard />} />
            <Route path="/cases" element={<Cases />} />
            <Route path="/my-work" element={<MyWork />} />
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
            <Route path="/reports" element={<Reports />} />
            <Route path="/cash" element={<Cash />} />
            <Route path="/technicians" element={<Technicians />} />
            <Route path="/work-stages" element={<WorkStages />} />
            <Route path="/pricing" element={<Pricing />} />
            <Route element={<AdminRoute />}>
              <Route path="/users" element={<Users />} />
              <Route path="/roles" element={<Roles />} />
              <Route path="/permissions" element={<Permissions />} />
            </Route>
            <Route element={<PermissionRoute permission="audit.view" />}>
              <Route path="/audit-logs" element={<AuditLogs />} />
            </Route>
            <Route element={<PermissionRoute permission="notifications.manage" />}>
              <Route path="/notification-rules" element={<NotificationRules />} />
            </Route>
            <Route path="/settings" element={<Settings />} />
            <Route path="/settings" element={<Settings />} />
            <Route path="/profile" element={<Profile />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}
