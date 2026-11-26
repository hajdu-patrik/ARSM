/** Admin promotion on the roster: the action sits on non-admin rows only, admin rows carry a badge, confirming
 * promotes the row, and a cancel, a 403, a 404 and a failure each end the way the user is told. */
import { expect, test, type Page } from '@playwright/test';
import { AdminPage } from './pages/admin.page';
import { MOCK_MECHANIC_IDS, type MockApiState } from './support/test-data';
import { errorToastMessage, toastMessage } from './support/toast';

const PETER_EMAIL = 'peter.nagy@example.com';
const PETER_PROMOTE_ROUTE = `POST /api/admin/mechanics/${String(MOCK_MECHANIC_IDS.peter)}/promote`;
const NON_ADMIN_IDS = [MOCK_MECHANIC_IDS.gabor, MOCK_MECHANIC_IDS.peter, MOCK_MECHANIC_IDS.mate] as const;

/** Collects the promote POST URLs the page sends. */
function recordPromoteRequests(page: Page): string[] {
  const urls: string[] = [];
  page.on('request', (request) => {
    if (request.method() === 'POST' && request.url().endsWith('/promote')) {
      urls.push(request.url());
    }
  });
  return urls;
}

/** Removes Peter from the mock roster, as if another admin deleted him while the dialog was open. */
function removePeter(state: MockApiState): void {
  const index = state.mechanics.findIndex((mechanic) => mechanic.personId === MOCK_MECHANIC_IDS.peter);
  if (index < 0) {
    throw new Error('Peter is part of the fixture roster.');
  }
  state.mechanics.splice(index, 1);
}

test.describe('Admin promotion', () => {
  test('is offered on every non-admin row only, and admin rows show the badge', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page);

    await expect(adminPage.rosterRow(MOCK_MECHANIC_IDS.admin)).toBeVisible();
    await expect(adminPage.promoteButton(MOCK_MECHANIC_IDS.admin)).toHaveCount(0);
    await expect(adminPage.adminBadge(MOCK_MECHANIC_IDS.admin)).toBeVisible();
    for (const personId of NON_ADMIN_IDS) {
      await expect(adminPage.promoteButton(personId)).toBeVisible();
      await expect(adminPage.adminBadge(personId)).toHaveCount(0);
    }
  });

  test('confirming promotes: success toast, the badge appears and the row actions are gone', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page);
    const row = adminPage.rosterRow(MOCK_MECHANIC_IDS.peter);
    const dialog = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);
    await expect(dialog).toContainText(PETER_EMAIL);

    const request = page.waitForRequest((candidate) => candidate.method() === 'POST'
      && candidate.url().endsWith(`/api/admin/mechanics/${String(MOCK_MECHANIC_IDS.peter)}/promote`));
    await adminPage.promoteConfirm().click();
    await request;

    await expect(toastMessage(page, `${PETER_EMAIL} promoted to administrator.`)).toBeVisible();
    await expect(dialog).toHaveCount(0);
    await expect(adminPage.adminBadge(MOCK_MECHANIC_IDS.peter)).toBeVisible();
    await expect(adminPage.promoteButton(MOCK_MECHANIC_IDS.peter)).toHaveCount(0);
    await expect(row.getByRole('button', { name: 'Reset password' })).toHaveCount(0);
    await expect(row.getByRole('button', { name: 'Delete mechanic' })).toHaveCount(0);
    await expect(adminPage.promoteButton(MOCK_MECHANIC_IDS.gabor)).toBeVisible();
  });

  test('Cancel and Escape close the dialog without a request', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page);
    const requests = recordPromoteRequests(page);

    const dialog = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);
    await dialog.getByRole('button', { name: 'Cancel' }).click();
    await expect(dialog).toHaveCount(0);

    const reopened = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);
    await page.keyboard.press('Escape');
    await expect(reopened).toHaveCount(0);

    expect(requests).toEqual([]);
    await expect(adminPage.adminBadge(MOCK_MECHANIC_IDS.peter)).toHaveCount(0);
    await expect(adminPage.promoteButton(MOCK_MECHANIC_IDS.peter)).toBeVisible();
  });

  test('a 403 toasts that the mechanic is already an administrator', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page, {
      prepare: (state) => {
        state.routeFailures.set(PETER_PROMOTE_ROUTE, { status: 403, body: {} });
      },
    });
    const dialog = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);

    await adminPage.promoteConfirm().click();

    await expect(errorToastMessage(page, 'This mechanic is already an administrator.')).toBeVisible();
    await expect(dialog).toHaveCount(0);
  });

  test('a 404 closes the dialog, toasts the failure and drops the row on the refreshed roster', async ({ page }) => {
    const { adminPage, state } = await AdminPage.open(page);
    const row = adminPage.rosterRow(MOCK_MECHANIC_IDS.peter);
    const dialog = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);
    removePeter(state);

    await adminPage.promoteConfirm().click();

    await expect(errorToastMessage(page, 'This mechanic no longer exists or has no account.')).toBeVisible();
    await expect(dialog).toHaveCount(0);
    await expect(row).toHaveCount(0);
    await expect(adminPage.rosterRow(MOCK_MECHANIC_IDS.gabor)).toBeVisible();
  });

  test('any other failure toasts a plain failure and keeps the dialog open', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page, {
      prepare: (state) => {
        state.routeFailures.set(PETER_PROMOTE_ROUTE, { status: 500, body: {} });
      },
    });
    const dialog = await adminPage.openPromotion(MOCK_MECHANIC_IDS.peter);

    await adminPage.promoteConfirm().click();

    await expect(errorToastMessage(page, 'Failed to promote the mechanic.')).toBeVisible();
    await expect(dialog).toBeVisible();
    await expect(adminPage.adminBadge(MOCK_MECHANIC_IDS.peter)).toHaveCount(0);
  });
});
