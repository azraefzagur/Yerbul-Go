const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, '..', 'Yerbul.Web', 'wwwroot', 'js', 'business-plus.js'), 'utf8');

function harness(replies) {
    const windowEvents = {}, documentEvents = {}, timers = [], intervals = [];
    const slots = [{ dataset: { compact: 'true' }, innerHTML: '' }];
    const publicSlots = [];
    const panel = { dataset: {}, innerHTML: '', querySelector: () => ({ disabled: false, textContent: '' }) };
    const calls = [];
    const context = {
        window: { yerbulI18n: { language: 'tr', businessText: value => value,
            t: key => key === 'premium.badgeLabel' ? 'Premium üyelik' : key },
            addEventListener: (name, callback) => { windowEvents[name] = callback; } },
        document: { visibilityState: 'visible',
            addEventListener: (name, callback) => { documentEvents[name] = callback; },
            querySelectorAll: selector => selector === '[data-premium-owner-slot]' ? slots :
                selector === '[data-premium-public-id]' ? publicSlots : [],
            getElementById: () => null },
        fetch: async (url, options = {}) => {
            calls.push([url, options]);
            const reply = replies.shift();
            return { ok: true, json: async () => reply };
        },
        AbortController, Date, Intl,
        setTimeout: callback => { timers.push(callback); return timers.length; },
        clearTimeout: () => {},
        setInterval: callback => { intervals.push(callback); return intervals.length; },
        clearInterval: () => {}
    };
    vm.runInNewContext(source, context);
    return { plus: context.window.businessPlus, slots, publicSlots, panel, calls, timers, intervals, windowEvents, documentEvents };
}

const active = (id = 19) => ({ id, isPlus: true, isActive: true, isApproved: true,
    expiresAtUtc: '2099-12-29T12:00:00Z', request: { status: 'approved' } });
const standard = (id = 19) => ({ id, isPlus: false, isActive: true, isApproved: true, request: null });

test('standard owner has no badge; next navigation refresh shows newly assigned Premium', async () => {
    const h = harness([standard(), active()]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    assert.equal(h.plus.active(), false);
    assert.equal(h.slots[0].innerHTML, '');
    await h.plus.refresh();
    assert.equal(h.plus.active(), true);
    assert.match(h.slots[0].innerHTML, /Premium/);
    assert.equal(h.calls.length, 2);
    assert(h.calls.every(([url, options]) => url === '/api/business-plus/me' && options.cache === 'no-store'));
});

test('focus refresh removes a cancelled membership without a page reload', async () => {
    const h = harness([active(), standard()]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    assert.match(h.slots[0].innerHTML, /Premium/);
    h.windowEvents.focus();
    await h.timers.at(-1)();
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(h.plus.active(), false);
    assert.equal(h.slots[0].innerHTML, '');
});

test('visible owner tab detects a new assignment without focus or navigation', async () => {
    const h = harness([standard(), active()]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    assert.equal(h.slots[0].innerHTML, '');
    await h.intervals[0]();
    await new Promise(resolve => setImmediate(resolve));
    assert.match(h.slots[0].innerHTML, /Premium/);
    assert.equal(h.calls.length, 2);
});

test('visible owner tab removes a revoked badge on its next server check', async () => {
    const h = harness([active(), standard()]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    assert.match(h.slots[0].innerHTML, /Premium/);
    await h.intervals[0]();
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(h.slots[0].innerHTML, '');
});

test('account switch and sign-out clear the previous owner badge immediately', async () => {
    const h = harness([active(), standard(25)]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    h.plus.identify({ accountType: 'business', userId: 9 });
    assert.equal(h.slots[0].innerHTML, '');
    await h.plus.refresh();
    assert.equal(h.slots[0].innerHTML, '');
    h.plus.clear();
    assert.equal(h.plus.ownerSlot(true).includes('premium-badge'), false);
});

test('expired server membership is never shown as active', async () => {
    const h = harness([{ ...active(), expiresAtUtc: '2020-01-01T00:00:00Z' }]);
    h.plus.identify({ accountType: 'business', userId: 4 });
    await h.plus.refresh();
    assert.equal(h.plus.active(), false);
    assert.equal(h.slots[0].innerHTML, '');
});

test('shared badge renderer uses compact gold component with an accessible label', () => {
    const h = harness([]);
    const markup = h.plus.publicSlot(19, true);
    assert.match(markup, /data-premium-public-id="19"/);
    assert.match(markup, /premium-badge--compact/);
    assert.match(markup, /aria-label="Premium üyelik"/);
    assert.doesNotMatch(h.plus.publicSlot(25, false), /premium-badge/);
});

test('returning to a tab updates public cards from one batch request', async () => {
    const h = harness([[{ id: 19, isPlus: false }, { id: 25, isPlus: true }]]);
    h.publicSlots.push(
        { dataset: { premiumPublicId: '19', compact: 'true' }, innerHTML: h.plus.badge(true, true) },
        { dataset: { premiumPublicId: '25', compact: 'true' }, innerHTML: '' }
    );
    await h.plus.refreshPublicVisible();
    assert.equal(h.publicSlots[0].innerHTML, '');
    assert.match(h.publicSlots[1].innerHTML, /Premium/);
    assert.equal(h.calls.length, 1);
    assert.equal(h.calls[0][0], '/api/businesses');
    assert.equal(h.calls[0][1].cache, 'no-store');
});

test('individual Premium uses its own endpoint and cannot carry over to a business account', async () => {
    const h = harness([
        { isPremium: true, expiresAtUtc: '2099-12-29T12:00:00Z' },
        standard()
    ]);
    h.plus.identify({ accountType: 'individual', userId: 6 });
    await h.plus.refresh();
    assert.equal(h.plus.active(), true);
    assert.match(h.slots[0].innerHTML, /Premium/);
    assert.equal(h.calls[0][0], '/api/user-premium/me');
    h.plus.identify({ accountType: 'business', userId: 6 });
    assert.equal(h.slots[0].innerHTML, '');
    await h.plus.refresh();
    assert.equal(h.calls[1][0], '/api/business-plus/me');
    assert.equal(h.plus.active(), false);
});
