import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('menu category edit and protected deletion through dashboard', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const owner=await login(contexts.businessA,fixture.businessA);
    await owner.goto(base+'/menu');
    await owner.locator('.menu-category-card').filter({hasText:'Coffee'}).waitFor();
    const cats=await owner.evaluate(async()=>await (await fetch('/api/menu/categories')).json());
    const coffee=cats.find(c=>c.name==='Coffee');
    const desserts=cats.find(c=>c.name==='Desserts');
    await owner.locator('.menu-category-card').filter({hasText:'Coffee'}).locator('button[title="Düzenle"]').click();
    await owner.locator('#catName').fill('Coffee Specials');
    let response=owner.waitForResponse(r=>r.url().endsWith(`/api/menu/categories/${coffee.id}`)&&r.request().method()==='PUT');
    await owner.getByRole('button',{name:'Kategoriyi Kaydet'}).click();
    assert.equal((await response).status(),200);
    await owner.locator('.menu-category-card').filter({hasText:'Coffee Specials'}).waitFor();
    assert.equal(await sql(`SELECT Name FROM dbo.MenuCategories WHERE Id=${coffee.id}`),'Coffee Specials');
    await screenshot(owner,'phase2b-menu-category-edited');
    await owner.locator('.menu-category-card').filter({hasText:'Coffee Specials'}).locator('button[title="Düzenle"]').click();
    await owner.locator('#catName').fill('Coffee');
    response=owner.waitForResponse(r=>r.url().endsWith(`/api/menu/categories/${coffee.id}`)&&r.request().method()==='PUT');
    await owner.getByRole('button',{name:'Kategoriyi Kaydet'}).click();
    assert.equal((await response).status(),200);
    owner.once('dialog',d=>d.accept());
    response=owner.waitForResponse(r=>r.url().endsWith(`/api/menu/categories/${coffee.id}`)&&r.request().method()==='DELETE');
    await owner.locator('.menu-category-card').filter({hasText:'Coffee'}).locator('button[title="Sil"]').click();
    log.protectedDelete=await (await response).json();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuItems WHERE CategoryId=${coffee.id}`)),2);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuCategories WHERE Id=${coffee.id}`)),1);
    owner.once('dialog',d=>d.accept());
    response=owner.waitForResponse(r=>r.url().endsWith(`/api/menu/categories/${desserts.id}`)&&r.request().method()==='DELETE');
    await owner.locator('.menu-category-card').filter({hasText:'Desserts'}).locator('button[title="Sil"]').click();
    assert.equal((await response).status(),200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuCategories WHERE Id=${desserts.id}`)),0);
    assert.equal((await owner.evaluate(async()=>await (await fetch('/api/menu/categories')).json())).length,2);
  } finally {await evidence('phase2b-menu-categories',log);await browser.close();}
});
