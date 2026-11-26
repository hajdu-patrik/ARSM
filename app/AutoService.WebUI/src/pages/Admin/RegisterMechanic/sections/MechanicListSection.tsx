import { memo } from 'react';
import { useTranslation } from 'react-i18next';
import { ShieldPlus, Trash2 } from 'lucide-react';
import { useToastStore } from '../../../../store/toast.store';
import { ConfirmModal } from '../../../../components/common/ConfirmModal';
import { Pagination } from '../../../../components/common/Pagination';
import { buildMechanicDisplayName } from '../helpers';
import { useMechanicListState } from '../useMechanicListState';
import { useMechanicPasswordReset } from '../useMechanicPasswordReset';
import { useMechanicPromotion } from '../useMechanicPromotion';
import { MECHANIC_LIST_PAGE_SIZE } from '../constants';
import { MechanicListToolbar } from './MechanicListToolbar';
import { MechanicPasswordResetModal } from './MechanicPasswordResetModal';
import { MechanicRow } from './MechanicRow';
import {
  centeredLoadingWrapperClass,
  emptyStateBoxClass,
  loadingSpinnerClass,
  mutedBodyTextClass,
} from '../../../../utils/formStyles';

/** Renders the admin mechanic roster: server-side search, fixed-size pages, and promote, password reset and delete actions. */
export const MechanicListSection = memo(function MechanicListSection() {
  const { t } = useTranslation();
  const showSuccessToast = useToastStore((state) => state.showSuccess);
  const showErrorToast = useToastStore((state) => state.showError);
  const showWarningToast = useToastStore((state) => state.showWarning);

  const {
    isLoading,
    mechanics,
    totalCount,
    page,
    setPage,
    isPlaceholderData,
    removableMechanicCount,
    hasSearch,
    searchTerm,
    setSearchTerm,
    clearSearch,
    deleteTarget,
    isDeleting,
    openDeleteModal,
    closeDeleteModal,
    handleDelete,
  } = useMechanicListState({
    showErrorToast,
    showSuccessToast,
  });
  const passwordReset = useMechanicPasswordReset({ showErrorToast, showSuccessToast, showWarningToast });
  const promotion = useMechanicPromotion({ showErrorToast, showSuccessToast });

  const highlightQuery = searchTerm.trim();

  if (isLoading) {
    return (
      <div role="status" aria-label={t('admin.loadingMechanics')} className={centeredLoadingWrapperClass}>
        <div className={`h-8 w-8 ${loadingSpinnerClass}`} />
      </div>
    );
  }

  return (
    <>
      {totalCount === 0 && !hasSearch ? (
        <p className={emptyStateBoxClass}>{t('admin.noMechanics')}</p>
      ) : (
        <div className="space-y-3">
          <MechanicListToolbar
            t={t}
            searchTerm={searchTerm}
            onSearchChange={setSearchTerm}
            onClearSearch={clearSearch}
          />

          {mechanics.length > 0 ? (
            <div className="flex flex-col gap-3">
              {mechanics.map((mechanic) => (
                <MechanicRow
                  key={mechanic.personId}
                  mechanic={mechanic}
                  highlightQuery={highlightQuery}
                  canRemove={!mechanic.isAdmin && removableMechanicCount > 1}
                  onPromote={promotion.openPromotion}
                  onResetPassword={passwordReset.openPasswordReset}
                  onDelete={openDeleteModal}
                />
              ))}
            </div>
          ) : (
            <p className={emptyStateBoxClass}>{t('admin.noMechanicsFound')}</p>
          )}

          <Pagination
            page={page}
            totalCount={totalCount}
            pageSize={MECHANIC_LIST_PAGE_SIZE}
            onPageChange={setPage}
            isLoading={isPlaceholderData}
            testIdPrefix="mechanics-pagination"
          />
        </div>
      )}

      <MechanicPasswordResetModal
        target={passwordReset.resetTarget}
        temporaryPassword={passwordReset.temporaryPassword}
        passwordError={passwordReset.passwordError}
        isResetting={passwordReset.isResetting}
        onPasswordChange={passwordReset.changeTemporaryPassword}
        onClose={passwordReset.closePasswordReset}
        onConfirm={passwordReset.confirmPasswordReset}
      />

      <ConfirmModal
        isOpen={promotion.promoteTarget !== null}
        title={t('admin.promoteMechanicModalTitle')}
        isBusy={promotion.isPromoting}
        onClose={promotion.closePromotion}
        onConfirm={promotion.confirmPromotion}
        confirmLabel={t('admin.confirmPromote')}
        busyLabel={t('admin.promotingMechanic')}
        icon={ShieldPlus}
        tone="primary"
        confirmDisabled={!promotion.promoteTarget}
        confirmTestId="mechanic-promote-confirm"
      >
        <p className={`break-words ${mutedBodyTextClass} [overflow-wrap:anywhere]`}>
          {t('admin.promoteMechanicMessage', {
            name: promotion.promoteTarget ? buildMechanicDisplayName(promotion.promoteTarget) : '',
            email: promotion.promoteTarget?.email ?? '',
          })}
        </p>
      </ConfirmModal>

      <ConfirmModal
        isOpen={deleteTarget !== null}
        title={t('admin.deleteMechanicModalTitle')}
        isBusy={isDeleting}
        onClose={closeDeleteModal}
        onConfirm={handleDelete}
        confirmLabel={t('admin.confirmDelete')}
        busyLabel={t('common.actions.deleting')}
        icon={Trash2}
        tone="danger"
        confirmDisabled={!deleteTarget}
      >
        <p className={`break-words ${mutedBodyTextClass} [overflow-wrap:anywhere]`}>
          {t('admin.deleteMechanicWarning', {
            name: deleteTarget ? buildMechanicDisplayName(deleteTarget) : '',
            email: deleteTarget?.email ?? '',
          })}
        </p>
      </ConfirmModal>
    </>
  );
});
