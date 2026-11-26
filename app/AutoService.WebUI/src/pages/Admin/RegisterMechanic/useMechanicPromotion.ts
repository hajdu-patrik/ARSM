/** Admin promotion flow of the mechanic roster: the chosen mechanic, the request and its toasts. */
import { useCallback, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';
import { queryKeys } from '../../../services/cache/queryKeys';
import { readErrorCode } from '../../../services/http/error-code';
import { adminService, type MechanicListItem } from '../../../services/admin/admin.service';
import { useAuthQueryScope } from '../../../services/queries/useAuthQueryScope';

interface UseMechanicPromotionParams {
  readonly showErrorToast: (messageKey: string, messageValues?: Record<string, string | number>) => string;
  readonly showSuccessToast: (messageKey: string, messageValues?: Record<string, string | number>) => string;
}

/** True for the code-less 403 the API answers when the mechanic is already an administrator. */
function isAlreadyAdmin(error: unknown): boolean {
  return isAxiosError(error) && error.response?.status === 403 && readErrorCode(error) === undefined;
}

/** True for the 404 the API answers when the mechanic no longer exists. */
function isNotFound(error: unknown): boolean {
  return isAxiosError(error) && error.response?.status === 404;
}

/** True when the mechanic is gone (404) or already an admin, so the roster row is stale. */
function isStaleRoster(error: unknown): boolean {
  return isAlreadyAdmin(error) || isNotFound(error);
}

/** Maps a failed promotion to its message: already admin, gone, else a plain failure. */
function getPromoteErrorKey(error: unknown): string {
  if (isAlreadyAdmin(error)) {
    return 'admin.promoteForbidden';
  }

  return isNotFound(error) ? 'admin.promoteNotFound' : 'admin.promoteFailed';
}

/** Owns the promotion dialog state and the promote mutation, with its success and error toasts. */
export function useMechanicPromotion({ showErrorToast, showSuccessToast }: UseMechanicPromotionParams) {
  const queryClient = useQueryClient();
  const scope = useAuthQueryScope();
  const [promoteTarget, setPromoteTarget] = useState<MechanicListItem | null>(null);

  const invalidateRoster = useCallback(() => {
    if (scope !== null) {
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.mechanics(scope) });
    }
  }, [queryClient, scope]);

  const { mutate: promote, isPending: isPromoting } = useMutation({
    mutationFn: (target: MechanicListItem) => adminService.promoteMechanic(target.personId),
    onSuccess: (_result, target) => {
      invalidateRoster();
      showSuccessToast('admin.promoteSuccess', { email: target.email });
      setPromoteTarget(null);
    },
    onError: (error) => {
      // The mechanic is gone or already an admin: refresh the roster and drop the dialog.
      if (isStaleRoster(error)) {
        invalidateRoster();
        setPromoteTarget(null);
      }

      showErrorToast(getPromoteErrorKey(error));
    },
  });

  const openPromotion = useCallback((mechanic: MechanicListItem) => {
    setPromoteTarget(mechanic);
  }, []);

  const closePromotion = useCallback(() => {
    if (!isPromoting) {
      setPromoteTarget(null);
    }
  }, [isPromoting]);

  const confirmPromotion = useCallback(() => {
    if (promoteTarget !== null) {
      promote(promoteTarget);
    }
  }, [promote, promoteTarget]);

  return { promoteTarget, isPromoting, openPromotion, closePromotion, confirmPromotion };
}
