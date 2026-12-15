import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, screenshot, evidence } from '../helpers/phase2b.mjs';

const get = (page,url) => page.evaluate(async url=>({status:(await fetch(url)).status,data:await (await fetch(url)).json().catch(()=>null)}),url);

test('same browser context clears customer and owner account data on switching', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const context=contexts.customerA;
    let page=await login(context,fixture.customerA);
    assert.equal((await get(page,'/api/me/favorites/businesses')).data.length,1);
    assert.equal((await get(page,'/api/auth/me/favorites/campaigns')).data.length,1);
    await page.goto(base+'/profile');
    await page.locator('#logoutBtn').click();
    await page.waitForURL(base+'/');
    page=await login(context,fixture.customerB);
    log.customerB={
      businesses:(await get(page,'/api/me/favorites/businesses')).data,
      campaigns:(await get(page,'/api/auth/me/favorites/campaigns')).data,
      routes:(await get(page,'/api/me/routes')).data,
      follows:(await get(page,'/api/businesses/following/me')).data,
      visits:(await get(page,'/api/visits/history')).data,
      premium:(await get(page,'/api/user-premium/me')).data
    };
    for(const key of ['businesses','campaigns','routes','visits']) assert.equal(log.customerB[key].length,0,key);
    assert.equal(log.customerB.follows.length,1);
    assert.equal(log.customerB.premium.isPremium,false);
    await page.goto(base+'/profile');
    await screenshot(page,'phase2b-customer-b-profile');
    await page.locator('#logoutBtn').click();
    await page.waitForURL(base+'/');
    page=await login(context,fixture.businessA);
    const a=(await get(page,'/api/menu/categories')).data;
    assert.equal(a.length,3);
    await page.goto(base+'/business-dashboard');
    await page.locator('#logoutBtn').click();
    await page.waitForURL(base+'/');
    page=await login(context,fixture.businessB);
    assert.equal((await get(page,'/api/menu/categories')).data.length,0);
    assert.equal((await get(page,'/api/campaigns/my')).data.length,0);
    assert.equal((await get(page,'/api/businesses/me/follower-count')).data.followerCount,0);
    await page.goto(base+'/business-dashboard');
    await screenshot(page,'phase2b-business-b-dashboard');
  } finally { await evidence('phase2b-account-switch',log); await browser.close(); }
});
