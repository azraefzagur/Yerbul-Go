import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, results, launchContexts, login, sql, screenshot, evidence, coloredPng } from '../helpers/phase2b.mjs';
import { resolve } from 'node:path';
import { stat } from 'node:fs/promises';

test('menu categories and products from dashboard to SQL and customer detail', async () => {
  const { browser, contexts } = await launchContexts();
  const log = {};
  try {
    const owner = await login(contexts.businessA, fixture.businessA);
    await owner.goto(base + '/menu');
    await owner.locator('#menuCategoriesContainer').waitFor();
    for (const name of ['Coffee','Desserts','Cold Drinks']) {
      await owner.getByRole('button', { name: /Kategori Ekle|İlk Kategorini/ }).first().click();
      await owner.locator('#catName').fill(name);
      const response = owner.waitForResponse(r => r.url().endsWith('/api/menu/categories') && r.request().method() === 'POST');
      await owner.getByRole('button', { name: 'Kategoriyi Kaydet' }).click();
      assert.equal((await response).status(), 200);
      await owner.locator('.menu-category-card').filter({ hasText: name }).waitFor();
    }
    const categories = await owner.evaluate(async () => (await (await fetch('/api/menu/categories')).json()));
    assert.equal(categories.length, 3);
    log.categories = categories;
    const image = await coloredPng(browser, '#aa55cc');
    const items = [
      { name: 'Latte', price: 120, category: 'Coffee', description: 'Sütlü kahve' },
      { name: 'Americano', price: 100, category: 'Coffee', description: 'Yoğun kahve' },
      { name: 'Cheesecake', price: 180, category: 'Desserts', description: 'Çilekli cheesecake' },
      { name: 'Lemonade', price: 90, category: 'Cold Drinks', description: 'Taze limonata' }
    ];
    for (const item of items) {
      await owner.locator('.menu-action-item').click();
      await owner.locator('#itemName').fill(item.name);
      await owner.locator('#itemCatId').selectOption(String(categories.find(c => c.name === item.category).id));
      await owner.locator('#itemPrice').fill(String(item.price));
      await owner.locator('#itemDesc').fill(item.description);
      await owner.locator('#itemImage').setInputFiles({ name: item.name + '.png', mimeType: 'image/png', buffer: image });
      const response = owner.waitForResponse(r => r.url().endsWith('/api/menu/items') && r.request().method() === 'POST');
      await owner.getByRole('button', { name: 'Ürünü Kaydet' }).click();
      assert.equal((await response).status(), 200);
      await owner.locator('#itemName').waitFor({ state: 'detached' });
    }
    await owner.reload();
    await owner.locator('#menuRecentItemsContainer').getByText('Lemonade').waitFor();
    await screenshot(owner, 'phase2b-menu-dashboard');
    const dbRows = await sql(`SELECT mc.Name,mi.Name,CONVERT(VARCHAR(30),mi.Price),mi.Description,mi.ImageUrl FROM dbo.MenuItems mi JOIN dbo.MenuCategories mc ON mc.Id=mi.CategoryId WHERE mi.BusinessId=${fixture.businessA.id} ORDER BY mi.Id`);
    log.dbRows = dbRows;
    for (const item of items) assert.ok(dbRows.includes(item.name) && dbRows.includes(item.description));
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuItems WHERE BusinessId=${fixture.businessB.id}`)), 0);
    const customer = await contexts.customerA.newPage();
    await customer.goto(base + `/business-detail?id=${fixture.businessA.id}`);
    await customer.locator('.business-detail-menu').getByText('Latte').waitFor();
    for (const item of items) assert.ok((await customer.locator('.business-detail-menu').innerText()).includes(item.name));
    await screenshot(customer, 'phase2b-menu-customer-before');
    log.publicMenu = await customer.evaluate(async id => (await (await fetch(`/api/businesses/${id}/menu`)).json()), fixture.businessA.id);
    assert.equal(log.publicMenu.categories.length, 3);
    assert.equal(log.publicMenu.categories.flatMap(c => c.items).length, 4);
    assert.ok(await customer.locator('.business-detail-menu img').count() >= 1, 'customer menu should display product images');
    await customer.waitForFunction(() => [...document.querySelectorAll('.business-detail-menu img')].every(img => img.complete && img.naturalWidth > 0 && img.naturalHeight > 0));

    await owner.locator('.menu-category-card').filter({ hasText: 'Coffee' }).click();
    await owner.locator('.menu-item-card').filter({ hasText: 'Latte' }).first().click();
    await owner.locator('#itemPrice').fill('150');
    const update = owner.waitForResponse(r => /\/api\/menu\/items\/\d+$/.test(r.url()) && r.request().method() === 'PUT');
    await owner.getByRole('button', { name: 'Değişiklikleri Kaydet' }).click();
    assert.equal((await update).status(), 200);
    assert.equal(Number(await sql(`SELECT Price FROM dbo.MenuItems WHERE BusinessId=${fixture.businessA.id} AND Name=N'Latte'`)), 150);
    await customer.reload();
    await customer.locator('.business-detail-menu').getByText('Latte').waitFor();
    assert.match(await customer.locator('.business-detail-menu').innerText(), /Latte[\s\S]*150/);
    await screenshot(customer, 'phase2b-menu-customer-after-price');

    await owner.locator('.menu-category-card').filter({ hasText: 'Desserts' }).click();
    await owner.locator('.menu-item-card').filter({ hasText: 'Cheesecake' }).first().click();
    owner.once('dialog', dialog => dialog.accept());
    const deletion = owner.waitForResponse(r => /\/api\/menu\/items\/\d+$/.test(r.url()) && r.request().method() === 'DELETE');
    await owner.getByRole('button', { name: 'Sil' }).click();
    assert.equal((await deletion).status(), 200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuItems WHERE BusinessId=${fixture.businessA.id} AND Name=N'Cheesecake'`)), 0);
    await customer.reload();
    await customer.locator('.business-detail-menu').waitFor();
    assert.ok(!(await customer.locator('.business-detail-menu').innerText()).includes('Cheesecake'));
    log.finalMenu = await customer.evaluate(async id => (await (await fetch(`/api/businesses/${id}/menu`)).json()), fixture.businessA.id);
  } finally { await evidence('phase2b-menu', log); await browser.close(); }
});
