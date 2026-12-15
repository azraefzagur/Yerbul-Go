const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

const root = path.join(__dirname, '..', 'Yerbul.Web', 'wwwroot', 'js');
function storage(initial = {}) {
    const values = new Map(Object.entries(initial));
    return {
        getItem: key => values.get(key) ?? null,
        setItem: (key, value) => values.set(key, String(value)),
        removeItem: key => values.delete(key)
    };
}

test('old browser favorites require an explicit click before account import', async () => {
    const localStorage = storage({ 'yerbul:favorites': JSON.stringify([
        { id: 19, name: 'Ferah Kafe' }, { id: 19, name: 'Ferah Kafe' }
    ]) });
    const calls = [];
    let profileRenders = 0;
    const context = {
        window: {}, localStorage, document: { querySelector: () => null },
        fetch: async (url, options = {}) => {
            calls.push(`${options.method || 'GET'} ${url}`);
            return { ok: true, headers: { get: () => 'application/json' },
                json: async () => calls.length === 1 ? [] : [{ id: 19, name: 'Ferah Kafe' }] };
        },
        renderProfile: async () => { profileRenders++; }
    };
    vm.runInNewContext(fs.readFileSync(path.join(root, 'favorites.js'), 'utf8'), context);
    await context.window.businessFavorites.load();
    assert.match(context.window.businessFavorites.legacyPanel(), /Ferah Kafe/);
    assert.deepEqual(calls, ['GET /api/me/favorites/businesses']);
    const button = { disabled: false };
    const status = { textContent: '' };
    const container = { querySelector: selector => selector === '[data-import-legacy-businesses]' ? button : status };
    context.window.businessFavorites.bindLegacyPanel(container);
    await button.onclick();
    assert.equal(calls.filter(call => call === 'POST /api/me/favorites/businesses/19').length, 1);
    assert.equal(localStorage.getItem('yerbul:favorites'), null);
    assert.equal(profileRenders, 1);
});

test('failed favorite import keeps the old browser record', async () => {
    const localStorage = storage({ 'yerbul:favorites': JSON.stringify([{ id: 25, name: 'File Market' }]) });
    const context = {
        window: {}, localStorage, document: { querySelector: () => null },
        fetch: async (url, options = {}) => options.method === 'POST'
            ? { ok: false, headers: { get: () => 'application/json' } }
            : { ok: true, headers: { get: () => 'application/json' }, json: async () => [] },
        renderProfile: async () => {}
    };
    vm.runInNewContext(fs.readFileSync(path.join(root, 'favorites.js'), 'utf8'), context);
    await context.window.businessFavorites.load();
    const button = { disabled: false };
    const status = { textContent: '' };
    context.window.businessFavorites.bindLegacyPanel({ querySelector: selector =>
        selector === '[data-import-legacy-businesses]' ? button : status });
    await button.onclick();
    assert.match(localStorage.getItem('yerbul:favorites'), /File Market/);
});

test('old route is shown for review without saving it automatically', async () => {
    const localStorage = storage({ saved_yeri_plan: JSON.stringify([
        { id: 19, name: 'Ferah Kafe' }, { id: 25, name: 'File Market' }
    ]) });
    const calls = [];
    const context = {
        window: {}, localStorage,
        fetch: async (url, options = {}) => {
            calls.push(`${options.method || 'GET'} ${url}`);
            return { ok: true, status: 200, headers: { get: () => 'application/json' }, json: async () => [] };
        }
    };
    vm.runInNewContext(fs.readFileSync(path.join(root, 'saved-routes.js'), 'utf8'), context);
    const container = {
        innerHTML: '',
        querySelector: () => ({}),
        querySelectorAll: () => []
    };
    await context.window.savedRoutes.list(container);
    assert.match(container.innerHTML, /Ferah Kafe/);
    assert.match(container.innerHTML, /Planı aç ve bu hesaba kaydet/);
    assert.deepEqual(calls, ['GET /api/me/routes']);
    assert.notEqual(localStorage.getItem('saved_yeri_plan'), null);
});
