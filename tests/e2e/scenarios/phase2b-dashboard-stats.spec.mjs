import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('owner dashboard saved and follower counters match SQL without crossing accounts', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const a=await login(contexts.businessA,fixture.businessA);
    const b=await login(contexts.businessB,fixture.businessB);
    const savedA=Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`));
    const savedB=Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessB.id}`));
    assert.equal(savedA,1);assert.equal(savedB,0);
    await a.goto(base+'/');
    await a.locator('#dashboard-saved-count').getByText(String(savedA)).waitFor();
    const followersA=Number(await sql(`SELECT COUNT(*) FROM dbo.BusinessFollows WHERE BusinessId=${fixture.businessA.id}`));
    await a.locator('#dashboard-follower-count').getByText(`${followersA} takipçi`).waitFor();
    await screenshot(a,'phase2b-dashboard-a-stats');
    await b.goto(base+'/');
    await b.locator('#dashboard-saved-count').getByText(String(savedB)).waitFor();
    await b.locator('#dashboard-follower-count').getByText('0 takipçi').waitFor();
    await screenshot(b,'phase2b-dashboard-b-stats');
    const statsA=await a.evaluate(async()=>await (await fetch('/api/businesses/me/saved-count')).json());
    const statsB=await b.evaluate(async()=>await (await fetch('/api/businesses/me/saved-count')).json());
    assert.deepEqual([statsA.savedCount,statsB.savedCount],[savedA,savedB]);
    log.saved=[savedA,savedB];log.followersA=followersA;
  } finally {await evidence('phase2b-dashboard-stats',log);await browser.close();}
});
