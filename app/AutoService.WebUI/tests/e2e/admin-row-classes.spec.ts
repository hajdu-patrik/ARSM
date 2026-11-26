/** The roster row keeps the narrow-screen row gap and the hover transition: both utilities must be applied. */
import { expect, test } from '@playwright/test';
import { AdminPage } from './pages/admin.page';
import { MOCK_MECHANIC_IDS } from './support/test-data';

const NARROW_WIDTH = 360;

test.describe('Admin roster row styling', () => {
  test.use({ viewport: { width: NARROW_WIDTH, height: 900 } });

  test('applies the narrow-screen row gap and the row hover transition', async ({ page }) => {
    const { adminPage } = await AdminPage.open(page);
    const row = adminPage.rosterRow(MOCK_MECHANIC_IDS.peter);

    await expect(row).toHaveCSS('row-gap', '8px');
    await expect(row).toHaveCSS('transition-property', 'background-color, border-color, color, transform');
  });
});
