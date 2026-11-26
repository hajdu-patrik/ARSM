import { useTranslation } from 'react-i18next';
import { KeyRound, ShieldPlus, Trash2 } from 'lucide-react';
import type { MechanicListItem } from '../../../../services/admin/admin.service';
import { HighlightedText } from '../../../../components/common/HighlightedText';
import { StatusPillBadge } from '../../../../components/common/StatusPillBadge';
import { MechanicAvatar } from '../../../Scheduler/components/shared/MechanicAvatar';
import { toneBadgeClasses } from '../../../../utils/styles/toneStyles';
import { buildMechanicDisplayName } from '../helpers';
import {
  compactInputSurfaceClass,
  compactListPrimaryWrapTextClass,
  compactListSecondaryTextClass,
  defaultIconClass,
  rowHoverMotionClass,
} from '../../../../utils/formStyles';
import {
  mechanicAccentIconButtonClass,
  mechanicDangerIconButtonClass,
  mechanicWarningIconButtonClass,
} from '../mechanicActionStyles';

interface MechanicRowProps {
  readonly mechanic: MechanicListItem;
  readonly highlightQuery: string;
  readonly canRemove: boolean;
  readonly onPromote: (mechanic: MechanicListItem) => void;
  readonly onResetPassword: (mechanic: MechanicListItem) => void;
  readonly onDelete: (mechanic: MechanicListItem) => void;
}

/** One roster row: avatar, highlighted name and email, an admin badge, and the promote, reset-password and delete actions. */
export function MechanicRow({ mechanic, highlightQuery, canRemove, onPromote, onResetPassword, onDelete }: MechanicRowProps) {
  const { t } = useTranslation();
  const displayName = buildMechanicDisplayName(mechanic);

  return (
    <div
      data-testid={`mechanic-row-${String(mechanic.personId)}`}
      className={`relative flex min-w-0 items-start gap-3 px-4 py-3 max-[400px]:flex-wrap max-[400px]:gap-y-2 ${rowHoverMotionClass} hover:-translate-y-px sm:items-center ${compactInputSurfaceClass}`}
    >
      <MechanicAvatar
        mechanicId={mechanic.personId}
        fullName={displayName}
        hasProfilePicture={Boolean(mechanic.hasProfilePicture)}
        sizeClassName="h-9 w-9 text-xs"
      />

      <div className="min-w-0 flex-1">
        <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
          <p className={compactListPrimaryWrapTextClass}>
            <HighlightedText text={displayName} query={highlightQuery} />
          </p>
          {mechanic.isAdmin && (
            <StatusPillBadge
              testId="mechanic-admin-badge"
              colorClassName={toneBadgeClasses.info}
              label={t('admin.adminBadge')}
              className="shrink-0"
            />
          )}
        </div>
        <p className={compactListSecondaryTextClass} title={mechanic.email}>
          <HighlightedText text={mechanic.email} query={highlightQuery} />
        </p>
      </div>

      <div className="ml-auto flex shrink-0 items-center gap-1.5 self-start max-[400px]:basis-full max-[400px]:justify-end">
        {!mechanic.isAdmin && (
          <>
            <button
              type="button"
              onClick={() => {
                onPromote(mechanic);
              }}
              title={t('admin.promoteMechanic')}
              aria-label={t('admin.promoteMechanic')}
              className={mechanicAccentIconButtonClass}
            >
              <ShieldPlus className={defaultIconClass} aria-hidden="true" />
            </button>

            <button
              type="button"
              onClick={() => {
                onResetPassword(mechanic);
              }}
              title={t('admin.resetPassword')}
              aria-label={t('admin.resetPassword')}
              className={mechanicWarningIconButtonClass}
            >
              <KeyRound className={defaultIconClass} aria-hidden="true" />
            </button>
          </>
        )}

        {canRemove && (
          <button
            type="button"
            onClick={() => {
              onDelete(mechanic);
            }}
            title={t('admin.deleteMechanic')}
            aria-label={t('admin.deleteMechanic')}
            className={mechanicDangerIconButtonClass}
          >
            <Trash2 className={defaultIconClass} aria-hidden="true" />
          </button>
        )}
      </div>
    </div>
  );
}
