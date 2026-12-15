import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('deleted saved campaign disappears from customer profile without a broken card', async () => {
  const {browser,contexts}=await launchContexts();
  const log={},errors=[];
  try {
    const owner=await login(contexts.businessA,fixture.businessA);
    const customer=await login(contexts.customerA,fixture.customerA);
    customer.on('pageerror',e=>errors.push(e.message));
    await owner.goto(base+'/business-campaigns');
    await owner.getByRole('button',{name:/Yeni Kampanya/}).first().click();
    const form=owner.locator('#campaignForm');
    const today=new Intl.DateTimeFormat('en-CA',{timeZone:'Europe/Istanbul',year:'numeric',month:'2-digit',day:'2-digit'}).format(new Date());
    await form.locator('[name=title]').fill('Phase2B Saved Delete');
    await form.locator('[name=startDate]').fill(today);
    await form.locator('[name=endDate]').fill(today);
    await form.locator('[name=isActive]').setChecked(true);
    const creation=owner.waitForResponse(r=>r.url().endsWith('/api/campaigns')&&r.request().method()==='POST');
    await form.locator('[type=submit]').click();
    assert.equal((await creation).status(),200);
    const campaign=(await owner.evaluate(async()=>await (await fetch('/api/campaigns/my')).json())).find(c=>c.title==='Phase2B Saved Delete');
    assert.ok(campaign);
    await customer.goto(base+'/campaigns');
    const save=customer.waitForResponse(r=>r.url().endsWith('/api/auth/me/favorites/campaigns')&&r.request().method()==='POST');
    await customer.locator(`[data-save-campaign-id="${campaign.id}"]`).click();
    assert.equal((await save).status(),200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE CampaignId=${campaign.id}`)),1);
    await owner.reload();
    await owner.getByRole('button',{name:'Tümünü Gör'}).first().click();
    const row=owner.locator('.campaign-list-modal h4').filter({hasText:'Phase2B Saved Delete'}).locator('xpath=../../..');
    await row.locator('button[title="Sil"]').click();
    const deletion=owner.waitForResponse(r=>r.url().endsWith(`/api/campaigns/${campaign.id}`)&&r.request().method()==='DELETE');
    await owner.locator('.modal-overlay').last().getByRole('button',{name:'Sil'}).click();
    assert.equal((await deletion).status(),200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE CampaignId=${campaign.id}`)),0);
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim Kampanyalar'}).click();
    await customer.locator('#profile-saved-campaigns .saved-campaign-card').first().waitFor();
    assert.equal(await customer.locator('#profile-saved-campaigns').getByText('Phase2B Saved Delete').count(),0);
    assert.equal(errors.length,0);
    await screenshot(customer,'phase2b-deleted-favorite-profile');
    log.deletedId=campaign.id;
  } finally {await evidence('phase2b-campaign-deleted-favorite',{...log,errors});await browser.close();}
});
