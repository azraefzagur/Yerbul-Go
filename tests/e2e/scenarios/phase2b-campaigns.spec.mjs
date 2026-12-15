import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence, coloredPng } from '../helpers/phase2b.mjs';

const date = offset => {
  const parts = new Intl.DateTimeFormat('en-CA',{timeZone:'Europe/Istanbul',year:'numeric',month:'2-digit',day:'2-digit'}).format(new Date());
  const d = new Date(parts + 'T12:00:00Z'); d.setUTCDate(d.getUTCDate()+offset);
  return d.toISOString().slice(0,10);
};

test('campaign publication lifecycle through owner and customer browsers', async () => {
  const { browser, contexts } = await launchContexts();
  const log = {};
  try {
    const owner = await login(contexts.businessA, fixture.businessA);
    await owner.goto(base + '/business-campaigns');
    const image = await coloredPng(browser, '#ff6655');
    const cases = [
      { title:'Phase2B Active', start:date(-1), end:date(3), published:true },
      { title:'Phase2B Future', start:date(4), end:date(8), published:true },
      { title:'Phase2B Draft', start:date(-1), end:date(3), published:false },
      { title:'Phase2B Expired', start:date(-1), end:date(3), published:true }
    ];
    const existing = await owner.evaluate(async () => (await (await fetch('/api/campaigns/my')).json()).map(c => c.title));
    for (const c of cases.filter(c => !existing.includes(c.title))) {
      await owner.getByRole('button',{name:/Yeni Kampanya/}).first().click();
      const form = owner.locator('#campaignForm');
      await form.locator('[name=title]').fill(c.title);
      await form.locator('[name=description]').fill('İzole kampanya açıklaması');
      await form.locator('[name=badgeText]').fill('%20 indirim');
      await form.locator('[name=discountRate]').fill('20');
      await form.locator('[name=startDate]').fill(c.start);
      await form.locator('[name=endDate]').fill(c.end);
      await form.locator('[name=isActive]').setChecked(c.published);
      await form.locator('[name=image]').setInputFiles({name:c.title+'.png',mimeType:'image/png',buffer:image});
      const response = owner.waitForResponse(r => r.url().endsWith('/api/campaigns') && r.request().method()==='POST');
      await form.locator('[type=submit]').click();
      assert.equal((await response).status(),200);
      await form.waitFor({state:'detached'});
    }
    log.owner = await owner.evaluate(async () => (await (await fetch('/api/campaigns/my')).json()));
    assert.equal(log.owner.length,4);
    const expiredId = log.owner.find(c=>c.title==='Phase2B Expired').id;
    await sql(`UPDATE dbo.Campaigns SET StartDate='2020-01-01',EndDate='2020-01-02' WHERE Id=${expiredId} AND BusinessId=${fixture.businessA.id}`);
    await owner.reload();
    await owner.getByText('Phase2B Active').first().waitFor();
    await screenshot(owner,'phase2b-campaigns-owner');
    log.db = await sql(`SELECT Title,Status,IsActive,CONVERT(VARCHAR(10),StartDate,23),CONVERT(VARCHAR(10),EndDate,23),ImageUrl FROM dbo.Campaigns WHERE BusinessId=${fixture.businessA.id} ORDER BY Id`);
    const customer = await login(contexts.customerA,fixture.customerA);
    await customer.goto(base+'/campaigns');
    await customer.getByText('Phase2B Active').first().waitFor();
    log.public = await customer.evaluate(async () => (await (await fetch('/api/campaigns')).json()));
    assert.ok(log.public.some(c=>c.title==='Phase2B Active'));
    assert.ok(!log.public.some(c=>c.title==='Phase2B Draft'));
    assert.ok(!log.public.some(c=>c.title==='Phase2B Expired'));
    await screenshot(customer,'phase2b-campaigns-public');
    const active = log.public.find(c=>c.title==='Phase2B Active');
    const img = await customer.evaluate(async url => {const i=new Image();i.src=url;await i.decode();return [i.naturalWidth,i.naturalHeight]},active.imageUrl);
    assert.ok(img[0]>0 && img[1]>0);
    const filterCategories=await customer.evaluate(async()=>await (await fetch('/api/categories')).json());
    await customer.locator(`.filter-chip[data-category="${filterCategories.find(c=>c.id===2).name}"]`).click();
    await customer.getByText('Phase2B Active').first().waitFor();
    await customer.locator(`.filter-chip[data-category="${filterCategories.find(c=>c.id===1).name}"]`).click();
    await customer.locator('.campaign-card-ui').first().waitFor({state:'detached'});
    await customer.locator('.filter-chip[data-category="Tümü"]').click();
    await customer.getByText('Phase2B Active').first().waitFor();
    await customer.locator(`[data-campaign-id="${active.id}"]`).click();
    await customer.locator('.campaign-modal-backdrop').getByText('Phase2B Active').waitFor();
    await screenshot(customer,'phase2b-campaign-modal');
    await customer.locator('.campaign-modal-backdrop .primary-button').click();
    await customer.locator('.campaign-modal-backdrop').waitFor({state:'detached'});
    assert.equal(await customer.evaluate(() => document.body.style.overflow),'');
    await customer.waitForURL(base+'/');
    await customer.waitForFunction(id=>String(window.yerbulMapState?.selectedBusinessId)===String(id),fixture.businessA.id);
    log.mapFocused = await customer.evaluate(id=>String(window.yerbulMapState?.selectedBusinessId)===String(id),fixture.businessA.id);
    assert.ok(log.mapFocused);
  } finally { await evidence('phase2b-campaigns',log); await browser.close(); }
});
