import { focusVisibleOutlineClass, iconButtonMicroInteractionClass, iconDangerToneClass, iconWarningToneClass } from '../../../utils/formStyles';

/** 44px (touch-size) bordered icon button core for the roster card corner; the tone colors come from the shared icon button tones. */
const mechanicIconButtonBaseClass = `inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-lg border ${focusVisibleOutlineClass} disabled:cursor-not-allowed disabled:opacity-60 disabled:border-ui-border disabled:bg-ui-toggle disabled:text-ui-muted disabled:hover:bg-ui-toggle disabled:hover:text-ui-muted ${iconButtonMicroInteractionClass}`;

/** Accent tone for the promote action, which sits outside the fixed info/warning/danger semantics. */
const mechanicAccentToneClass = 'border-arsm-accent-border bg-arsm-accent-wash text-arsm-accent-vivid hover:bg-arsm-accent-tint hover:text-arsm-accent-deep dark:border-arsm-accent-dark/60 dark:bg-arsm-accent-dark/15 dark:text-arsm-accent dark:hover:bg-arsm-accent-dark/35 dark:hover:text-arsm-accent-dark-hover';

export const mechanicAccentIconButtonClass = `${mechanicIconButtonBaseClass} ${mechanicAccentToneClass}`;
export const mechanicWarningIconButtonClass = `${mechanicIconButtonBaseClass} ${iconWarningToneClass}`;
export const mechanicDangerIconButtonClass = `${mechanicIconButtonBaseClass} ${iconDangerToneClass}`;
