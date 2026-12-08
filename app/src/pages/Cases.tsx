import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/auth/AuthContext';
import { casesService, techniciansService } from '@/api/services';
import { mapCase, mapTechnician } from '@/api/mappers';
import { CASE_STATUS_NUM } from '@/api/mappers';
import { hasPermission } from '@/auth/access';
import { getErrorMessage } from '@/api/client';
import type { Case, CaseStatus, Technician } from '@/types';
import { CaseFormDialog, CaseDetailsDialog, CasesList } from './cases-components';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';

export default function Cases() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;
  const canUpdateSteps = hasPermission(user, 'cases.steps');

  const [formDialogOpen, setFormDialogOpen] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [formSubmitting, setFormSubmitting] = useState(false);
  const [detailsCase, setDetailsCase] = useState<Case | null>(null);
  const [detailsDialogOpen, setDetailsDialogOpen] = useState(false);
  const [technicians, setTechnicians] = useState<Technician[]>([]);

  // Load technicians for step assignment
  useEffect(() => {
    let mounted = true;
    techniciansService.list(labId)
      .then((techs) => {
        if (mounted) setTechnicians(techs.map(mapTechnician));
      })
      .catch((error) => {
        console.error('Failed to load technicians:', error);
      });
    return () => { mounted = false; };
  }, [labId]);

  const handleNewCase = () => {
    setFormError(null);
    setFormDialogOpen(true);
  };

  const handleViewCase = async (caseItem: Case) => {
    try {
      const full = await casesService.getById(caseItem.id);
      setDetailsCase(mapCase(full));
      setDetailsDialogOpen(true);
    } catch (err) {
      setFormError(getErrorMessage(err));
    }
  };

  const handleStatusChange = async (caseItem: Case, newStatus: CaseStatus) => {
    await casesService.updateStatus(caseItem.id, CASE_STATUS_NUM[newStatus]);
  };

  const handleDeleteCase = async (caseItem: Case) => {
    await casesService.delete(caseItem.id);
  };

  const handleFormSubmit = async (payload: any) => {
    setFormError(null);
    setFormSubmitting(true);
    try {
      await casesService.create(payload);
      setFormDialogOpen(false);
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setFormSubmitting(false);
    }
  };

  const handleDetailsUpdated = async () => {
    if (detailsCase) {
      try {
        const full = await casesService.getById(detailsCase.id);
        setDetailsCase(mapCase(full));
      } catch (err) {
        setFormError(getErrorMessage(err));
      }
    }
  };

  return (
    <div className="space-y-6">
      <CasesList
        onNewCase={handleNewCase}
        onViewCase={handleViewCase}
        onDeleteCase={handleDeleteCase}
        onStatusChange={handleStatusChange}
        labId={labId}
      />

      {/* Create/Edit Case Dialog */}
      <CaseFormDialog
        open={formDialogOpen}
        onOpenChange={setFormDialogOpen}
        onSubmit={handleFormSubmit}
        submitting={formSubmitting}
        error={formError}
        labId={labId}
      />

      {/* Case Details Dialog */}
      <Dialog open={detailsDialogOpen} onOpenChange={setDetailsDialogOpen}>
        <DialogContent className="sm:max-w-3xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>{detailsCase ? `${t('cases.caseDetails')} - ${detailsCase.caseNumber}` : t('cases.caseDetails')}</DialogTitle>
          </DialogHeader>
          {detailsCase && (
            <CaseDetailsDialog
              caseData={detailsCase}
              technicians={technicians}
              canUpdate={canUpdateSteps}
              onUpdated={handleDetailsUpdated}
            />
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}