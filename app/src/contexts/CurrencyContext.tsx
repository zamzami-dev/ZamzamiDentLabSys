import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { labsService } from '@/api/services';
import { useAuth } from '@/auth/AuthContext';
import { CURRENCY_STORAGE_KEY, DEFAULT_CURRENCY } from '@/lib/format';

interface CurrencyContextValue {
  currency: string;
  setCurrency: (code: string) => void;
}

const CurrencyContext = createContext<CurrencyContextValue | undefined>(undefined);

function readStoredCurrency(): string {
  try {
    return localStorage.getItem(CURRENCY_STORAGE_KEY) || DEFAULT_CURRENCY;
  } catch {
    return DEFAULT_CURRENCY;
  }
}

/**
 * Keeps the lab currency in sync with the backend once the session is ready,
 * and caches it locally so the first paint never falls back to a wrong symbol.
 */
export function CurrencyProvider({ children }: { children: ReactNode }) {
  const { isAuthenticated } = useAuth();
  const [currency, setCurrencyState] = useState<string>(readStoredCurrency);

  const setCurrency = useCallback((code: string) => {
    const next = (code || DEFAULT_CURRENCY).toUpperCase();
    setCurrencyState(next);
    try {
      localStorage.setItem(CURRENCY_STORAGE_KEY, next);
    } catch {
      // Storage can be unavailable in private windows; state still works.
    }
  }, []);

  useEffect(() => {
    if (!isAuthenticated) return;
    let active = true;
    void labsService
      .current()
      .then((lab) => {
        if (active && lab?.currency) setCurrency(lab.currency);
      })
      .catch(() => {
        // Keep the cached/default currency when settings are not reachable.
      });
    return () => {
      active = false;
    };
  }, [isAuthenticated, setCurrency]);

  const value = useMemo(() => ({ currency, setCurrency }), [currency, setCurrency]);

  return <CurrencyContext.Provider value={value}>{children}</CurrencyContext.Provider>;
}

export function useCurrency(): CurrencyContextValue {
  const context = useContext(CurrencyContext);
  if (!context) {
    throw new Error('useCurrency must be used inside <CurrencyProvider>');
  }
  return context;
}
