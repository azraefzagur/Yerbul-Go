import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { base, db, results, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

const prompts = [
  'Yakınımda kahve içebileceğim bir yer öner.',
  '200 TL bütçem var, nerede yemek yiyebilirim?',
  'Daha ucuz bir yer göster.',
  'Bunlardan hangisi bana daha yakın?',
  'Kampanyası olan kafeleri göster.',
  'Şu anda açık olan restoranları öner.',
  'Wi-Fi olan ve ders çalışabileceğim bir kafe bul.',
  '500 metre içerisinde market var mı?',
  'Bana en yakın eczaneyi göster.',
  'İlk iki mekânı karşılaştır.',
  'İkinci önerdiğin işletmeyi haritada göster.',
  'İlk mekânı favorilerime ekle.',
  'Bu yerlerden bir rota oluştur.',
  'Daha uzaktaki seçenekleri de göster.'
];

test('real qwen3:4b Turkish conversations use verified SQL business IDs', {timeout: 1_800_000}, async () => {
  const dataset = JSON.parse(await readFile(resolve(results,'phase2c-dataset.json'),'utf8'));
  assert.equal(dataset.db, db);
  const allowed = new Set((await sql('SELECT Id FROM Businesses WHERE IsActive=1 AND IsApproved=1')).split(/\s+/).map(Number).filter(Number.isSafeInteger));
  const forbidden = new Set(Object.values(dataset.businesses).filter(b => ['pending','rejected','inactive'].includes(b.state)).map(b => b.id));
  const {browser,contexts} = await launchContexts();
  const log = {model:'qwen3:4b',provider:'real local Ollama',prompts:[]};
  try {
    await contexts.customerA.grantPermissions(['geolocation'],{origin:base});
    await contexts.customerA.setGeolocation({latitude:dataset.location.latitude,longitude:dataset.location.longitude});
    const page = await login(contexts.customerA,fixture.customerA);
    await page.goto(base + '/');
    await page.locator('.chat-form input').first().waitFor();
    await page.evaluate(async () => ensureYeriLocation(new AbortController().signal));
    for (const [index,prompt] of prompts.slice(0, Number(process.env.PHASE2C_PROMPT_LIMIT) || prompts.length).entries()) {
      const row = {prompt};
      try {
        let request = page.waitForResponse(response => response.url() === base + '/api/chat' && response.request().method() === 'POST', {timeout:120_000});
        await page.locator('.chat-form input').first().fill(prompt);
        await page.locator('.chat-form input').first().press('Enter');
        let response = await request;
        if (index === 0) {
          await page.waitForFunction(() => {
            const user = [...document.querySelectorAll('.message.user')].at(-1);
            const reply = user?.nextElementSibling;
            return reply?.querySelector('[data-card-id]') || reply?.textContent?.includes('Konum değişti');
          }, null, {timeout:30000});
          const changed = await page.evaluate(() => [...document.querySelectorAll('.message.user')].at(-1)
            ?.nextElementSibling?.textContent?.includes('Konum değişti'));
          if (changed) {
            row.locationRetry = true;
            request = page.waitForResponse(item => item.url() === base + '/api/chat' && item.request().method() === 'POST', {timeout:120_000});
            await page.locator('.chat-form input').first().fill(prompt);
            await page.locator('.chat-form input').first().press('Enter');
            response = await request;
          }
        }
        row.httpStatus = response.status();
        const body = await response.json();
        row.action = body.action; row.errorCode = body.errorCode ?? null;
        row.ids = (body.results ?? []).map(item => item.id);
        if (body.winner?.id) row.ids.push(body.winner.id);
        if (body.alternatives) row.ids.push(...body.alternatives.map(item => item.id));
        row.verifiedIds = row.ids.every(id => allowed.has(id) && !forbidden.has(id));
        row.message = body.message;
        assert.equal(response.status(),200);
        assert.equal(row.verifiedIds,true,`Unverified business ID for: ${prompt}`);
        if (index === 0) { assert.equal(row.action,'search'); assert.ok(row.ids.includes(dataset.businesses.coffee.id)); }
        if (index === 1) { assert.ok(row.ids.includes(dataset.businesses.budget.id)); assert.ok(!row.ids.includes(dataset.businesses.expensive.id)); }
        if (index === 4) { assert.ok(row.ids.includes(dataset.businesses.campaign.id)); assert.ok(!row.ids.includes(dataset.businesses.expired.id)); }
        if (index === 5) assert.ok(!row.ids.includes(dataset.businesses.closed.id));
        if (index === 7) assert.ok(row.ids.includes(dataset.businesses.market.id));
        if (index === 8) assert.ok(row.ids.includes(dataset.businesses.pharmacy.id));
        await page.locator('.chat-form button[type="submit"]').first().waitFor({state:'visible'});
        if (body.action === 'search' && row.ids.length) {
          const favorite = page.locator(`[data-yeri-favorite-id="${row.ids[0]}"]`).first();
          await favorite.waitFor({timeout:30000});
          if (index === 0) {
            const prior = Number(await sql(`SELECT COUNT(*) FROM Favorites WHERE BusinessId=${row.ids[0]} AND UserId=(SELECT Id FROM Users WHERE Email=N'${fixture.customerA.email}')`));
            if (prior === 1) {
              const removed = page.waitForResponse(item => item.url().endsWith(`/api/me/favorites/businesses/${row.ids[0]}`) && item.request().method() === 'DELETE');
              await favorite.click();
              assert.equal((await removed).status(),200);
              await page.waitForFunction(id => !document.querySelector(`[data-yeri-favorite-id="${id}"]`)?.disabled, row.ids[0]);
              assert.equal(Number(await sql(`SELECT COUNT(*) FROM Favorites WHERE BusinessId=${row.ids[0]} AND UserId=(SELECT Id FROM Users WHERE Email=N'${fixture.customerA.email}')`)),0);
            }
            const savedResponse = page.waitForResponse(item => item.url().endsWith(`/api/me/favorites/businesses/${row.ids[0]}`) && item.request().method() === 'POST');
            await favorite.click();
            assert.equal((await savedResponse).status(),200);
            const saved = Number(await sql(`SELECT COUNT(*) FROM Favorites WHERE BusinessId=${row.ids[0]} AND UserId=(SELECT Id FROM Users WHERE Email=N'${fixture.customerA.email}')`));
            assert.equal(saved,1);
            row.savedFromChat = true;
            const card = page.locator(`.recommendation-card[data-card-id="${row.ids[0]}"]`).first();
            const pin = page.locator(`.pin[data-business-id="${row.ids[0]}"]`).first();
            await pin.waitFor();
            await card.hover();
            assert.match(await pin.getAttribute('class'),/selected|hovered/);
            await page.locator('.chat-form input').first().hover();
            assert.doesNotMatch(await pin.getAttribute('class'),/hovered/);
            await card.getByRole('button',{name:'Haritada Göster'}).click();
            await page.waitForFunction(id => String(window.yerbulMapState.selectedBusinessId) === String(id),row.ids[0]);
            row.mapFocused = true;
            const compareResponse = page.waitForResponse(item => item.url() === base+'/api/chat' && item.request().method()==='POST');
            await page.locator('.chat-form input').first().fill('İlk iki mekânı karşılaştır.');
            await page.locator('.chat-form input').first().press('Enter');
            const compared = await (await compareResponse).json();
            assert.ok(['chat','compare'].includes(compared.action));
            if (compared.action === 'compare') {
              await page.locator('.compare-card[data-card-id]').first().waitFor();
              assert.ok(await page.locator('.compare-card [data-yeri-favorite-id]').count() >= 2);
              row.comparisonCards = await page.locator('.compare-card[data-card-id]').count();
            } else {
              assert.ok(compared.message.includes(body.results[0].name));
              row.comparisonMode = 'verified-text';
            }
          }
        }
        if (body.action === 'plan' && row.ids.length)
          assert.ok(await page.locator('.plan-card [data-favorite-id], .plan-card [data-yeri-favorite-id]').count() > 0);
      } catch (error) {
        row.error = String(error);
        row.visibleMessage = await page.locator('.message.ai').last().innerText().catch(() => null);
        row.chatMessages = await page.locator('.message.ai').allInnerTexts().catch(() => []);
        row.visibleCardIds = await page.locator('[data-card-id]').evaluateAll(cards => cards.map(card => card.dataset.cardId)).catch(() => []);
      }
      log.prompts.push(row);
    }
    await screenshot(page,'phase2c-real-ollama-conversation');
    assert.equal(log.prompts.filter(row => row.error).length,0,JSON.stringify(log.prompts.filter(row => row.error)));
  } finally { await evidence('phase2c-real-ollama',log); await browser.close(); }
});
