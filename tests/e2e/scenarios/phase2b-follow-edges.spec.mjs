import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('following profile, duplicate prevention, anonymous and inactive behavior', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  let inactive=false;
  try {
    const b=await login(contexts.customerB,fixture.customerB);
    const anonymous=await contexts.anonymous.newPage();
    const before=Number(await sql(`SELECT COUNT(*) FROM dbo.BusinessFollows WHERE BusinessId=${fixture.businessA.id}`));
    assert.equal(before,1);
    const duplicate=await b.evaluate(async id=>(await fetch(`/api/businesses/${id}/follow`,{method:'POST'})).status,fixture.businessA.id);
    assert.equal(duplicate,200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.BusinessFollows WHERE BusinessId=${fixture.businessA.id}`)),before);
    await b.goto(base+'/profile');
    await b.getByRole('button',{name:'Takip Ettiklerim'}).click();
    await b.locator('.followed-business-card').getByText(fixture.businessA.name).waitFor();
    await screenshot(b,'phase2b-following-profile');
    await b.locator('.followed-business-main').click();
    await b.waitForURL(new RegExp(`business-detail\\?id=${fixture.businessA.id}`));
    await anonymous.goto(base+`/business-detail?id=${fixture.businessA.id}`);
    await anonymous.locator(`[data-follow-business="${fixture.businessA.id}"]`).click();
    assert.equal((await anonymous.evaluate(async id=>(await fetch(`/api/businesses/${id}/follow`,{method:'POST'})).status,fixture.businessA.id)),401);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.BusinessFollows WHERE BusinessId=${fixture.businessA.id}`)),before);
    await sql(`UPDATE dbo.Businesses SET IsActive=0 WHERE Id=${fixture.businessA.id}`); inactive=true;
    assert.equal((await b.evaluate(async id=>(await fetch(`/api/businesses/${id}/follow`,{method:'POST'})).status,fixture.businessA.id)),404);
    assert.equal((await b.evaluate(async()=>await (await fetch('/api/businesses/following/me')).json())).length,0);
    log.count=before;
  } finally {
    if (inactive) await sql(`UPDATE dbo.Businesses SET IsActive=1 WHERE Id=${fixture.businessA.id}`);
    await evidence('phase2b-follow-edges',log);
    await browser.close();
  }
});
