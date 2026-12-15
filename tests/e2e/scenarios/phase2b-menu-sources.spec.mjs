import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence, coloredPng } from '../helpers/phase2b.mjs';

test('menu source multipart uploads, pending state, listing and deletion', async () => {
  const { browser, contexts } = await launchContexts();
  const log = {};
  try {
    const owner = await login(contexts.businessA, fixture.businessA);
    await owner.goto(base + '/menu');
    await owner.locator('#menuSourcesContainer').waitFor();
    const png = await coloredPng(browser, '#2299aa');
    const pdf = Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF');
    await owner.locator('.menu-action-pdf').click();
    await owner.locator('#menuPdfFile').setInputFiles({name:'synthetic-menu.pdf',mimeType:'application/pdf',buffer:pdf});
    let response = owner.waitForResponse(r => r.url().endsWith('/api/menu/upload-pdf') && r.request().method() === 'POST');
    await owner.locator('[id^="menuSourceModal_"] .primary-button').click();
    assert.equal((await response).status(), 200);
    await owner.locator('#menuSourcesContainer').getByText('synthetic-menu.pdf').waitFor();
    await owner.locator('.menu-action-photo').click();
    await owner.locator('#menuPhotoFiles').setInputFiles([
      {name:'synthetic-menu-a.png',mimeType:'image/png',buffer:png},
      {name:'synthetic-menu-b.png',mimeType:'image/png',buffer:png}
    ]);
    response = owner.waitForResponse(r => r.url().endsWith('/api/menu/upload-images') && r.request().method() === 'POST');
    await owner.locator('[id^="menuSourceModal_"] .primary-button').click();
    assert.equal((await response).status(), 200);
    await owner.locator('#menuSourcesContainer').getByText('synthetic-menu-b.png').waitFor();
    await owner.locator('.menu-action-link').click();
    await owner.locator('#menuLinkUrl').fill('https://example.com/synthetic-menu');
    response = owner.waitForResponse(r => r.url().endsWith('/api/menu/import-link') && r.request().method() === 'POST');
    await owner.locator('[id^="menuSourceModal_"] .primary-button').click();
    assert.equal((await response).status(), 200);
    await owner.locator('#menuSourcesContainer').getByText('example.com/synthetic-menu').waitFor();
    const sources = await owner.evaluate(async () => (await (await fetch('/api/menu/sources')).json()));
    log.sources = sources;
    assert.equal(sources.length, 4);
    assert.ok(sources.every(s => s.status === 'pending'));
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuSources WHERE BusinessId=${fixture.businessA.id}`)), 4);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuSources WHERE BusinessId=${fixture.businessB.id}`)), 0);
    await screenshot(owner, 'phase2b-menu-sources');
    for (const file of sources.flatMap(s => s.files || [])) {
      const loaded = await owner.evaluate(async url => { const r = await fetch(url); return {status:r.status,type:r.headers.get('content-type')}; }, file.fileUrl);
      assert.equal(loaded.status, 200);
      assert.ok(loaded.type.includes(file.fileName.endsWith('.pdf') ? 'pdf' : 'image'));
    }
    const sourceId = sources[0].id;
    response = owner.waitForResponse(r => r.url().endsWith(`/api/menu/sources/${sourceId}`) && r.request().method() === 'DELETE');
    owner.once('dialog', dialog => dialog.accept());
    await owner.locator(`[data-menu-source-delete="${sourceId}"]`).click();
    assert.equal((await response).status(), 200);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.MenuSources WHERE Id=${sourceId}`)), 0);
    await owner.reload();
    await owner.locator('#menuSourcesContainer').getByText('synthetic-menu-b.png').waitFor();
    assert.equal(await owner.locator('[data-menu-source-delete]').count(), 3);
  } finally { await evidence('phase2b-menu-sources', log); await browser.close(); }
});
