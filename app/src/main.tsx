import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import { AuthProvider } from '@/auth/AuthContext';
import { NotificationProvider } from '@/notifications/NotificationProvider';
import { CurrencyProvider } from '@/contexts/CurrencyContext';
import { PrintSettingsProvider } from '@/features/printing/PrintSettingsContext';
import { Toaster } from '@/components/ui/sonner';
import '@fontsource/cairo/400.css';
import '@fontsource/cairo/500.css';
import '@fontsource/cairo/600.css';
import '@fontsource/cairo/700.css';
import './i18n';
import './index.css';
import App from './App.tsx';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <CurrencyProvider>
          <PrintSettingsProvider>
            <App />
          </PrintSettingsProvider>
          <NotificationProvider>
            <App />
            <Toaster position="top-center" richColors closeButton />
          </NotificationProvider>
        </CurrencyProvider>
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
);
