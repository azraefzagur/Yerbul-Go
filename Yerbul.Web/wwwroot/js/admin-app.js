const adminLanguageTrigger = document.getElementById('admin-language-trigger');
const adminLanguageMenu = document.getElementById('admin-language-menu');
const adminThemeTrigger = document.getElementById('admin-theme-trigger');
const adminThemeMenu = document.getElementById('admin-theme-menu');
const adminI18n = window.yerbulI18n;

function syncAdminLanguage() {
    if (!adminI18n) return;
    const language = adminI18n.language;
    const code = document.getElementById('admin-language-code');
    if (code) code.textContent = language.toUpperCase();
    if (adminLanguageTrigger) adminLanguageTrigger.setAttribute('aria-label', adminI18n.t('topbar.languageButton', {
        language: adminI18n.t('language.' + language)
    }));
    adminLanguageMenu?.querySelectorAll('[data-admin-language]').forEach(option => {
        option.setAttribute('aria-checked', String(option.dataset.adminLanguage === language));
    });
    const pageTitle = document.body.dataset.adminTitleKey;
    if (pageTitle) document.title = adminI18n.t(pageTitle) + ' - ' + adminI18n.t('admin.layout.panelTitle');
    const reason = document.getElementById('rejection-reason');
    if (reason?.validity.customError) reason.setCustomValidity(adminI18n.t('admin.messages.reasonLength'));
}

document.addEventListener('yerbul:languagechange', syncAdminLanguage);

function closeAdminMenu(menu, trigger, restoreFocus = false) {
    if (menu) menu.hidden = true;
    if (trigger) {
        trigger.setAttribute('aria-expanded', 'false');
        if (restoreFocus) trigger.focus();
    }
}

adminLanguageTrigger?.addEventListener('click', () => {
    const opening = adminLanguageMenu.hidden;
    closeAdminMenu(adminThemeMenu, adminThemeTrigger);
    adminLanguageMenu.hidden = !opening;
    adminLanguageTrigger.setAttribute('aria-expanded', String(opening));
});

adminLanguageMenu?.addEventListener('click', async event => {
    const option = event.target.closest('[data-admin-language]');
    if (!option || !adminI18n) return;
    const changed = await adminI18n.setLanguage(option.dataset.adminLanguage);
    if (changed === false) window.alert(adminI18n.t('admin.layout.languageError'));
    closeAdminMenu(adminLanguageMenu, adminLanguageTrigger, true);
});

const rejectionReason = document.getElementById('rejection-reason');
rejectionReason?.addEventListener('invalid', () => {
    if (rejectionReason.validity.valueMissing || rejectionReason.validity.tooShort) {
        rejectionReason.setCustomValidity(adminI18n?.t('admin.messages.reasonLength') || 'Ret gerekçesi 1–1000 karakter olmalıdır.');
    }
});
rejectionReason?.addEventListener('input', () => rejectionReason.setCustomValidity(''));

adminI18n?.ready.then(async () => {
    let stored = null;
    try { stored = localStorage.getItem('yerbul_language'); } catch (_) { /* Use the server selection. */ }
    const preferred = ['tr', 'en', 'ar'].includes(stored) ? stored : adminI18n.language;
    if (preferred !== adminI18n.language) await adminI18n.setLanguage(preferred);
    else adminI18n.apply();
    syncAdminLanguage();
});

function adminThemePreference() {
    try {
        const stored = localStorage.getItem('yerbul_theme');
        return ['light', 'dark', 'system'].includes(stored) ? stored : 'system';
    } catch (_) { return 'system'; }
}

function applyAdminTheme(preference) {
    const effective = preference === 'system'
        ? (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light')
        : preference;
    document.documentElement.setAttribute('data-theme', effective);
    document.documentElement.setAttribute('data-theme-preference', preference);
    document.documentElement.style.colorScheme = effective;
    const selected = adminThemeMenu?.querySelector('[data-admin-theme="' + preference + '"]');
    const icon = document.getElementById('admin-theme-icon');
    if (icon && selected) icon.innerHTML = selected.querySelector('svg').outerHTML;
    adminThemeMenu?.querySelectorAll('[data-admin-theme]').forEach(option => {
        const active = option.dataset.adminTheme === preference;
        option.classList.toggle('active', active);
        option.setAttribute('aria-checked', String(active));
    });
    if (adminThemeTrigger) {
        adminThemeTrigger.dataset.i18nTitle = 'topbar.themeTitle.' + preference;
        adminThemeTrigger.title = adminI18n?.t(adminThemeTrigger.dataset.i18nTitle) || preference;
    }
}

adminThemeTrigger?.addEventListener('click', () => {
    const opening = adminThemeMenu.hidden;
    closeAdminMenu(adminLanguageMenu, adminLanguageTrigger);
    adminThemeMenu.hidden = !opening;
    adminThemeTrigger.setAttribute('aria-expanded', String(opening));
});

adminThemeMenu?.addEventListener('click', event => {
    const option = event.target.closest('[data-admin-theme]');
    if (!option) return;
    const preference = option.dataset.adminTheme;
    try { localStorage.setItem('yerbul_theme', preference); } catch (_) { /* Apply to this page. */ }
    applyAdminTheme(preference);
    closeAdminMenu(adminThemeMenu, adminThemeTrigger, true);
});

document.addEventListener('click', event => {
    if (adminLanguageMenu && !adminLanguageMenu.hidden && !adminLanguageMenu.contains(event.target) && !adminLanguageTrigger?.contains(event.target))
        closeAdminMenu(adminLanguageMenu, adminLanguageTrigger);
    if (adminThemeMenu && !adminThemeMenu.hidden && !adminThemeMenu.contains(event.target) && !adminThemeTrigger?.contains(event.target))
        closeAdminMenu(adminThemeMenu, adminThemeTrigger);
});

document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    if (adminLanguageMenu && !adminLanguageMenu.hidden) closeAdminMenu(adminLanguageMenu, adminLanguageTrigger, true);
    if (adminThemeMenu && !adminThemeMenu.hidden) closeAdminMenu(adminThemeMenu, adminThemeTrigger, true);
});

window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
    if (adminThemePreference() === 'system') applyAdminTheme('system');
});
applyAdminTheme(adminThemePreference());

document.getElementById('admin-logout')?.addEventListener('click', async () => {
    const response = await fetch('/api/auth/logout', {
        method: 'POST', credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' }
    });
    if (response.ok) {
        localStorage.removeItem('yerbul:isAuthenticated');
        window.location.assign('/auth');
    } else {
        window.alert(adminI18n?.t('admin.layout.logoutError') || 'Çıkış işlemi tamamlanamadı. Lütfen tekrar deneyin.');
    }
});
