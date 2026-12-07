import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { labsService } from '@/api/services';
import type { LabSettingsDto } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';
import type { PrintSettings } from './types';
import {
  DEFAULT_PRINT_SETTINGS,
  PrintSettingsContext,
  mapLabDtoToPrintSettings,
} from './printSettings';

export function PrintSettingsProvider({ children }: { children: ReactNode }) {
  const { isAuthenticated } = useAuth();
  const [settings, setSettings] = useState<PrintSettings>(DEFAULT_PRINT_SETTINGS);
  const [loading, setLoading] = useState(false);

  const refresh = useCallback(async () => {
    if (!isAuthenticated) {
      setSettings(DEFAULT_PRINT_SETTINGS);
      return;
    }
    setLoading(true);
    try {
      const dto = await labsService.current();
      setSettings(mapLabDtoToPrintSettings(dto));
    } catch {
      // Keep last known settings so printing still works if the fetch fails.
    } finally {
      setLoading(false);
    }
  }, [isAuthenticated]);

  const setFromDto = useCallback((dto: LabSettingsDto) => {
    setSettings(mapLabDtoToPrintSettings(dto));
  }, []);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const value = useMemo(
    () => ({ settings, loading, refresh, setFromDto }),
    [settings, loading, refresh, setFromDto],
  );

  return (
    <PrintSettingsContext.Provider value={value}>
      {children}
    </PrintSettingsContext.Provider>
  );
}
