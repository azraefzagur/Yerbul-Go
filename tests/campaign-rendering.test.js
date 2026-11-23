const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '..', 'Yerbul.Web', 'wwwroot', 'js', 'app.js'), 'utf8');

function section(start, end) {
    const from = source.indexOf(start);
    const to = source.indexOf(end, from);
    assert.ok(from >= 0 && to > from, `Missing application section: ${start}`);
    return source.slice(from, to);
}

function renderingContext() {
    let detailHtml = '';
    let formHtml = '';
    const document = {
        body: { style: {}, appendChild() {} },
        createElement() {
            return {
                style: {},
                set innerHTML(value) { detailHtml = value; },
                querySelector() { return { addEventListener() {} }; },
                addEventListener() {}
            };
        },
        addEventListener() {}
    };
    const context = vm.createContext({
        URL,
        document,
        window: { location: { origin: 'https://yerbul.test' }, yerbulI18n: { language: 'tr' } },
        icons: { target: '●' },
        uiSource: value => value,
        uiText: (_key, fallback) => fallback,
        createModalLayout: (_title, html) => { formHtml = html; },
        myCampaigns: []
    });
    vm.runInContext([
        section('function userLocale()', 'function topbarText('),
        section('function getRemainingTimeText(', "document.addEventListener('yerbul:languagechange'"),
        section('function ownerCampaignStatus(', 'async function fetchMyCampaigns('),
        section('function renderCampaignCard(', 'window.focusBusinessOnMap ='),
        section('function showCampaignDetail(', 'function route()'),
        section('function openCampaignFormModal(', 'async function submitCampaignForm(')
    ].join('\n'), context);
    return { context, getDetailHtml: () => detailHtml, getFormHtml: () => formHtml };
}

const attack = '<img src=x onerror=alert(1)>';
const campaign = {
    id: 7,
    businessId: 3,
    title: attack,
    description: attack,
    businessName: attack,
    category: attack,
    discountLabel: attack,
    distance: attack,
    conditions: attack,
    address: attack,
    imageUrl: 'https://images.unsplash.com/photo?fit=crop&w=500',
    startDate: '2026-11-01',
    endDate: '2026-12-31'
};

test('public card and detail render campaign text as text, with valid image retained', () => {
    const app = renderingContext();
    const card = app.context.renderCampaignCard(campaign);
    app.context.showCampaignDetail(campaign);
    const detail = app.getDetailHtml();
    for (const html of [card, detail]) {
        assert.ok(html.includes('&lt;img src=x onerror=alert(1)&gt;'));
        assert.ok(!html.includes(attack));
    }
    assert.ok(card.includes("url('https://images.unsplash.com/photo?fit=crop&amp;w=500')"));
});

test('campaign image URLs cannot break out of the CSS URL or HTML attribute', () => {
    const app = renderingContext();
    for (const imageUrl of ["https://example.com/a');color:red;/*", 'javascript:alert(1)', '//evil.test/a']) {
        const card = app.context.renderCampaignCard({ ...campaign, imageUrl });
        assert.ok(card.includes("background-image: url('')"));
        assert.ok(!card.includes(imageUrl));
    }
    assert.equal(app.context.safeCampaignImageUrl('/uploads/campaigns/photo.webp'), 'https://yerbul.test/uploads/campaigns/photo.webp');
});

test('business campaign edit form keeps malicious input in field values', () => {
    const app = renderingContext();
    app.context.myCampaigns = [{
        ...campaign,
        title: 'Title" autofocus onfocus="alert(1)',
        description: '</textarea>' + attack,
        badgeText: 'Badge" onmouseover="alert(1)'
    }];
    app.context.openCampaignFormModal(7);
    const html = app.getFormHtml();
    assert.ok(html.includes('Title&quot; autofocus onfocus=&quot;alert(1)'));
    assert.ok(html.includes('&lt;/textarea&gt;&lt;img src=x onerror=alert(1)&gt;'));
    assert.ok(html.includes('Badge&quot; onmouseover=&quot;alert(1)'));
    assert.ok(!html.includes('</textarea>' + attack));
});

test('legacy drafts and paused campaigns are unchecked in the publication form', () => {
    const app = renderingContext();
    for (const [publicationStatus, isActive, expectedChecked] of [
        ['draft', true, false],
        ['published', false, false],
        ['published', true, true]
    ]) {
        app.context.myCampaigns = [{ ...campaign, publicationStatus, isActive }];
        app.context.openCampaignFormModal(7);
        assert.equal(/id="isActiveCheck" checked/.test(app.getFormHtml()), expectedChecked);
    }
    assert.equal(app.context.ownerCampaignStatus('Draft').label, 'Taslak');
    assert.equal(app.context.ownerCampaignStatus('Passive').label, 'Pasif');
});
