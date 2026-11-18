import { useState } from 'react';
import { Outlet } from 'react-router';
import { cn } from '@/lib/utils';
import { useLanguage } from '@/hooks/useLanguage';
import { AppSidebar } from './AppSidebar';
import { AppNavbar } from './AppNavbar';

export function AppLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(true);
  const { isRTL } = useLanguage();

  const toggleSidebar = () => setSidebarOpen(!sidebarOpen);

  return (
    <div className={cn('min-h-screen bg-background', isRTL ? 'font-sans' : 'font-sans')}>
      <AppSidebar open={sidebarOpen} onToggle={toggleSidebar} />
      <div
        className={cn(
          'transition-all duration-300 ease-in-out',
          sidebarOpen ? (isRTL ? 'mr-64' : 'ml-64') : (isRTL ? 'mr-16' : 'ml-16')
        )}
      >
        <AppNavbar sidebarOpen={sidebarOpen} onToggleSidebar={toggleSidebar} />
        <main className="p-6 pt-20">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
