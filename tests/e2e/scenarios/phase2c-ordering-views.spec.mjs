import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('menu ordering persists across owner and customer views', async () => {
  const {browser, contexts} = await launchContexts();
  const log = {};
  try {
    const owner = await login(contexts.businessA, fixture.businessA);
    await owner.goto(base + '/menu');
    await owner.locator('.menu-category-card').first().waitFor();
    const before = await owner.evaluate(async () => await (await fetch('/api/menu/categories')).json());
    assert.ok(before.length >= 2);
    const response = owner.waitForResponse(r => r.url().endsWith('/api/menu/categories/order') && r.request().method() === 'PUT');
    await owner.locator(`[data-menu-category-id="${before[0].id}"] button[title="Aşağı taşı"]`).click();
    assert.equal((await response).status(), 200);
    const ordered = await owner.evaluate(async () => await (await fetch('/api/menu/categories')).json());
    assert.equal(ordered[0].id, before[1].id);
    assert.equal(ordered[1].id, before[0].id);
    const sqlOrder = await sql(`SELECT STRING_AGG(CONVERT(varchar(20), Id), ',') WITHIN GROUP (ORDER BY SortOrder) FROM MenuCategories WHERE BusinessId=${fixture.businessA.id}`);
    assert.equal(sqlOrder, ordered.map(c => c.id).join(','));
    const crossOwner = await owner.evaluate(async ids => await (await fetch('/api/menu/categories/order', {
      method: 'PUT', headers: {'Content-Type':'application/json'}, body: JSON.stringify({categoryIds: ids})
    })).status, [ordered[0].id, ordered[0].id]);
    assert.equal(crossOwner, 400);
    await owner.reload();
    await owner.locator('.menu-category-card').first().waitFor();
    assert.equal(Number(await owner.locator('.menu-category-card').first().getAttribute('data-menu-category-id')), ordered[0].id);
    await owner.locator('#logoutBtn').click();
    await owner.waitForURL(base + '/');
    const signedInAgain = await login(contexts.businessA,fixture.businessA);
    await signedInAgain.goto(base + '/menu');
    await signedInAgain.locator('.menu-category-card').first().waitFor();
    assert.equal(Number(await signedInAgain.locator('.menu-category-card').first().getAttribute('data-menu-category-id')),ordered[0].id);
    const otherOwner = await login(contexts.businessB,fixture.businessB);
    const foreignStatus = await otherOwner.evaluate(async ids => (await fetch('/api/menu/categories/order', {
      method:'PUT',headers:{'Content-Type':'application/json','X-Requested-With':'XMLHttpRequest'},
      body:JSON.stringify({categoryIds:ids})
    })).status,ordered.map(c=>c.id));
    assert.equal(foreignStatus,400);
    await signedInAgain.locator(`[data-menu-category-id="${ordered[1].id}"]`).dragTo(
      signedInAgain.locator(`[data-menu-category-id="${ordered[0].id}"]`));
    await signedInAgain.waitForFunction(id =>
      Number(document.querySelector('.menu-category-card')?.dataset.menuCategoryId) === id, ordered[1].id);
    await signedInAgain.locator(`[data-menu-category-id="${ordered[0].id}"] button[title="Yukarı taşı"]`).click();
    await signedInAgain.waitForFunction(id =>
      Number(document.querySelector('.menu-category-card')?.dataset.menuCategoryId) === id, ordered[0].id);
    for (const [language, expected] of [['en','Move up'],['ar','نقل لأعلى'],['tr','Yukarı taşı']]) {
      const label = await signedInAgain.evaluate(async language => {
        await window.yerbulI18n.setLanguage(language);
        renderMenuCategories();
        return document.querySelectorAll('.menu-category-card button[title]')[2]?.getAttribute('title');
      }, language);
      assert.equal(label, expected);
    }
    const customer = await login(contexts.customerA, fixture.customerA);
    await customer.goto(base + `/business-detail?id=${fixture.businessA.id}`);
    const publicMenu = await customer.evaluate(async id => await (await fetch(`/api/businesses/${id}/menu`)).json(), fixture.businessA.id);
    const publicIds = (publicMenu.categories ?? publicMenu.Categories ?? []).map(c => c.id ?? c.Id);
    assert.deepEqual(publicIds, ordered.map(c => c.id));
    await customer.locator('.business-detail-menu h3').first().waitFor();
    assert.deepEqual(await customer.locator('.business-detail-menu h3').allInnerTexts(), ordered.map(c => c.name));
    await screenshot(signedInAgain, 'phase2c-menu-ordered');
    await screenshot(customer, 'phase2c-menu-public');
    log.order = publicIds;
  } finally { await evidence('phase2c-ordering', log); await browser.close(); }
});

test('business detail views are persisted and deduplicated without counting owner', async () => {
  const {browser, contexts} = await launchContexts();
  const log = {};
  try {
    const id = fixture.businessA.id;
    const before = Number(await sql(`SELECT COUNT(*) FROM BusinessViews WHERE BusinessId=${id}`));
    const recentCustomer = Number(await sql(`SELECT COUNT(*) FROM BusinessViews WHERE BusinessId=${id} AND ViewerId=(SELECT Id FROM Users WHERE Email=N'${fixture.customerA.email}') AND ViewedAt>DATEADD(MINUTE,-30,SYSUTCDATETIME())`));
    const customer = await login(contexts.customerA, fixture.customerA);
    let viewed = customer.waitForResponse(r => r.url().endsWith(`/api/businesses/${id}/view`));
    await customer.goto(base + `/business-detail?id=${id}`);
    await customer.locator('.business-detail-page').waitFor();
    const customerFirst = await (await viewed).json();
    assert.equal(customerFirst.recorded, recentCustomer === 0);
    viewed = customer.waitForResponse(r => r.url().endsWith(`/api/businesses/${id}/view`));
    await customer.reload();
    await customer.locator('.business-detail-page').waitFor();
    assert.equal((await (await viewed).json()).recorded, false);
    const anonymous = await contexts.anonymous.newPage();
    viewed = anonymous.waitForResponse(r => r.url().endsWith(`/api/businesses/${id}/view`));
    await anonymous.goto(base + `/business-detail?id=${id}`);
    await anonymous.locator('.business-detail-page').waitFor();
    assert.equal((await (await viewed).json()).recorded, true);
    viewed = anonymous.waitForResponse(r => r.url().endsWith(`/api/businesses/${id}/view`));
    await anonymous.reload();
    await anonymous.locator('.business-detail-page').waitFor();
    assert.equal((await (await viewed).json()).recorded, false);
    const owner = await login(contexts.businessA, fixture.businessA);
    viewed = owner.waitForResponse(r => r.url().endsWith(`/api/businesses/${id}/view`));
    await owner.goto(base + `/business-detail?id=${id}`);
    await owner.locator('.business-detail-page').waitFor();
    assert.equal((await (await viewed).json()).recorded, false);
    await owner.goto(base + '/');
    const expected = before + (recentCustomer === 0 ? 1 : 0) + 1;
    await owner.locator('#dashboard-profile-views').getByText(String(expected)).waitFor();
    const after = Number(await sql(`SELECT COUNT(*) FROM BusinessViews WHERE BusinessId=${id}`));
    assert.equal(after, expected);
    const stats = await owner.evaluate(async () => await (await fetch('/api/businesses/me/view-stats')).json());
    assert.equal(stats.totalViews, after);
    const otherOwner = await login(contexts.businessB,fixture.businessB);
    const otherStats = await otherOwner.evaluate(async () => await (await fetch('/api/businesses/me/view-stats')).json());
    assert.equal(otherStats.totalViews,Number(await sql(`SELECT COUNT(*) FROM BusinessViews WHERE BusinessId=${fixture.businessB.id}`)));
    await screenshot(owner, 'phase2c-profile-view-stats');
    log.before = before; log.after = after; log.stats = stats;
  } finally { await evidence('phase2c-profile-views', log); await browser.close(); }
});
