(function (global) {
    'use strict';

    const supported = ['tr', 'en', 'ar'];
    const storageKey = 'yerbul_language';
    const catalogs = Object.create(null);
    const loading = Object.create(null);
    const warned = new Set();
    const originalUserText = new WeakMap();
    const businessPatterns = [
        [/^(\d+) takipçi$/, 'followers', ['count']],
        [/^(\d+) ürün$/, 'products', ['count']],
        [/^(\d+) kategori$/, 'categories', ['count']],
        [/^(\d+) dosya seçildi$/, 'filesSelected', ['count']],
        [/^(Aktif Kampanyalar|Yaklaşan Kampanyalar|Biten Kampanyalar) \((\d+)\)$/, 'campaignCount', ['label', 'count']]
    ];
    const userPatterns = [
        [/^(\d+) kategori seçildi$/, 'selectedCategories', ['count']],
        [/^(\d+) takipçi$/, 'followers', ['count']],
        [/^Sayfa (\d+) \/ (\d+)$/, 'page', ['page', 'total']],
        [/^"(.+)" Sonuçları$/, 'searchResults', ['query']],
        [/^(\d+) gün kaldı$/, 'daysLeft', ['count']],
        [/^(\d+) ziyaret$/, 'visits', ['count']],
        [/^(\d+(?:[.,]\d+)?)% Uyum$/, 'match', ['score']]
    ];
    const isDevelopment = ['localhost', '127.0.0.1', '[::1]'].includes(global.location.hostname);
    let language = 'tr';
    let changeSequence = 0;

    function warn(message) {
        if (isDevelopment && !warned.has(message)) {
            warned.add(message);
            console.warn('[i18n] ' + message);
        }
    }

    function lookup(catalog, key) {
        return key.split('.').reduce((value, segment) =>
            value && Object.prototype.hasOwnProperty.call(value, segment) ? value[segment] : undefined, catalog);
    }

    async function load(code) {
        if (catalogs[code]) return catalogs[code];
        if (!loading[code]) {
            loading[code] = fetch('/i18n/' + code + '.json', { cache: 'no-cache' })
                .then(response => {
                    if (!response.ok) throw new Error('HTTP ' + response.status);
                    return response.json();
                })
                .then(catalog => {
                    if (!catalog || typeof catalog !== 'object' || Array.isArray(catalog)) {
                        throw new Error('Invalid translation catalog');
                    }
                    catalogs[code] = catalog;
                    return catalog;
                })
                .finally(() => { delete loading[code]; });
        }
        return loading[code];
    }

    function t(key, params = {}) {
        let value = lookup(catalogs[language], key);
        if (typeof value !== 'string') {
            if (language !== 'tr') warn('Missing ' + language + ' translation: ' + key);
            value = lookup(catalogs.tr, key);
        }
        if (typeof value !== 'string') {
            warn('Missing Turkish translation: ' + key);
            return key;
        }
        return value.replace(/\{([A-Za-z0-9_]+)\}/g, (match, name) =>
            Object.prototype.hasOwnProperty.call(params, name) ? String(params[name]) : match);
    }

    function textLanguage(key) {
        return typeof lookup(catalogs[language], key) === 'string' ? language : 'tr';
    }

    function userText(source) {
        const turkish = catalogs.tr?.userUi;
        if (turkish && Object.prototype.hasOwnProperty.call(turkish, source)) {
            const translated = catalogs[language]?.userUi?.[source];
            if (typeof translated === 'string') return translated;
            if (language !== 'tr') warn('Missing ' + language + ' user UI translation: ' + source);
            return turkish[source];
        }
        for (const [regex, key, names] of userPatterns) {
            const match = source.match(regex);
            if (!match) continue;
            let template = catalogs[language]?.userDynamic?.[key];
            if (!template) {
                if (language !== 'tr') warn('Missing ' + language + ' user UI pattern: ' + key);
                template = catalogs.tr?.userDynamic?.[key];
            }
            if (!template) return null;
            return template.replace(/\{(\w+)\}/g, (_, name) => match[names.indexOf(name) + 1] ?? '');
        }
        return null;
    }

    function userTextLanguage(source) {
        if (typeof catalogs[language]?.userUi?.[source] === 'string') return language;
        const pattern = userPatterns.find(([regex]) => regex.test(source));
        if (pattern && typeof catalogs[language]?.userDynamic?.[pattern[1]] === 'string') return language;
        return 'tr';
    }

    function isUserPage() {
        const path = global.location.pathname.toLowerCase();
        if (path === '/' || path === '/index.html') {
            return Boolean(document.querySelector('.home-shell')) &&
                global.profileCache?.profileData?.accountType !== 'business';
        }
        if (path === '/profile' || path === '/profile.html') {
            return global.profileCache?.profileData?.accountType !== 'business';
        }
        return ['/auth', '/auth.html', '/categories', '/categories.html', '/business-detail',
            '/business-detail.html', '/campaigns', '/campaigns.html', '/profile', '/profile.html',
            '/ai-chat', '/ai-chat.html', '/reset-password', '/verify-email'].includes(path);
    }

    function businessGroup() {
        const path = global.location.pathname.toLowerCase();
        if (path === '/' || path === '/index.html') {
            return global.profileCache?.profileData?.accountType === 'business' &&
                document.querySelector('.dashboard-wrapper') ? 'business' : null;
        }
        if (path === '/menu' || path === '/menu.html') return 'menu';
        if (path === '/business-campaigns' || path === '/business-campaigns.html') return 'businessCampaigns';
        if (path === '/business-profile' || path === '/business-profile.html') return 'businessProfile';
        return null;
    }

    function businessText(source, group = businessGroup()) {
        if (!group || typeof source !== 'string') return null;
        const locale = language === 'ar' ? 'ar-EG-u-nu-latn' : language === 'en' ? 'en-US' : 'tr-TR';
        for (const name of [group, 'business', 'userUi']) {
            if (!Object.prototype.hasOwnProperty.call(catalogs.tr?.[name] || {}, source)) continue;
            const value = catalogs[language]?.[name]?.[source];
            if (typeof value === 'string') return value;
            if (language !== 'tr') warn('Missing ' + language + ' business translation: ' + name + '.' + source);
            return catalogs.tr[name][source];
        }
        for (const [regex, key, names] of businessPatterns) {
            const match = source.match(regex);
            if (!match) continue;
            const template = catalogs[language]?.businessDynamic?.[key] || catalogs.tr?.businessDynamic?.[key];
            if (!template) return null;
            const values = Object.fromEntries(names.map((name, index) => [name,
                name === 'label' ? businessText(match[index + 1], group) || match[index + 1] :
                    new Intl.NumberFormat(locale).format(Number(match[index + 1]))]));
            return template.replace(/\{(\w+)\}/g, (_, name) => values[name] ?? '');
        }
        return null;
    }

    function applyBusinessUi(root = document.body) {
        const group = businessGroup();
        if (!root || !group) return;
        const locale = language === 'ar' ? 'ar-EG-u-nu-latn' : language === 'en' ? 'en-US' : 'tr-TR';
        root.querySelectorAll?.('[data-business-source]').forEach(node => {
            const translated = businessText(node.dataset.businessSource, group);
            if (translated && node.textContent !== translated) node.textContent = translated;
            node.lang = language;
            if (language === 'ar') node.dir = 'rtl';
            else node.removeAttribute('dir');
        });
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        while (walker.nextNode()) {
            const node = walker.currentNode;
            const parent = node.parentElement;
            if (!parent || parent.closest('script, style, [data-i18n], [data-business-source], [data-user-content], [contenteditable], .chat-scroll .message, .campaign-title, .campaign-desc, .business-name')) continue;
            const raw = originalUserText.get(node) ?? node.nodeValue;
            const source = raw.trim();
            const translated = businessText(source, group);
            if (translated === null) continue;
            originalUserText.set(node, raw);
            const next = raw.replace(source, translated);
            if (node.nodeValue !== next) node.nodeValue = next;
            if (parent.childElementCount === 0) {
                parent.lang = language;
                if (language === 'ar') parent.dir = 'rtl';
                else parent.removeAttribute('dir');
            }
        }
        root.querySelectorAll?.('[placeholder], [title], [aria-label]').forEach(node => {
            if (node.closest('[data-user-content]')) return;
            for (const attr of ['placeholder', 'title', 'aria-label']) {
                const key = 'i18nOriginal' + attr.replace(/-([a-z])/g, (_, c) => c.toUpperCase()).replace(/^./, c => c.toUpperCase());
                const source = node.dataset[key] || node.getAttribute(attr);
                const translated = source && businessText(source, group);
                if (translated === null) continue;
                node.dataset[key] = source;
                if (node.getAttribute(attr) !== translated) node.setAttribute(attr, translated);
                if (attr === 'placeholder') node.setAttribute('lang', language);
            }
        });
        root.querySelectorAll?.('[data-business-number], [data-business-date]').forEach(node => {
            if (node.dataset.businessNumber !== undefined) {
                const formatted = new Intl.NumberFormat(locale).format(Number(node.dataset.businessNumber));
                if (node.textContent !== formatted) node.textContent = formatted;
            } else {
                const date = new Date(node.dataset.businessDate);
                if (!Number.isNaN(date.getTime())) {
                    const formatted = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric' }).format(date);
                    if (node.textContent !== formatted) node.textContent = formatted;
                }
            }
            node.dir = 'ltr';
        });
    }

    function applyUserUi(root = document.body) {
        if (!root || !isUserPage()) return;
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        while (walker.nextNode()) {
            const node = walker.currentNode;
            const parent = node.parentElement;
            if (!parent || parent.closest('script, style, [data-i18n], [data-user-content], [contenteditable], .campaign-title, .campaign-desc, .business-name, .follow-business-copy strong, .business-detail-page h1, .favorite-item h3, .frequent-modal-card-name')) continue;
            const raw = originalUserText.get(node) ?? node.nodeValue;
            const source = raw.trim();
            const translated = userText(source);
            if (translated === null) continue;
            originalUserText.set(node, raw);
            const next = raw.replace(source, translated);
            if (node.nodeValue !== next) node.nodeValue = next;
            if (parent.childElementCount === 0) {
                parent.lang = userTextLanguage(source);
                if (parent.lang === 'ar') parent.dir = 'rtl';
                else parent.removeAttribute('dir');
            }
        }
        root.querySelectorAll?.('[placeholder], [title], [aria-label], option').forEach(node => {
            if (node.closest('[data-user-content], .frequent-modal-card-name')) return;
            for (const attr of ['placeholder', 'title', 'aria-label']) {
                const source = node.dataset['i18nOriginal' + attr.replace(/-([a-z])/g, (_, c) => c.toUpperCase()).replace(/^./, c => c.toUpperCase())]
                    || node.getAttribute(attr);
                if (!source) continue;
                const translated = userText(source);
                if (translated === null) continue;
                const dataKey = 'i18nOriginal' + attr.replace(/-([a-z])/g, (_, c) => c.toUpperCase()).replace(/^./, c => c.toUpperCase());
                node.dataset[dataKey] = source;
                if (node.getAttribute(attr) !== translated) node.setAttribute(attr, translated);
            }
        });
        root.querySelectorAll?.('[data-user-remaining], [data-user-visit-count]').forEach(node => {
            node.lang = language;
            if (language === 'ar') node.dir = 'rtl';
            else node.removeAttribute('dir');
        });
    }

    function apply(root = document) {
        const selector = '[data-i18n], [data-i18n-title], [data-i18n-aria-label], [data-i18n-placeholder]';
        const nodes = [];
        if (root.nodeType === 1 && root.matches(selector)) nodes.push(root);
        root.querySelectorAll(selector).forEach(node => nodes.push(node));
        nodes.forEach(node => {
            if (node.dataset.i18n) {
                node.textContent = t(node.dataset.i18n);
                node.lang = textLanguage(node.dataset.i18n);
                if (node.lang === 'ar') node.dir = 'rtl';
                else node.removeAttribute('dir');
            }
            if (node.dataset.i18nTitle) node.title = t(node.dataset.i18nTitle);
            if (node.dataset.i18nAriaLabel) node.setAttribute('aria-label', t(node.dataset.i18nAriaLabel));
            if (node.dataset.i18nPlaceholder) node.setAttribute('placeholder', t(node.dataset.i18nPlaceholder));
        });
        applyUserUi(root.nodeType === 9 ? document.body : root);
        applyBusinessUi(root.nodeType === 9 ? document.body : root);
        if (document.body.classList.contains('admin-body')) {
            const locale = language === 'ar' ? 'ar-EG-u-nu-latn' : language === 'en' ? 'en-US' : 'tr-TR';
            document.querySelectorAll('[data-admin-number]').forEach(node => {
                const value = Number(node.dataset.adminNumber);
                if (Number.isFinite(value)) node.textContent = new Intl.NumberFormat(locale).format(value);
            });
            document.querySelectorAll('[data-admin-date]').forEach(node => {
                const date = new Date(node.dataset.adminDate);
                if (!Number.isNaN(date.getTime())) node.textContent = new Intl.DateTimeFormat(locale, {
                    day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit',
                    hour12: false, timeZone: 'UTC', calendar: 'gregory'
                }).format(date);
            });
        }
    }

    function setDocumentLanguage() {
        document.documentElement.lang = language;
        document.documentElement.dir = 'ltr';
    }

    function persistLanguageCookie() {
        try {
            document.cookie = 'yerbul_language=' + language + '; Path=/; Max-Age=31536000; SameSite=Lax' +
                (global.location.protocol === 'https:' ? '; Secure' : '');
        } catch (_) { /* Client translation still works when cookies are unavailable. */ }
    }

    async function setLanguage(code) {
        if (!supported.includes(code)) return false;
        const sequence = ++changeSequence;
        try {
            await load(code);
        } catch (error) {
            warn('Could not load ' + code + ' catalog: ' + error.message);
            return false;
        }
        if (sequence !== changeSequence) return null;
        language = code;
        try { global.localStorage.setItem(storageKey, code); } catch (_) { /* Storage may be unavailable. */ }
        setDocumentLanguage();
        persistLanguageCookie();
        apply();
        document.dispatchEvent(new CustomEvent('yerbul:languagechange', { detail: { language: code } }));
        return true;
    }

    async function initialize() {
        let saved = 'tr';
        try {
            const stored = global.localStorage.getItem(storageKey);
            if (supported.includes(stored)) saved = stored;
            else {
                const cookie = document.cookie.match(/(?:^|;\s*)yerbul_language=(tr|en|ar)(?:;|$)/);
                if (cookie) saved = cookie[1];
            }
        } catch (_) { /* Use Turkish when storage is unavailable. */ }
        try {
            await load('tr');
            if (saved !== 'tr') await load(saved);
            language = saved;
        } catch (error) {
            warn('Could not load translation catalog: ' + error.message);
            language = 'tr';
        }
        setDocumentLanguage();
        persistLanguageCookie();
        return language;
    }

    const ready = initialize();
    const observer = new MutationObserver(records => {
        if (!isUserPage() && !businessGroup()) return;
        for (const record of records) {
            if (record.type === 'characterData') {
                const node = record.target;
                const original = originalUserText.get(node);
                if (original !== undefined) {
                    const source = original.trim();
                    const expected = original.replace(source, (isUserPage() ? userText(source) : businessText(source)) ?? source);
                    if (node.nodeValue !== expected) originalUserText.delete(node);
                }
            }
        }
        if (isUserPage()) applyUserUi();
        else applyBusinessUi();
    });
    document.addEventListener('DOMContentLoaded', () => observer.observe(document.body, {
        childList: true, characterData: true, subtree: true
    }));
    global.yerbulI18n = {
        ready,
        t,
        textLanguage,
        apply,
        userText,
        isUserPage,
        businessText,
        businessGroup,
        setLanguage,
        get language() { return language; },
        supportedLanguages: supported.slice()
    };
})(window);
