import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('saved campaign profile opens detail, business and map and removes favorite', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const customer=await login(contexts.customerA,fixture.customerA);
    const active=(await customer.evaluate(async()=>await (await fetch('/api/campaigns')).json())).find(c=>c.title==='Phase2B Active');
    assert.ok(active);
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim Kampanyalar'}).click();
    const card=customer.locator('#profile-saved-campaigns .saved-campaign-card');
    await card.getByText('Phase2B Active').waitFor();
    await screenshot(customer,'phase2b-profile-saved-campaign');
    await card.locator(`[data-campaign-id="${active.id}"]`).click();
    await customer.locator('.campaign-modal-backdrop').getByText('Phase2B Active').waitFor();
    await customer.locator('.campaign-modal-backdrop .outline-button').filter({hasText:'İşletmeye Git'}).click();
    await customer.waitForURL(new RegExp(`business-detail\\?id=${fixture.businessA.id}`));
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim Kampanyalar'}).click();
    await customer.locator('#profile-saved-campaigns .saved-campaign-card').waitFor();
    await customer.locator(`#profile-saved-campaigns [data-campaign-id="${active.id}"]`).click();
    await customer.locator('.campaign-modal-backdrop .primary-button').click();
    await customer.waitForURL(base+'/');
    await customer.waitForFunction(id=>String(window.yerbulMapState?.selectedBusinessId)===String(id),fixture.businessA.id);
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim Kampanyalar'}).click();
    await customer.locator('#profile-saved-campaigns .saved-campaign-card').waitFor();
    const deletion=customer.waitForResponse(r=>r.url().endsWith(`/api/auth/me/favorites/campaigns/${active.id}`)&&r.request().method()==='DELETE');
    await customer.locator(`#profile-saved-campaigns [data-save-campaign-id="${active.id}"]`).click();
    assert.equal((await deletion).status(),200);
    await customer.locator('#profile-saved-campaigns .empty-state').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE CampaignId=${active.id}`)),0);
    await screenshot(customer,'phase2b-profile-campaign-empty');
    await customer.goto(base+'/campaigns');
    const save=customer.waitForResponse(r=>r.url().endsWith('/api/auth/me/favorites/campaigns')&&r.request().method()==='POST');
    await customer.locator(`[data-save-campaign-id="${active.id}"]`).first().click();
    assert.equal((await save).status(),200);
    log.activeId=active.id;
  } finally {await evidence('phase2b-profile-campaign',log);await browser.close();}
});
