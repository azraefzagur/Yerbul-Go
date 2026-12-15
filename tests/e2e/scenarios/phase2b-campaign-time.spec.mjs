import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('short campaign time window and owner deletion use Turkey clock', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const owner=await login(contexts.businessA,fixture.businessA);
    const customer=await login(contexts.customerA,fixture.customerA);
    await owner.goto(base+'/business-campaigns');
    await owner.getByRole('button',{name:/Yeni Kampanya/}).first().click();
    const form=owner.locator('#campaignForm');
    const today=new Intl.DateTimeFormat('en-CA',{timeZone:'Europe/Istanbul',year:'numeric',month:'2-digit',day:'2-digit'}).format(new Date());
    await form.locator('[name=title]').fill('Phase2B Short');
    await form.locator('[name=startDate]').fill(today);
    await form.locator('[name=endDate]').fill(today);
    await form.locator('[name=isActive]').setChecked(true);
    const creation=owner.waitForResponse(r=>r.url().endsWith('/api/campaigns')&&r.request().method()==='POST');
    await form.locator('[type=submit]').click();
    assert.equal((await creation).status(),200);
    const own=await owner.evaluate(async()=>await (await fetch('/api/campaigns/my')).json());
    const id=own.find(c=>c.title==='Phase2B Short').id;
    await sql(`UPDATE dbo.Campaigns SET StartTime=CONVERT(varchar(5),DATEADD(minute,-5,SYSDATETIMEOFFSET() AT TIME ZONE 'Turkey Standard Time'),108),EndTime=CONVERT(varchar(5),DATEADD(minute,5,SYSDATETIMEOFFSET() AT TIME ZONE 'Turkey Standard Time'),108) WHERE Id=${id}`);
    log.active=(await customer.evaluate(async()=>await (await fetch('/api/campaigns')).json())).some(c=>c.id===id);
    assert.equal(log.active,true);
    await sql(`UPDATE dbo.Campaigns SET EndTime=CONVERT(varchar(5),DATEADD(minute,-1,SYSDATETIMEOFFSET() AT TIME ZONE 'Turkey Standard Time'),108) WHERE Id=${id}`);
    log.expired=(await customer.evaluate(async()=>await (await fetch('/api/campaigns')).json())).some(c=>c.id===id);
    assert.equal(log.expired,false);
    await owner.reload();
    await owner.getByRole('button',{name:'Tümünü Gör'}).first().click();
    const row=owner.locator('.campaign-list-modal h4').filter({hasText:'Phase2B Short'}).locator('xpath=../../..');
    await row.locator('button[title="Sil"]').click();
    const deletion=owner.waitForResponse(r=>r.url().endsWith(`/api/campaigns/${id}`)&&r.request().method()==='DELETE');
    await owner.locator('.modal-overlay').last().getByRole('button',{name:'Sil'}).click();
    assert.equal((await deletion).status(),200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Campaigns WHERE Id=${id}`)),0);
    await screenshot(owner,'phase2b-campaign-deleted');
  } finally { await evidence('phase2b-campaign-time',log); await browser.close(); }
});
