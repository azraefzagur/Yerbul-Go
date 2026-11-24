const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, '../Yerbul.Web/wwwroot/js/app.js'), 'utf8');
const start = source.indexOf('function renderYeriScore(');
const end = source.indexOf('function bindGlobalActions(', start);
const context = vm.createContext({
    window: { yerbulI18n: { language: 'en' } }, userLocale: () => 'en-US',
    escapeUiHtml: value => String(value).replace(/[<>&"]/g, c => ({'<':'&lt;', '>':'&gt;', '&':'&amp;', '"':'&quot;'}[c]))
});
vm.runInContext(source.slice(start, end), context);
test('incomplete data is not rendered as a definitive recommendation score', () => {
    const html = context.renderYeriScore({ total: null, coveragePercent: 40, lowerBound: 40, upperBound: 100,
        criteria: [{ criterion: 'CampaignAdvantage', weightPercent: 40, subscore: 100, contribution: 40 },
            { criterion: 'Distance', weightPercent: 25, subscore: null, contribution: null }] });
    assert.match(html, /No definitive score/);
    assert.match(html, /Data coverage: %40/);
    assert.match(html, /Unknown/);
    assert.doesNotMatch(html, /Recommendation match: 40\/100/);
});
test('complete recommendation score is distinguished from a review rating', () => {
    const html = context.renderYeriScore({ total: 92, coveragePercent: 100, criteria: [] });
    assert.match(html, /Recommendation match: 92\/100/);
    assert.doesNotMatch(html, /No definitive score/);
});
test('unexpected criterion names cannot inject markup', () => {
    const html = context.renderYeriScore({ total: null, coveragePercent: 40, criteria: [
        { criterion: '<img src=x onerror=alert(1)>', weightPercent: 40 }
    ] });
    assert.doesNotMatch(html, /<img/);
});
