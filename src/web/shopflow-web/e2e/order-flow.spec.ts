import { expect, test, type Page } from '@playwright/test';

test('registers, checks out, and observes a completed payment', async ({ page }) => {
  await registerAndBuy(page, 'Ceramic Pour-over Set');
  await expect(page.getByText('All set. Your order is confirmed.')).toBeVisible({
    timeout: 30_000,
  });
  await expect(page.getByText('Completed', { exact: true })).toBeVisible();
});

test('shows a declined simulated payment as a failed order', async ({ page }) => {
  await registerAndBuy(page, 'Studio Headphones');
  await expect(page.getByText('We couldn’t complete that order.')).toBeVisible({
    timeout: 30_000,
  });
  await expect(page.getByText('Failed', { exact: true })).toBeVisible();
});

async function registerAndBuy(page: Page, productName: string): Promise<void> {
  const unique = `${Date.now()}-${Math.random().toString(16).slice(2)}`;
  await page.goto('/auth/register');
  await page.getByLabel('Your name').fill('ShopFlow E2E');
  await page.getByLabel('Email address').fill(`e2e-${unique}@example.test`);
  await page.getByLabel('Password').fill('ShopflowE2E!2026');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page).toHaveURL(/\/products$/);

  const product = page.locator('.product-card').filter({ hasText: productName });
  await expect(product).toBeVisible();
  await product.getByRole('button', { name: 'Add to bag' }).click();
  await page.getByRole('link', { name: 'Shopping bag' }).click();
  await page.getByRole('link', { name: 'Continue to checkout' }).click();
  await page.getByLabel('Full name').fill('ShopFlow E2E');
  await page.getByLabel('Street address').fill('100 Main Street');
  await page.getByLabel('City').fill('Seattle');
  await page.getByLabel('State / region').fill('WA');
  await page.getByLabel('Postal code').fill('98101');
  await page.getByLabel('Country').fill('US');
  await page.getByRole('button', { name: 'Place order' }).click();
  await expect(page).toHaveURL(/\/orders\/[0-9a-f-]+$/i);
  await expect(page.getByRole('heading', { name: 'Order placed.' })).toBeVisible();
}
