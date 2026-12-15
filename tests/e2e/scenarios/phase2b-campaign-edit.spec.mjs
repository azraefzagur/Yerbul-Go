import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('owner campaign edit, customer detail navigation and stale favorite handling', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const owner=await login(contexts.businessA,fixture.businessA);
    const customer=await login(contexts.customerA,fixture.customerA);
    await owner.goto(base+'/business-campaigns');
    const list=owner.getByRole('button',{name:'Tümünü Gör'}).first();
    await list.click();
    const row=owner.locator('.campaign-list-modal h4').filter({hasText:'Phase2B Active'}).locator('xpath=../../..');
    await row.locator('button[title="Düzenle"]').click();
    const form=owner.locator('#campaignForm');
    await form.locator('[name=description]').fill('Güncellenmiş müşteri açıklaması');
    const update=owner.waitForResponse(r=>/\/api\/campaigns\/\d+$/.test(r.url())&&r.request().method()==='PUT');
    await form.locator('[type=submit]').click();
    assert.equal((await update).status(),200);
    const active=(await customer.evaluate(async()=>await (await fetch('/api/campaigns')).json())).find(c=>c.title==='Phase2B Active');
    assert.equal(active.description,'Güncellenmiş müşteri açıklaması');
    assert.ok((await sql(`SELECT Description FROM dbo.Campaigns WHERE Id=${active.id}`)).includes('Güncellenmiş'));
    await customer.goto(base+'/campaigns');
    await customer.locator(`[data-campaign-id="${active.id}"]`).click();
    await customer.locator('.campaign-modal-backdrop').getByText('Güncellenmiş müşteri açıklaması').waitFor();
    await customer.locator('.campaign-modal-backdrop .outline-button').filter({hasText:'İşletmeye Git'}).click();
    await customer.waitForURL(new RegExp(`business-detail\\?id=${fixture.businessA.id}`));
    await customer.locator('.business-detail-menu').getByText('Latte').waitFor();
    await screenshot(customer,'phase2b-campaign-business-navigation');
    const saved=(await customer.evaluate(async()=>await (await fetch('/api/auth/me/favorites/campaigns')).json()));
    assert.ok(saved.some(c=>c.id===active.id));
    await sql(`UPDATE dbo.Campaigns SET Status='draft',IsActive=0 WHERE Id=${active.id}`);
    assert.ok(!(await customer.evaluate(async()=>await (await fetch('/api/auth/me/favorites/campaigns')).json())).some(c=>c.id===active.id));
    assert.ok(!(await customer.evaluate(async()=>await (await fetch('/api/campaigns')).json())).some(c=>c.id===active.id));
    await sql(`UPDATE dbo.Campaigns SET Status='published',IsActive=1 WHERE Id=${active.id}`);
    log.activeId=active.id;
    log.owner=await owner.evaluate(async()=>await (await fetch('/api/campaigns/my')).json());
  } finally { await evidence('phase2b-campaign-edit',log); await browser.close(); }
});
