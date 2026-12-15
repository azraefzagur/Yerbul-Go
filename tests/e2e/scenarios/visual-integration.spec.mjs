import test from 'node:test';
import assert from 'node:assert/strict';
import { chromium } from 'playwright';
import { mkdir, writeFile, stat } from 'node:fs/promises';
import { resolve, dirname, basename } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';

const db = process.env.TEST_DB;
if (!db?.startsWith('YerbulDB_IntegrationTest_')) throw new Error('Isolated TEST_DB required');
const base = process.env.BASE_URL || 'http://localhost:5721';
const results = resolve(dirname(fileURLToPath(import.meta.url)), '..', 'results');
const uploadRoot = process.env.TEST_UPLOAD_ROOT || resolve(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', 'artifacts', 'phase2a1-publish', 'wwwroot', 'uploads');
await mkdir(results, { recursive: true });
const businessId = Number(process.env.VISUAL_BUSINESS_ID || 1);
const evidence = {};
const execFileP = promisify(execFile);
const sql = async query => (await execFileP('sqlcmd', ['-S','localhost','-E','-C','-I','-b','-h','-1','-W','-s','|','-d',db,'-Q','SET NOCOUNT ON;' + query])).stdout.trim();
const markerCount = (page, id) => page.evaluate(id => window.yerbulMapState?.markers?.filter(m => m.getElement().dataset.businessId === String(id)).length || 0, id);
const state = {
  id: Number(process.env.VISUAL_OWNER_ID || 0),
  email: process.env.VISUAL_OWNER_EMAIL || '',
  name: process.env.VISUAL_OWNER_NAME || ''
};

test('actual MapLibre marker, popup, filtering and focus', async () => {
  const browser = await chromium.launch({ headless: true });
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  try {
    await page.goto(base, { waitUntil: 'domcontentloaded' });
    await page.waitForFunction(id => window.mapInstance && window.yerbulMapState?.markers?.some(m => m.getElement().dataset.businessId === String(id)), businessId, { timeout: 25000 });
    const before = await page.evaluate(id => {
      const map = window.mapInstance;
      const markers = window.yerbulMapState.markers.filter(m => m.getElement().dataset.businessId === String(id));
      const marker = markers[0];
      const box = marker.getElement().getBoundingClientRect();
      const container = map.getContainer().getBoundingClientRect();
      return { mapLoaded: map.loaded(), width: container.width, height: container.height,
        count: markers.length, lngLat: marker.getLngLat(), attached: marker._map === map,
        box: { x: box.x, y: box.y, width: box.width, height: box.height } };
    }, businessId);
    assert.equal(before.mapLoaded, true);
    assert.ok(before.width > 100 && before.height > 100);
    assert.equal(before.count, 1);
    assert.equal(before.attached, true);
    assert.ok(Math.abs(before.lngLat.lat - 39.91) < .001);
    assert.ok(Math.abs(before.lngLat.lng - 32.82) < .001);
    await page.evaluate(id => window.focusBusinessOnMap(id), businessId);
    await page.waitForFunction(id => {
      const map = window.mapInstance;
      const element = window.yerbulMapState?.markers?.find(m => m.getElement().dataset.businessId === String(id))?.getElement();
      if (!map || !element) return false;
      const marker = element.getBoundingClientRect(), viewport = map.getContainer().getBoundingClientRect();
      return marker.x >= viewport.x && marker.x < viewport.right && marker.y >= viewport.y && marker.y < viewport.bottom;
    }, businessId, { timeout: 12000 });
    const focused = await page.evaluate(id => {
      const map = window.mapInstance;
      const element = window.yerbulMapState.markers.find(m => m.getElement().dataset.businessId === String(id)).getElement();
      const marker = element.getBoundingClientRect(), viewport = map.getContainer().getBoundingClientRect();
      return { marker: { x: marker.x, y: marker.y }, viewport: { x: viewport.x, y: viewport.y, right: viewport.right, bottom: viewport.bottom } };
    }, businessId);
    assert.ok(focused.marker.x >= focused.viewport.x && focused.marker.x < focused.viewport.right);
    assert.ok(focused.marker.y >= focused.viewport.y && focused.marker.y < focused.viewport.bottom);
    const pin = page.locator(`[data-business-id="${businessId}"]`);
    await pin.scrollIntoViewIfNeeded();
    await page.screenshot({ path: resolve(results, 'v1-marker.png') });
    await pin.locator('.pin-marker').click();
    await page.waitForTimeout(250);
    const popup = pin.locator('.pin-card');
    const popupText = await popup.innerText();
    await page.screenshot({ path: resolve(results, 'v1-popup.png') });
    evidence.marker = { ...before, focused, popupText, popupClass: await popup.getAttribute('class'), errors };
    assert.match(popupText, /YerBulGo E2E Test Cafe/);
    await popup.getByRole('button', { name: 'Detay' }).click();
    await page.waitForURL(/business-detail\?id=/);
    await page.getByText(/YerBulGo E2E Test Cafe/).first().waitFor();
    evidence.detailUrl = page.url();
    evidence.detailHeading = await page.locator('body').innerText().then(s => s.slice(0, 500));
    assert.ok(evidence.detailUrl.includes(String(businessId)) || evidence.detailHeading.includes('YerBulGo E2E Test Cafe'));
  } finally {
    await writeFile(resolve(results, 'visual-integration.json'), JSON.stringify(evidence, null, 2));
    await browser.close();
  }
});

test('browser registration, address retry, approval and open map synchronization', async () => {
  const browser = await chromium.launch({ headless: true });
  const customer = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const owner = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const admin = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const customerPage = await customer.newPage(), ownerPage = await owner.newPage(), adminPage = await admin.newPage();
  const name = `YerBulGo Visual Cafe ${Date.now()}`;
  const email = `visual-${Date.now()}@yerbulgo.test`;
  const uniqueDigits = String(Date.now());
  state.name = name; state.email = email;
  let geocodeMode = 'initial';
  const geocodeRequests = [];
  let registrationSubmissions = 0;
  ownerPage.on('request', request => { if (request.url().endsWith('/api/auth/register')) registrationSubmissions++; });
  const customerListRequests = [];
  customerPage.on('request', request => { if (new URL(request.url()).pathname === '/api/businesses') customerListRequests.push(Date.now()); });
  await ownerPage.route('**/api/businesses/geocode-preview?**', async route => {
    const url = new URL(route.request().url());
    geocodeRequests.push({ address: url.searchParams.get('address'), refresh: url.searchParams.get('refresh'), mode: geocodeMode });
    if (geocodeMode === 'failure') {
      await new Promise(resolve => setTimeout(resolve, 500));
      return route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ location: null, failure: 'unavailable' }) });
    }
    const longitude = geocodeMode === 'success' ? 32.857 : 32.854;
    await new Promise(resolve => setTimeout(resolve, 350));
    return route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ location: { latitude: 39.921, longitude }, precision: 'street', canSavePin: true, pinProof: 'test-only-preview' }) });
  });
  try {
    await customerPage.goto(base);
    await customerPage.waitForFunction(() => window.mapInstance?.loaded() && Array.isArray(window.yerbulMapState.categoryBusinesses));
    const originalView = await customerPage.evaluate(() => {
      window.__visualOriginalMap = window.mapInstance;
      return { center: window.mapInstance.getCenter(), zoom: window.mapInstance.getZoom(), category: window.yerbulMapState.activeCategoryId };
    });
    await ownerPage.goto(base + '/auth');
    await ownerPage.locator('[data-auth="account"]').click();
    await ownerPage.locator('[data-auth="business"]').click();
    const form = ownerPage.locator('.form-stack[data-account-type="business"]');
    await form.locator('[data-registration-fullname]').fill('Visual Test Owner');
    await form.locator('[data-registration-business-name]').fill(name);
    await form.locator('input[type="email"]').fill(email);
    await form.locator('input[type="password"]').fill('Visual-Test-Password-1234!');
    await form.locator('input[type="tel"]').fill('05' + uniqueDigits.slice(-9));
    await form.locator('[data-city-select]').selectOption('2');
    await form.locator('[data-tax-city-select]').selectOption('2');
    await form.locator('[data-district-select] option[value="4"]').waitFor({ state: 'attached' });
    await form.locator('[data-district-select]').selectOption('4');
    await form.locator('[data-tax-office-select] option:not([value=""])').first().waitFor({ state: 'attached' });
    await form.locator('[data-tax-office-select]').selectOption({ index: 1 });
    await form.locator('[data-category-select] option[value="2"]').waitFor({ state: 'attached' });
    await form.locator('[data-category-select]').selectOption('2');
    await form.locator('input[placeholder="1234567890"]').fill('1' + uniqueDigits.slice(-9));
    await form.locator('input[placeholder="12345678901"]').fill('1' + uniqueDigits.slice(-10));
    await form.locator('[data-registration-address]').fill('Konur Sokak 1, Çankaya, Ankara');
    await form.locator('[data-registration-address]').press('Tab');
    await ownerPage.waitForFunction(() => registrationMarker?.getLngLat().lng === 32.854);
    await ownerPage.waitForFunction(() => registrationLookupPromise === null);
    await ownerPage.waitForTimeout(500);
    const mapDimensions = await ownerPage.locator('#registration-map').boundingBox();
    assert.ok(mapDimensions.width > 100 && mapDimensions.height > 100);
    const initialPin = await ownerPage.evaluate(() => registrationMarker.getLngLat());
    geocodeMode = 'failure';
    const retry = form.locator('[data-registration-retry-address]');
    const beforeFailureRequests = geocodeRequests.length;
    await retry.click();
    assert.equal(await retry.isDisabled(), true);
    assert.match(await ownerPage.locator('#registration-location-message').innerText(), /aranıyor/i);
    await retry.waitFor({ state: 'visible' });
    await ownerPage.waitForFunction(() => !document.querySelector('[data-registration-retry-address]').disabled);
    evidence.geocodeDebug = geocodeRequests;
    assert.equal(geocodeRequests.length, beforeFailureRequests + 1);
    assert.equal(geocodeRequests.at(-1).refresh, 'true');
    assert.equal(registrationSubmissions, 0);
    const failedPin = await ownerPage.evaluate(() => registrationMarker.getLngLat());
    assert.deepEqual(failedPin, initialPin);
    assert.equal(await form.count(), 1);
    geocodeMode = 'success';
    await retry.click();
    await ownerPage.waitForFunction(() => registrationMarker?.getLngLat().lng === 32.857);
    await ownerPage.waitForFunction(() => registrationMap && !registrationMap.isMoving());
    const marker = ownerPage.locator('#registration-map .maplibregl-marker').first();
    const box = await marker.boundingBox();
    const startX = box.x + box.width / 2, startY = box.y + box.height / 2;
    await ownerPage.mouse.move(startX, startY);
    await ownerPage.mouse.down();
    await ownerPage.mouse.move(startX + 50, startY + 35, { steps: 12 });
    await ownerPage.mouse.up();
    await ownerPage.waitForTimeout(150);
    const finalPin = await ownerPage.evaluate(() => registrationMarker.getLngLat());
    evidence.drag = { box, finalPin, manual: await ownerPage.evaluate(() => registrationManualKey), draggable: await ownerPage.evaluate(() => registrationMarker.isDraggable()) };
    assert.ok(Math.abs(finalPin.lng - 32.857) > .00001);
    assert.equal(await ownerPage.evaluate(() => collectRegistrationData().manualPinSelected), true);
    await ownerPage.screenshot({ path: resolve(results, 'v2-registration-pin.png'), fullPage: true });
    await form.locator('input[type="checkbox"]').check();
    const registerResponse = ownerPage.waitForResponse(response => response.url().endsWith('/api/auth/register'));
    await form.locator('[data-login-complete]').click();
    const registered = await registerResponse;
    assert.equal(registered.status(), 200, await registered.text());
    const body = await registered.json();
    state.id = Number(body.businessId || await sql(`SELECT TOP 1 Id FROM dbo.Businesses WHERE Name = N'${name}' ORDER BY Id DESC`));
    assert.ok(state.id > 0);
    const row = (await sql(`SELECT Latitude,Longitude,IsApproved FROM dbo.Businesses WHERE Id=${state.id}`)).split('|');
    assert.ok(Math.abs(Number(row[0]) - finalPin.lat) < .00001);
    assert.ok(Math.abs(Number(row[1]) - finalPin.lng) < .00001);
    assert.equal(row[2], '0');
    assert.equal(await markerCount(customerPage, state.id), 0);
    await adminPage.goto(base + '/auth');
    const login = await adminPage.evaluate(async () => {
      const response = await fetch('/api/auth/login', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email: 'e2e-admin@yerbulgo.test', password: 'E2E-Admin-Password-9876!' }) });
      return response.status;
    });
    assert.equal(login, 200);
    await adminPage.goto(base + `/admin/businesses/${state.id}`);
    const approve = adminPage.locator(`form[action="/admin/businesses/${state.id}/approve"] button[type="submit"]`);
    await approve.click();
    await adminPage.waitForLoadState('domcontentloaded');
    const approvedAt = Date.now();
    await customerPage.waitForFunction(id => window.yerbulMapState.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id, { timeout: 25000 });
    const syncMs = Date.now() - approvedAt;
    assert.equal(await markerCount(customerPage, state.id), 1);
    const afterPassiveView = await customerPage.evaluate(() => ({ sameMap: window.mapInstance === window.__visualOriginalMap,
      center: window.mapInstance.getCenter(), zoom: window.mapInstance.getZoom(), category: window.yerbulMapState.activeCategoryId }));
    assert.equal(afterPassiveView.sameMap, true);
    assert.equal(afterPassiveView.zoom, originalView.zoom);
    assert.equal(afterPassiveView.category, originalView.category);
    assert.ok(Math.abs(afterPassiveView.center.lng - originalView.center.lng) < .000001);
    assert.ok(Math.abs(afterPassiveView.center.lat - originalView.center.lat) < .000001);
    const sync = { passiveMs: syncMs, passiveRequests: customerListRequests.length, originalView, afterPassiveView };
    await customerPage.waitForTimeout(2200);
    await customerPage.evaluate(() => {
      window.__visualTabEvents = [];
      window.addEventListener('focus', () => window.__visualTabEvents.push('focus'));
      document.addEventListener('visibilitychange', () => window.__visualTabEvents.push('visibility:' + document.visibilityState));
    });
    const otherTab = await customer.newPage();
    await otherTab.goto(base + '/categories');
    await otherTab.bringToFront();
    sync.hiddenState = await customerPage.evaluate(() => document.visibilityState);
    const requestsBeforeTabReturn = customerListRequests.length;
    const tabReturnAt = Date.now();
    await customerPage.bringToFront();
    await customerPage.waitForFunction((count) => window.yerbulMapState?.categoryBusinesses && document.visibilityState === 'visible', requestsBeforeTabReturn);
    await customerPage.waitForTimeout(500);
    sync.tabReturnMs = Date.now() - tabReturnAt;
    sync.tabReturnTriggeredFetch = customerListRequests.length > requestsBeforeTabReturn;
    sync.tabEvents = await customerPage.evaluate(() => window.__visualTabEvents);
    if (!sync.tabReturnTriggeredFetch) {
      const beforeExplicitFocus = customerListRequests.length;
      await customerPage.evaluate(() => window.dispatchEvent(new Event('focus')));
      await customerPage.waitForTimeout(350);
      sync.dispatchedFocusTriggeredFetch = customerListRequests.length > beforeExplicitFocus;
    }
    assert.equal(await markerCount(customerPage, state.id), 1);
    await otherTab.close();
    await customerPage.locator('.map-filter-btn').filter({ hasText: 'Otel' }).first().click();
    await customerPage.waitForFunction(id => !window.yerbulMapState.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    assert.equal(await markerCount(customerPage, state.id), 0);
    await customerPage.locator('.map-filter-btn').filter({ hasText: 'Kafeler' }).first().click();
    await customerPage.waitForFunction(id => window.yerbulMapState.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    assert.equal(await markerCount(customerPage, state.id), 1);
    await customerPage.locator('.map-filter-btn').filter({ hasText: 'Tümü' }).first().click();
    await customerPage.waitForFunction(() => window.yerbulMapState.activeCategoryId === 'all');
    assert.equal(await markerCount(customerPage, state.id), 1);
    sync.filter = 'unrelated hides; matching and clear restore; one marker';
    await customerPage.goto(base + '/categories');
    await customerPage.goto(base + '/');
    await customerPage.waitForFunction(id => window.yerbulMapState?.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    sync.navigation = 'marker restored';
    await customerPage.reload();
    await customerPage.waitForFunction(id => window.yerbulMapState?.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    sync.reload = 'marker restored';
    evidence.registration = { name, id: state.id, geocodeRequests, initialPin, failedPin, finalPin, persisted: row, sync, registrationSubmissions };
    await customerPage.evaluate(id => window.focusBusinessOnMap(id), state.id);
    await customerPage.waitForTimeout(1800);
    await customerPage.screenshot({ path: resolve(results, 'v2-approved-open-map.png') });
  } finally {
    await writeFile(resolve(results, 'visual-integration.json'), JSON.stringify(evidence, null, 2));
    await Promise.all([customer.close(), owner.close(), admin.close()]);
    await browser.close();
  }
});

test('owner dashboard location and multipart images reach customer views', async () => {
  assert.ok(state.id && state.email, 'registration scenario must run first');
  const browser = await chromium.launch({ headless: true });
  const customer = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const owner = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const customerPage = await customer.newPage(), ownerPage = await owner.newPage();
  const assetPage = await browser.newPage({ viewport: { width: 150, height: 100 } });
  const coloredPng = async (color, width, height) => {
    await assetPage.setContent(`<div id="asset" style="width:${width}px;height:${height}px;background:${color}"></div>`);
    return assetPage.locator('#asset').screenshot();
  };
  const imageState = async () => {
    const parts = (await sql(`SELECT LogoPath,CoverImagePath FROM dbo.Businesses WHERE Id=${state.id}`)).split('|');
    return { logo: parts[0], cover: parts[1] };
  };
  const assertLoadedImage = async (page, path) => {
    const image = await page.evaluate(async path => {
      const img = new Image(); img.src = path;
      await img.decode();
      return { width: img.naturalWidth, height: img.naturalHeight };
    }, path);
    assert.ok(image.width > 0 && image.height > 0);
    return image;
  };
  try {
    await customerPage.goto(base);
    await customerPage.waitForFunction(id => window.yerbulMapState?.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    await customerPage.evaluate(id => window.focusBusinessOnMap(id), state.id);
    await customerPage.waitForTimeout(1500);
    const before = await customerPage.evaluate(id => window.yerbulMapState.markers.find(m => m.getElement().dataset.businessId === String(id)).getLngLat(), state.id);
    await customerPage.screenshot({ path: resolve(results, 'v3-location-before.png') });
    await ownerPage.goto(base + '/auth');
    await ownerPage.locator('[data-auth="login"]').click();
    await ownerPage.locator('.form-stack input[type="email"]').fill(state.email);
    await ownerPage.locator('.form-stack input[type="password"]').fill('Visual-Test-Password-1234!');
    const ownerLogin = ownerPage.waitForResponse(response => response.url().endsWith('/api/auth/login') && response.request().method() === 'POST');
    await ownerPage.locator('[data-login-complete]').click();
    assert.equal((await ownerLogin).status(), 200);
    await ownerPage.waitForFunction(() => localStorage.getItem('yerbul:isAuthenticated') === 'true');
    await ownerPage.waitForFunction(() => !document.querySelector('.form-stack'));
    await ownerPage.goto(base + '/business-profile');
    await ownerPage.locator('#bp-menu-address').click();
    await ownerPage.waitForFunction(() => bpMarker && bpMap && !bpMap.isMoving());
    const addressMarker = ownerPage.locator('#bp-sec-address .maplibregl-marker').first();
    const box = await addressMarker.boundingBox();
    const x = box.x + box.width / 2, y = box.y + box.height / 2;
    await ownerPage.mouse.move(x, y); await ownerPage.mouse.down();
    await ownerPage.mouse.move(x + 55, y + 35, { steps: 12 }); await ownerPage.mouse.up();
    const ownerPin = await ownerPage.evaluate(() => bpMarker.getLngLat());
    assert.ok(Math.abs(ownerPin.lng - before.lng) > .00001);
    const updateResponse = ownerPage.waitForResponse(response => response.url().endsWith('/api/businesses/me') && response.request().method() === 'PUT');
    await ownerPage.locator('#bp-sec-address button').filter({ hasText: /Kaydet/ }).click();
    const updated = await updateResponse;
    assert.equal(updated.status(), 200, await updated.text());
    const locationRow = (await sql(`SELECT Latitude,Longitude FROM dbo.Businesses WHERE Id=${state.id}`)).split('|');
    assert.ok(Math.abs(Number(locationRow[0]) - ownerPin.lat) < .00001);
    assert.ok(Math.abs(Number(locationRow[1]) - ownerPin.lng) < .00001);
    const publicData = await customerPage.evaluate(async id => (await (await fetch('/api/businesses')).json()).find(b => b.id === id), state.id);
    assert.ok(Math.abs(publicData.latitude - ownerPin.lat) < .00001);
    await customerPage.waitForFunction(({ id, lng }) => {
      const markers = window.yerbulMapState?.markers?.filter(m => m.getElement().dataset.businessId === String(id)) || [];
      return markers.length === 1 && Math.abs(markers[0].getLngLat().lng - lng) < .00001;
    }, { id: state.id, lng: ownerPin.lng }, { timeout: 25000 });
    assert.equal(await markerCount(customerPage, state.id), 1);
    await customerPage.evaluate(id => window.focusBusinessOnMap(id), state.id);
    await customerPage.waitForTimeout(1600);
    await customerPage.screenshot({ path: resolve(results, 'v3-location-after.png') });
    evidence.location = { before, ownerPin, database: locationRow, public: { latitude: publicData.latitude, longitude: publicData.longitude } };

    const firstLogo = await coloredPng('#cc3300', 64, 64);
    const firstCover = await coloredPng('#0033cc', 120, 80);
    await ownerPage.locator('#bp-menu-info').click();
    await ownerPage.locator('#bp-menu-logo').click();
    await ownerPage.locator('#bp-logo-file').setInputFiles({ name: 'logo-initial.png', mimeType: 'image/png', buffer: firstLogo });
    await ownerPage.locator('#bp-cover-file').setInputFiles({ name: 'cover-initial.png', mimeType: 'image/png', buffer: firstCover });
    await ownerPage.screenshot({ path: resolve(results, 'v4-upload-preview.png') });
    const uploads = [];
    ownerPage.on('response', response => { if (response.url().endsWith('/api/businesses/me/upload')) uploads.push(response.status()); });
    await ownerPage.locator('#bp-sec-logo button').filter({ hasText: /Kaydet/ }).click();
    await ownerPage.waitForFunction(() => !bpSaveInFlight);
    assert.deepEqual(uploads, [200, 200]);
    const firstPaths = await imageState();
    for (const path of Object.values(firstPaths)) {
      assert.match(path, /^\/uploads\/[a-f0-9-]+\.png$/);
      await stat(resolve(uploadRoot, basename(path)));
      await assertLoadedImage(customerPage, base + path);
    }
    await ownerPage.locator('#bp-logo-preview').waitFor({ state: 'visible' });
    await ownerPage.locator('#bp-cover-preview').waitFor({ state: 'visible' });
    const dashboardImages = await ownerPage.evaluate(() => ['bp-logo-preview','bp-cover-preview'].map(id => ({ id, width: document.getElementById(id).naturalWidth, height: document.getElementById(id).naturalHeight })));
    assert.ok(dashboardImages.every(img => img.width > 0 && img.height > 0));
    await customerPage.goto(base + `/business-detail?id=${state.id}`);
    await customerPage.locator('.business-detail-page h1').waitFor();
    const detailImages = await customerPage.evaluate(() => {
      const logo = document.querySelector('.business-detail-heading-row img');
      const cover = document.querySelector('.business-detail-page [style*="background-image"]');
      return { logo: { src: logo?.getAttribute('src'), width: logo?.naturalWidth, height: logo?.naturalHeight }, cover: cover ? getComputedStyle(cover).backgroundImage : null };
    });
    assert.ok(detailImages.logo.src.includes(firstPaths.logo) && detailImages.logo.width > 0);
    assert.ok(detailImages.cover.includes(firstPaths.cover));
    await customerPage.screenshot({ path: resolve(results, 'v4-customer-images-before.png') });
    await customerPage.reload();
    await customerPage.locator('.business-detail-page h1').waitFor();
    assert.ok((await customerPage.locator('.business-detail-heading-row img').getAttribute('src')).includes(firstPaths.logo));
    const replacementLogo = await coloredPng('#33aa33', 64, 64);
    const replacementCover = await coloredPng('#cc33aa', 120, 80);
    await ownerPage.locator('#bp-logo-file').setInputFiles({ name: 'logo-replacement.png', mimeType: 'image/png', buffer: replacementLogo });
    await ownerPage.locator('#bp-cover-file').setInputFiles({ name: 'cover-replacement.png', mimeType: 'image/png', buffer: replacementCover });
    await ownerPage.locator('#bp-sec-logo button').filter({ hasText: /Kaydet/ }).click();
    await ownerPage.waitForFunction(() => !bpSaveInFlight);
    assert.deepEqual(uploads, [200, 200, 200, 200]);
    const replacementPaths = await imageState();
    assert.notEqual(replacementPaths.logo, firstPaths.logo);
    assert.notEqual(replacementPaths.cover, firstPaths.cover);
    await customerPage.reload();
    await customerPage.locator('.business-detail-page h1').waitFor();
    const replacementDetail = await customerPage.evaluate(() => {
      const logo = document.querySelector('.business-detail-heading-row img');
      const cover = document.querySelector('.business-detail-page [style*="background-image"]');
      return { logo: { src: logo?.getAttribute('src'), width: logo?.naturalWidth, height: logo?.naturalHeight }, cover: cover ? getComputedStyle(cover).backgroundImage : null };
    });
    assert.ok(replacementDetail.logo.src.includes(replacementPaths.logo) && replacementDetail.logo.width > 0);
    assert.ok(replacementDetail.cover.includes(replacementPaths.cover));
    await assertLoadedImage(customerPage, base + replacementPaths.cover);
    await customerPage.screenshot({ path: resolve(results, 'v4-customer-images-after.png') });
    await customerPage.goto(base + '/categories?q=' + encodeURIComponent(state.name));
    const searchCard = customerPage.locator(`.follow-business-card a[href="/business-detail?id=${state.id}"]`);
    await searchCard.waitFor();
    const searchLogo = searchCard.locator('img');
    await searchLogo.waitFor();
    assert.ok((await searchLogo.getAttribute('src')).includes(replacementPaths.logo));
    assert.ok(await searchLogo.evaluate(img => img.complete && img.naturalWidth > 0));
    await customerPage.screenshot({ path: resolve(results, 'v4-search-result.png') });
    await searchCard.click();
    await customerPage.waitForURL(new RegExp(`business-detail\\?id=${state.id}`));
    await customerPage.locator('.business-detail-page h1').waitFor();
    await customerPage.locator('.business-detail-page button').filter({ hasText: /Haritada/ }).first().click();
    await customerPage.waitForFunction(id => window.location.pathname === '/' && window.yerbulMapState?.markers?.some(m => m.getElement().dataset.businessId === String(id)), state.id);
    assert.equal(await markerCount(customerPage, state.id), 1);
    assert.equal(await customerPage.evaluate(() => window.yerbulMapState.selectedBusinessId), String(state.id));
    await customerPage.screenshot({ path: resolve(results, 'v4-search-focus-map.png') });
    evidence.images = { uploads, firstPaths, replacementPaths, dashboardImages, detailImages, replacementDetail, searchLogoLoaded: true };
  } finally {
    await writeFile(resolve(results, 'visual-integration.json'), JSON.stringify(evidence, null, 2));
    await Promise.all([customer.close(), owner.close(), assetPage.close()]);
    await browser.close();
  }
});
