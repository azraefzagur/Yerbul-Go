window.businessPlus = (() => {
    const endpoint = () => kind === 'individual' ? '/api/user-premium/me' : '/api/business-plus/me';
    const headers = { 'X-Requested-With': 'XMLHttpRequest' };
    const text = source => window.yerbulI18n?.businessText(source, 'businessProfile') || source;
    const userText = key => window.yerbulI18n?.t(`premium.user.${key}`) || key;
    const crown = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m2.5 7 4.5 4 5-6 5 6 4.5-4-2 11h-15L2.5 7Z"/><path d="M6 21h12"/></svg>';
    let userId = null, kind = null, state = null, loading = false, sequence = 0, pending = null, expiryTimer = null, focusTimer = null, pollTimer = null;
    let publicSequence = 0;
    function badge(on, compact = false) {
        if (!on) return '';
        const label = (window.yerbulI18n?.t('premium.badgeLabel') || 'Premium üyelik')
            .replace(/[&<>"']/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);
        return `<span class="premium-badge${compact ? ' premium-badge--compact' : ''}" aria-label="${label}" title="${label}">${crown}<span>Premium</span></span>`;
    }
    const active = () => Boolean(userId && (state?.isPlus || state?.isPremium) && state.expiresAtUtc &&
        new Date(state.expiresAtUtc).getTime() > Date.now());
    const ownerSlot = (compact = false) => `<span class="premium-slot" data-premium-owner-slot data-compact="${compact}">${badge(active(), compact)}</span>`;
    const publicSlot = (id, on, compact = true) => `<span class="premium-slot" data-premium-public-id="${Number(id)}" data-compact="${compact}">${badge(Boolean(on), compact)}</span>`;
    function syncOwner() {
        document.querySelectorAll('[data-premium-owner-slot]').forEach(slot => {
            slot.innerHTML = badge(active(), slot.dataset.compact === 'true');
        });
        for (const id of ['bp-plus-content', 'user-premium-content']) {
            const panel = document.getElementById(id);
            if (panel?.dataset.premiumMounted === 'true') renderPanel(panel);
        }
    }
    function clear() {
        sequence++;
        pending?.abort();
        pending = null;
        clearTimeout(expiryTimer);
        expiryTimer = null;
        clearInterval(pollTimer);
        pollTimer = null;
        userId = null;
        kind = null;
        state = null;
        loading = false;
        syncOwner();
    }
    function identify(profile) {
        const nextKind = ['business', 'individual'].includes(profile?.accountType) ? profile.accountType : null;
        const next = nextKind ? Number(profile.userId) : null;
        if (!Number.isSafeInteger(next) || next <= 0) { clear(); return; }
        if (userId !== next || kind !== nextKind) {
            clear();
            userId = next;
            kind = nextKind;
            pollTimer = setInterval(() => {
                if (document.visibilityState === 'visible' && !pending) refresh().catch(() => {});
            }, 10000);
        }
    }
    function scheduleExpiry() {
        clearTimeout(expiryTimer);
        if (!active()) return;
        const remaining = new Date(state.expiresAtUtc).getTime() - Date.now();
        expiryTimer = setTimeout(() => {
            syncOwner();
            refresh().catch(() => {});
        }, Math.min(Math.max(remaining + 25, 1), 2147483647));
    }
    async function refresh() {
        if (!userId) return null;
        pending?.abort();
        const controller = new AbortController();
        pending = controller;
        const requestId = ++sequence, accountId = userId;
        loading = true;
        syncOwner();
        try {
            const response = await fetch(endpoint(), { credentials: 'same-origin', cache: 'no-store',
                headers, signal: controller.signal });
            if (!response.ok) throw new Error(text('Premium bilgileri yüklenemedi.'));
            const data = await response.json();
            if (requestId !== sequence || accountId !== userId) return null;
            state = data;
            loading = false;
            scheduleExpiry();
            syncOwner();
            return data;
        } catch (error) {
            if (requestId !== sequence || accountId !== userId || error.name === 'AbortError') return null;
            state = null;
            loading = false;
            syncOwner();
            throw error;
        } finally {
            if (pending === controller) pending = null;
        }
    }
    function date(value) {
        const lang = window.yerbulI18n?.language;
        return new Intl.DateTimeFormat(lang === 'ar' ? 'ar-EG' : lang === 'en' ? 'en-US' : 'tr-TR',
            { dateStyle: 'long', timeZone: 'Europe/Istanbul' }).format(new Date(value));
    }
    function renderPanel(container) {
        if (kind === 'individual') { renderIndividualPanel(container); return; }
        if (!state) {
            if (loading) container.innerHTML = `<p role="status">${text('Premium bilgileri yükleniyor…')}</p>`;
            else {
                container.innerHTML = `<p role="alert">${text('Premium bilgileri yüklenemedi.')}</p><button type="button" data-premium-retry>${text('Tekrar dene')}</button>`;
                container.querySelector('[data-premium-retry]').onclick = () => mount(container);
            }
            return;
        }
        const status = active() ? text('Premium etkin') : state.request?.status === 'pending'
            ? text('Başvuru inceleniyor') : text('Standart hesap');
        const canRequest = !active() && state.request?.status !== 'pending' &&
            state.isActive && state.isApproved;
        container.innerHTML = `<div class="premium-hero">
            <span class="premium-eyebrow">YerBulGo Premium</span>
            <h2>${text('İşletmen için Premium')}</h2>
            <p>${text('Premium üyeliği yönetici onayıyla etkinleşir. Bu aşamada ödeme alınmaz.')}</p>
            <strong class="premium-state">${status}</strong>
        </div>
        <div class="premium-grid">
            <article><span aria-hidden="true">♛</span><h3>${text('Premium rozeti')}</h3>
                <p>${text('Etkin üyelik süresince işletme kartında ve detayında Premium rozeti görünür.')}</p></article>
            <article><span aria-hidden="true">◷</span><h3>${text('Şeffaf süre')}</h3>
                <p>${text('Başlangıç ve bitiş tarihini bu panelden takip edebilirsin.')}</p></article>
        </div>
        ${active() && state.expiresAtUtc ? `<p class="premium-period">${text('Üyelik bitişi')}: <strong>${date(state.expiresAtUtc)}</strong></p>` : ''}
        ${state.request?.status === 'rejected' ? `<p class="premium-note" role="status">${text('Son başvuru reddedildi. Yeni başvuru gönderebilirsin.')}</p>` : ''}
        ${!state.isActive || !state.isApproved ? `<p class="premium-note">${text('Başvuru için işletmenin onaylı ve yayında olması gerekir.')}</p>` : ''}
        ${canRequest ? `<button type="button" class="primary-button" data-premium-request>${text('Premium başvurusu yap')}</button>` : ''}
        <p data-premium-message role="status"></p>`;
        const button = container.querySelector('[data-premium-request]');
        if (button) button.onclick = async () => {
            button.disabled = true;
            const notice = container.querySelector('[data-premium-message]');
            try {
                const response = await fetch(`${endpoint()}/request`, { method: 'POST', credentials: 'same-origin', headers });
                const result = await response.json().catch(() => ({}));
                if (!response.ok) throw new Error(result.message || text('Premium başvurusu gönderilemedi.'));
                await refresh();
            } catch (error) { notice.textContent = error.message; button.disabled = false; }
        };
    }
    function renderIndividualPanel(container) {
        if (!state) {
            if (loading) container.innerHTML = `<p role="status" data-i18n="premium.user.loading">${userText('loading')}</p>`;
            else {
                container.innerHTML = `<p role="alert" data-i18n="premium.user.error">${userText('error')}</p><button type="button" data-premium-retry data-i18n="premium.user.retry">${userText('retry')}</button>`;
                container.querySelector('[data-premium-retry]').onclick = () => mount(container);
            }
            return;
        }
        const statusKey = active() ? 'active' : state.request?.status === 'pending'
            ? 'pending' : 'standard';
        const canRequest = !active() && state.request?.status !== 'pending';
        const titleKey = statusKey === 'active' ? 'active' : statusKey === 'pending' ? 'pending' : 'standard';
        const featureIcon = paths => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
        container.innerHTML = `<div class="premium-user-page">
            <section class="premium-user-hero" aria-labelledby="premium-user-title">
                <div class="premium-user-copy">
                    <span class="premium-user-eyebrow">${crown}<span>YerBulGo Premium</span></span>
                    <h2 id="premium-user-title"><span data-i18n="premium.user.titleLead.${titleKey}">${userText(`titleLead.${titleKey}`)}</span> <em data-i18n="premium.user.titleAccent.${titleKey}">${userText(`titleAccent.${titleKey}`)}</em></h2>
                    <p data-i18n="premium.user.description">${userText('description')}</p>
                    <div class="premium-user-actions">
                        ${canRequest ? `<button type="button" class="primary-button" data-premium-request>${crown}<span data-i18n="premium.user.apply">${userText('apply')}</span></button>` : ''}
                        <a class="premium-user-features-link" href="#premium-user-benefits"><span data-i18n="premium.user.featuresLink">${userText('featuresLink')}</span><span aria-hidden="true">↗</span></a>
                    </div>
                    <div class="premium-user-status-row"><strong class="premium-state" data-i18n="premium.user.${statusKey}">${userText(statusKey)}</strong>
                        ${active() && state.expiresAtUtc ? `<span class="premium-period"><span data-i18n="premium.user.expires">${userText('expires')}</span>: <strong>${date(state.expiresAtUtc)}</strong></span>` : ''}
                    </div>
                    ${state.request?.status === 'rejected' ? `<p class="premium-note" role="status" data-i18n="premium.user.rejected">${userText('rejected')}</p>` : ''}
                    <p data-premium-message role="status"></p>
                </div>
                <img class="premium-user-hero-art" src="/assets/premium-hero-art.svg" alt="" aria-hidden="true">
            </section>
            <section class="premium-user-benefits" id="premium-user-benefits" aria-labelledby="premium-user-benefits-title">
                <h3 id="premium-user-benefits-title" data-i18n="premium.user.featuresHeading">${userText('featuresHeading')}</h3>
                <div class="premium-user-benefits-grid">
                    <article><span class="premium-user-feature-icon">${featureIcon('<path d="m12 2 1.8 5.2L19 9l-5.2 1.8L12 16l-1.8-5.2L5 9l5.2-1.8L12 2Z"/><path d="m19 16 .7 2.3L22 19l-2.3.7L19 22l-.7-2.3L16 19l2.3-.7L19 16ZM4 15l.7 1.3L6 17l-1.3.7L4 19l-.7-1.3L2 17l1.3-.7L4 15Z"/>')}</span><h4 data-i18n="premium.user.featureBadgeTitle">${userText('featureBadgeTitle')}</h4><p data-i18n="premium.user.featureBadgeText">${userText('featureBadgeText')}</p></article>
                    <article><span class="premium-user-feature-icon">${featureIcon('<path d="M6 3h12a1 1 0 0 1 1 1v17l-7-5-7 5V4a1 1 0 0 1 1-1Z"/>')}</span><h4 data-i18n="premium.user.featureStatusTitle">${userText('featureStatusTitle')}</h4><p data-i18n="premium.user.featureStatusText">${userText('featureStatusText')}</p></article>
                    <article><span class="premium-user-feature-icon">${featureIcon('<path d="M12 3a8 8 0 1 0 0 16 8 8 0 0 0 0-16Z"/><path d="m9 11 2 2 4-4M8 19v3l4-2 4 2v-3"/>')}</span><h4 data-i18n="premium.user.featureApprovalTitle">${userText('featureApprovalTitle')}</h4><p data-i18n="premium.user.featureApprovalText">${userText('featureApprovalText')}</p></article>
                    <article><span class="premium-user-feature-icon">${featureIcon('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>')}</span><h4 data-i18n="premium.user.featurePeriodTitle">${userText('featurePeriodTitle')}</h4><p data-i18n="premium.user.featurePeriodText">${userText('featurePeriodText')}</p></article>
                </div>
            </section>
        </div>`;
        const button = container.querySelector('[data-premium-request]');
        if (button) button.onclick = async () => {
            button.disabled = true;
            const notice = container.querySelector('[data-premium-message]');
            try {
                const response = await fetch(`${endpoint()}/request`, { method: 'POST', credentials: 'same-origin', headers });
                const result = await response.json().catch(() => ({}));
                if (!response.ok) throw new Error(result.message || userText('requestError'));
                await refresh();
            } catch (error) { notice.textContent = error.message; button.disabled = false; }
        };
    }
    async function mount(container) {
        if (!container) return;
        container.dataset.premiumMounted = 'true';
        container.innerHTML = kind === 'individual'
            ? `<p role="status" data-i18n="premium.user.loading">${userText('loading')}</p>`
            : `<p role="status">${text('Premium bilgileri yükleniyor…')}</p>`;
        try { await refresh(); } catch (_) { renderPanel(container); }
    }
    async function refreshPublicVisible() {
        const slots = [...document.querySelectorAll('[data-premium-public-id]')];
        if (!slots.length) return;
        const requestId = ++publicSequence;
        try {
            const response = await fetch('/api/businesses', { credentials: 'same-origin', cache: 'no-store' });
            if (!response.ok) return;
            const businesses = await response.json();
            if (requestId !== publicSequence) return;
            const plusIds = new Set(businesses.filter(item => item.isPlus).map(item => Number(item.id)));
            slots.forEach(slot => {
                slot.innerHTML = badge(plusIds.has(Number(slot.dataset.premiumPublicId)),
                    slot.dataset.compact === 'true');
            });
        } catch (_) { /* Current cards are updated on the next navigation. */ }
    }
    function focusRefresh() {
        if (document.visibilityState === 'hidden') return;
        clearTimeout(focusTimer);
        focusTimer = setTimeout(() => {
            if (userId) refresh().catch(() => {});
            refreshPublicVisible();
        }, 40);
    }
    window.addEventListener('focus', focusRefresh);
    document.addEventListener('visibilitychange', focusRefresh);
    return { identify, clear, refresh, mount, badge, ownerSlot, publicSlot, active, refreshPublicVisible };
})();
