import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/auth/AuthContext';
import { casesService, techniciansService, workStagesService } from '@/api/services';
import { mapCase, mapTechnician } from '@/api/mappers';
import { CASE_STATUS_NUM } from '@/api/mappers';
import { hasPermission } from '@/auth/access';
import { getErrorMessage } from '@/api/client';
import type { Case, CaseStatus, Technician } from '@/types';
import type { WorkStageDto } from '@/api/types';
import { CaseFormDialog, CaseDetailsDialog, CasesList } from './cases-components';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';

export default function Cases() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;
  const canUpdateSteps = hasPermission(user, 'cases.steps');
  const canUpdateCases = hasPermission(user, 'cases.update');
  const canAssignSteps = hasPermission(user, 'cases.assign');

  const [formDialogOpen, setFormDialogOpen] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [formSubmitting, setFormSubmitting] = useState(false);
  const [editingCase, setEditingCase] = useState<Case | null>(null);
  const [detailsCase, setDetailsCase] = useState<Case | null>(null);
  const [detailsDialogOpen, setDetailsDialogOpen] = useState(false);
  const [technicians, setTechnicians] = useState<Technician[]>([]);
  const [workStages, setWorkStages] = useState<WorkStageDto[]>([]);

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

  // Load the lab stage catalogue for adding stages to an item.
  useEffect(() => {
    let mounted = true;
    workStagesService.list(labId)
      .then((stages) => {
        if (mounted) setWorkStages(stages);
      })
      .catch((error) => {
        console.error('Failed to load work stages:', error);
      });
    return () => { mounted = false; };
  }, [labId]);

  const handleNewCase = () => {
    setFormError(null);
    setEditingCase(null);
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

  const handleEditCase = () => {
    if (!detailsCase) return;
    setFormError(null);
    setEditingCase(detailsCase);
    setDetailsDialogOpen(false);
    setFormDialogOpen(true);
  };

  const handleFormSubmit = async (payload: any) => {
    setFormError(null);
    setFormSubmitting(true);
    try {
      if (editingCase) {
        await casesService.update(editingCase.id, payload);
        const full = await casesService.getById(editingCase.id);
        setDetailsCase(mapCase(full));
        setDetailsDialogOpen(true);
      } else {
        await casesService.create(payload);
      }
      setEditingCase(null);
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

  const canEditDetails =
    canUpdateCases &&
    detailsCase != null &&
    detailsCase.status !== 'delivered' &&
    detailsCase.status !== 'cancelled';

  const editInitialValues = editingCase
    ? {
        clinicID: editingCase.clinicId ? String(editingCase.clinicId) : '',
        dentistID: editingCase.dentistId ? String(editingCase.dentistId) : '',
        patientID: editingCase.patientId ? String(editingCase.patientId) : '',
        patientNameFree: editingCase.patientNameFree ?? '',
        caseTypeID: editingCase.caseTypeId ? String(editingCase.caseTypeId) : '',
        technicianWageCap: editingCase.technicianWageCap ?? '',
        impressionType: editingCase.impressionType ?? '',
        receivedDate: editingCase.receivedDate ?? '',
        trialDate: editingCase.trialDate ?? '',
        dueDate: editingCase.dueDate ?? '',
        priority: editingCase.priority,
        clinicalNotes: editingCase.notes ?? '',
        specialInstructions: editingCase.specialInstructions ?? '',
      }
    : undefined;

  const editInitialItems = editingCase
    ? editingCase.items.map((item) => ({
        itemID: item.id,
        productID: item.productID ? String(item.productID) : '',
        toothNumbers: item.toothNumbers,
        shadeID: item.shadeID ? String(item.shadeID) : '',
        shadeNote: item.shadeNote ?? '',
        quantity: String(item.quantity),
        unitPrice: item.unitPrice != null ? String(item.unitPrice) : '0',
      }))
    : undefined;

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
      {formDialogOpen && (
        <CaseFormDialog
          open={formDialogOpen}
          onOpenChange={(open) => {
            setFormDialogOpen(open);
            if (!open) setEditingCase(null);
          }}
          onSubmit={handleFormSubmit}
          submitting={formSubmitting}
          error={formError}
          mode={editingCase ? 'edit' : 'create'}
          initialValues={editInitialValues}
          initialCaseItems={editInitialItems}
          labId={labId}
        />
      )}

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
              workStages={workStages}
              canUpdate={canUpdateSteps}
              canAssign={canAssignSteps}
              canEdit={canEditDetails}
              onEdit={handleEditCase}
              onUpdated={handleDetailsUpdated}
            />
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}