import { useState } from 'react';
import { Outlet } from 'react-router';
import { cn } from '@/lib/utils';
import { AppSidebar } from './AppSidebar';
import { AppNavbar } from './AppNavbar';
import { TableExportBar } from '@/features/printing/TableExportBar';

export function AppLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(
    () => typeof window === 'undefined' || window.matchMedia('(min-width: 1024px)').matches,
  );

  const toggleSidebar = () => setSidebarOpen((current) => !current);

  return (
    <div className="min-h-screen bg-background font-sans">
      <AppSidebar open={sidebarOpen} onToggle={toggleSidebar} />
      <div
        className={cn(
          'transition-[padding] duration-300 ease-in-out',
          sidebarOpen ? 'lg:ps-64' : 'lg:ps-16',
        )}
      >
        <AppNavbar sidebarOpen={sidebarOpen} onToggleSidebar={toggleSidebar} />
        <main className="p-4 pt-20 sm:p-6 sm:pt-20">
          <TableExportBar />
          <Outlet />
        </main>
      </div>
    </div>
  );
}
