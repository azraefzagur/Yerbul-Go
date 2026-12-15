import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('existing User Premium application, admin approval and expiration', async () => {
  const {browser,contexts} = await launchContexts();
  const log = {};
  try {
    const customer = await login(contexts.customerA,fixture.customerA);
    await customer.goto(base + '/profile');
    await customer.locator('.profile-menu-btn').filter({hasText:'YerBulGo Premium'}).click();
    let requestId = Number(await sql(`SELECT TOP(1) r.Id FROM UserPremiumRequests r JOIN Users u ON u.Id=r.UserId WHERE u.Email=N'${fixture.customerA.email}' ORDER BY r.Id DESC`));
    if (!requestId) {
      await customer.locator('[data-premium-request]').first().waitFor();
      const posted = customer.waitForResponse(r => r.url().endsWith('/api/user-premium/me/request') && r.request().method() === 'POST');
      await customer.locator('[data-premium-request]').first().click();
      assert.equal((await posted).status(),200);
      requestId = Number(await sql(`SELECT TOP(1) r.Id FROM UserPremiumRequests r JOIN Users u ON u.Id=r.UserId WHERE u.Email=N'${fixture.customerA.email}' ORDER BY r.Id DESC`));
    }
    assert.ok(requestId > 0);
    const admin = await login(contexts.admin,{email:'e2e-admin@yerbulgo.test',password:'E2E-Admin-Password-9876!'});
    await admin.goto(base + '/admin/user-premium');
    if (await admin.locator(`form[action="/admin/user-premium/${requestId}/approve"] button`).count()) {
      await admin.locator(`form[action="/admin/user-premium/${requestId}/approve"] button`).click();
      await admin.waitForLoadState('domcontentloaded');
    }
    if (Number(await sql(`SELECT COUNT(*) FROM UserPremiumSubscriptions WHERE UserId=(SELECT UserId FROM UserPremiumRequests WHERE Id=${requestId}) AND ExpiresAtUtc<=SYSUTCDATETIME()`)) > 0)
      await sql(`UPDATE UserPremiumSubscriptions SET StartsAtUtc=DATEADD(DAY,-1,SYSUTCDATETIME()),
        ExpiresAtUtc=DATEADD(DAY,1,SYSUTCDATETIME()) WHERE UserId=(SELECT UserId FROM UserPremiumRequests WHERE Id=${requestId})`);
    const active = await customer.evaluate(async () => await (await fetch('/api/user-premium/me')).json());
    assert.equal(active.isPremium,true);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM UserPremiumSubscriptions s JOIN UserPremiumRequests r ON r.UserId=s.UserId WHERE r.Id=${requestId} AND s.Status=N'active'`)),1);
    await customer.reload();
    await customer.locator('[data-premium-owner-slot] .premium-badge').first().waitFor();
    await screenshot(customer,'phase2c-user-premium-active');
    await sql(`UPDATE UserPremiumSubscriptions SET StartsAtUtc=DATEADD(DAY,-2,SYSUTCDATETIME()),
      ExpiresAtUtc=DATEADD(DAY,-1,SYSUTCDATETIME()) WHERE UserId=(SELECT UserId FROM UserPremiumRequests WHERE Id=${requestId})`);
    const expired = await customer.evaluate(async () => await (await fetch('/api/user-premium/me')).json());
    assert.equal(expired.isPremium,false);
    const refreshed = customer.waitForResponse(r => r.url().endsWith('/api/user-premium/me') && r.request().method()==='GET');
    await customer.reload();
    await refreshed;
    await customer.waitForFunction(() => !document.querySelector('[data-premium-owner-slot] .premium-badge'));
    assert.equal(await customer.locator('[data-premium-owner-slot] .premium-badge').count(),0);
    log.requestId=requestId; log.active=active.isPremium; log.expired=expired.isPremium;
  } finally { await evidence('phase2c-premium',log); await browser.close(); }
});

test('existing Business Plus application and admin approval use owner account', async () => {
  const {browser,contexts} = await launchContexts();
  const log = {};
  try {
    const owner = await login(contexts.businessA,fixture.businessA);
    await owner.goto(base + '/business-profile');
    await owner.locator('#bp-menu-plus').click();
    let requestId = Number(await sql(`SELECT TOP(1) Id FROM BusinessPlusRequests WHERE BusinessId=${fixture.businessA.id} ORDER BY Id DESC`));
    if (!requestId) {
      await owner.locator('#bp-plus-content [data-premium-request]').waitFor();
      const posted = owner.waitForResponse(r => r.url().endsWith('/api/business-plus/me/request') && r.request().method()==='POST');
      await owner.locator('#bp-plus-content [data-premium-request]').click();
      assert.equal((await posted).status(),200);
      requestId = Number(await sql(`SELECT TOP(1) Id FROM BusinessPlusRequests WHERE BusinessId=${fixture.businessA.id} ORDER BY Id DESC`));
    }
    assert.ok(requestId > 0);
    const admin = await login(contexts.admin,{email:'e2e-admin@yerbulgo.test',password:'E2E-Admin-Password-9876!'});
    await admin.goto(base + '/admin/plus');
    if (await admin.locator(`form[action="/admin/plus/${requestId}/approve"] button`).count()) {
      await admin.locator(`form[action="/admin/plus/${requestId}/approve"] button`).click();
      await admin.waitForLoadState('domcontentloaded');
    }
    const result = await owner.evaluate(async () => await (await fetch('/api/business-plus/me')).json());
    assert.equal(result.isPlus,true);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM BusinessSubscriptions WHERE BusinessId=${fixture.businessA.id} AND Status=N'active'`)),1);
    await owner.reload();
    await owner.locator('[data-premium-owner-slot] .premium-badge').first().waitFor();
    await screenshot(owner,'phase2c-business-plus-active');
    log.requestId=requestId; log.isPlus=result.isPlus;
  } finally { await evidence('phase2c-business-plus',log); await browser.close(); }
});

test('admin rejection keeps Customer B and Business B without premium entitlement', async () => {
  const {browser,contexts} = await launchContexts();
  const log = {};
  try {
    const customer = await login(contexts.customerB,fixture.customerB);
    await customer.goto(base+'/profile');
    await customer.locator('.profile-menu-btn').filter({hasText:'YerBulGo Premium'}).click();
    const userPosted = customer.waitForResponse(r => r.url().endsWith('/api/user-premium/me/request') && r.request().method()==='POST');
    await customer.locator('[data-premium-request]').first().click();
    assert.equal((await userPosted).status(),200);
    const userRequest = Number(await sql(`SELECT TOP(1) r.Id FROM UserPremiumRequests r JOIN Users u ON u.Id=r.UserId WHERE u.Email=N'${fixture.customerB.email}' ORDER BY r.Id DESC`));
    assert.ok(userRequest > 0);
    const owner = await login(contexts.businessB,fixture.businessB);
    await owner.goto(base+'/business-profile');
    await owner.locator('#bp-menu-plus').click();
    const plusPosted = owner.waitForResponse(r => r.url().endsWith('/api/business-plus/me/request') && r.request().method()==='POST');
    await owner.locator('#bp-plus-content [data-premium-request]').click();
    assert.equal((await plusPosted).status(),200);
    const plusRequest = Number(await sql(`SELECT TOP(1) Id FROM BusinessPlusRequests WHERE BusinessId=${fixture.businessB.id} ORDER BY Id DESC`));
    assert.ok(plusRequest > 0);
    const admin = await login(contexts.admin,{email:'e2e-admin@yerbulgo.test',password:'E2E-Admin-Password-9876!'});
    await admin.goto(base+'/admin/user-premium');
    const userForm = admin.locator(`form[action="/admin/user-premium/${userRequest}/reject"]`);
    await userForm.locator('input[name="reason"]').fill('Sentetik uygunluk testi');
    await userForm.locator('button').click();
    await admin.goto(base+'/admin/plus');
    const plusForm = admin.locator(`form[action="/admin/plus/${plusRequest}/reject"]`);
    await plusForm.locator('input[name="reason"]').fill('Sentetik uygunluk testi');
    await plusForm.locator('button').click();
    assert.equal(await sql(`SELECT Status FROM UserPremiumRequests WHERE Id=${userRequest}`),'rejected');
    assert.equal(await sql(`SELECT Status FROM BusinessPlusRequests WHERE Id=${plusRequest}`),'rejected');
    const userState = await customer.evaluate(async () => await (await fetch('/api/user-premium/me')).json());
    const plusState = await owner.evaluate(async () => await (await fetch('/api/business-plus/me')).json());
    assert.equal(userState.isPremium,false);
    assert.equal(plusState.isPlus,false);
    log.userRequest=userRequest; log.plusRequest=plusRequest;
  } finally { await evidence('phase2c-premium-rejections',log); await browser.close(); }
});
