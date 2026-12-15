import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence, coloredPng } from '../helpers/phase2b.mjs';

test('decimal product price and replacement image persist across owner and customer menus', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const owner=await login(contexts.businessA,fixture.businessA);
    const customer=await login(contexts.customerA,fixture.customerA);
    await owner.goto(base+'/menu');
    await owner.locator('.menu-category-card').filter({hasText:'Coffee'}).click();
    await owner.locator('.menu-item-card').filter({hasText:'Latte'}).first().click();
    const oldImage=await sql(`SELECT ImageUrl FROM dbo.MenuItems WHERE BusinessId=${fixture.businessA.id} AND Name=N'Latte'`);
    await owner.locator('#itemPrice').fill('150.50');
    await owner.locator('#itemDesc').fill('Sütlü kahve, güncellendi.');
    const image=await coloredPng(browser,'#11aacc');
    await owner.locator('#itemImage').setInputFiles({name:'latte-replacement.png',mimeType:'image/png',buffer:image});
    const response=owner.waitForResponse(r=>/\/api\/menu\/items\/\d+$/.test(r.url())&&r.request().method()==='PUT');
    await owner.getByRole('button',{name:'Değişiklikleri Kaydet'}).click();
    assert.equal((await response).status(),200);
    const newImage=await sql(`SELECT ImageUrl FROM dbo.MenuItems WHERE BusinessId=${fixture.businessA.id} AND Name=N'Latte'`);
    assert.notEqual(newImage,oldImage);
    assert.equal(Number(await sql(`SELECT Price FROM dbo.MenuItems WHERE BusinessId=${fixture.businessA.id} AND Name=N'Latte'`)),150.5);
    await owner.reload();
    await owner.locator('.menu-category-card').filter({hasText:'Coffee'}).click();
    await owner.locator('.menu-item-card').filter({hasText:'Latte'}).getByText('150,50 ₺').first().waitFor();
    await screenshot(owner,'phase2b-menu-decimal-owner');
    const publicMenu=await customer.evaluate(async id=>await (await fetch(`/api/businesses/${id}/menu`)).json(),fixture.businessA.id);
    const latte=publicMenu.categories.flatMap(c=>c.items).find(i=>i.name==='Latte');
    assert.equal(Number(latte.price),150.5);
    assert.equal(latte.imageUrl,newImage);
    await customer.goto(base+`/business-detail?id=${fixture.businessA.id}`);
    const item=customer.locator('.business-menu-item').filter({hasText:'Latte'});
    await item.getByText('150,50 ₺').waitFor();
    assert.ok((await item.innerText()).includes('Sütlü kahve, güncellendi.'));
    assert.ok(await item.locator('img').evaluate(async img=>{await img.decode();return img.naturalWidth>0&&img.naturalHeight>0}));
    await screenshot(customer,'phase2b-menu-decimal-customer');
    const bMenu=await customer.evaluate(async id=>await (await fetch(`/api/businesses/${id}/menu`)).json(),fixture.businessB.id);
    assert.equal(bMenu.categories.length,0);
    await customer.goto(base+`/business-detail?id=${fixture.businessB.id}`);
    assert.equal(await customer.getByText('Latte').count(),0);
    log.oldImage=oldImage;log.newImage=newImage;
  } finally {await evidence('phase2b-menu-decimal',log);await browser.close();}
});
