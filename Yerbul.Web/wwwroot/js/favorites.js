// The server owns the favorites list. This cache only holds the current page's account data.
window.businessFavorites = (() => {
    let items = [];
    let loaded = false;
    let request = null;
    const url = '/api/me/favorites/businesses';
    const options = { credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } };

    async function load(force = false) {
        if (!force && loaded) return items;
        if (request) return request;
        request = (async () => {
            const response = await fetch(url, { ...options, cache: 'no-store' });
            if (!response.ok) throw new Error('Kaydedilen işletmeler yüklenemedi.');
            if (!response.headers.get('content-type')?.includes('application/json'))
                throw new Error('Sunucu güncel değil. Uygulamayı yeniden başlatıp tekrar deneyin.');
            items = await response.json();
            loaded = true;
            return items;
        })();
        try { return await request; } finally { request = null; }
    }

    async function set(id, saved) {
        const response = await fetch(`${url}/${encodeURIComponent(id)}`, {
            ...options, method: saved ? 'POST' : 'DELETE'
        });
        if (!response.ok) throw new Error('İşletme kaydı değiştirilemedi.');
        if (!response.headers.get('content-type')?.includes('application/json'))
            throw new Error('Sunucu güncel değil. Uygulamayı yeniden başlatıp tekrar deneyin.');
        await load(true);
        return items;
    }

    const legacyKey = 'yerbul:favorites';
    const escape = value => String(value ?? '').replace(/[&<>"']/g, char =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);

    function legacyItems() {
        try {
            const saved = JSON.parse(localStorage.getItem(legacyKey) || '[]');
            if (!Array.isArray(saved)) return [];
            return [...new Map(saved.filter(item => item && Number.isSafeInteger(Number(item.id)) && Number(item.id) > 0)
                .map(item => [Number(item.id), { id: Number(item.id), name: String(item.name || `İşletme #${item.id}`) }])).values()];
        } catch (_) { return []; }
    }

    function legacyPanel() {
        const old = legacyItems().filter(item => !items.some(saved => Number(saved.id) === item.id));
        if (!old.length) return '';
        return `<section class="legacy-import" aria-label="Eski işletme kayıtları">
            <h2>Tarayıcıda kayıtlı işletmeler</h2>
            <p>Bu kayıtlar eski sürümde yalnızca bu tarayıcıya kaydedilmişti. Seçtiğin hesaba aktarabilirsin.</p>
            <ul>${old.map(item => `<li>${escape(item.name)}</li>`).join('')}</ul>
            <button type="button" class="primary-button" data-import-legacy-businesses>Bu hesaba aktar</button>
            <p data-legacy-import-status role="status"></p>
        </section>`;
    }

    function bindLegacyPanel(container) {
        const button = container?.querySelector('[data-import-legacy-businesses]');
        if (!button) return;
        button.onclick = async () => {
            button.disabled = true;
            const status = container.querySelector('[data-legacy-import-status]');
            const pending = legacyItems().filter(item => !items.some(saved => Number(saved.id) === item.id));
            const failed = [];
            for (const item of pending) {
                try {
                    const response = await fetch(`${url}/${item.id}`, { ...options, method: 'POST' });
                    if (!response.ok || !response.headers.get('content-type')?.includes('application/json'))
                        throw new Error('Kayıt kabul edilmedi');
                } catch (_) { failed.push(item); }
            }
            try { await load(true); } catch (_) { status.textContent = 'Aktarım doğrulanamadı. Tekrar deneyin.'; button.disabled = false; return; }
            const remaining = legacyItems().filter(item => failed.some(error => error.id === item.id) &&
                !items.some(saved => Number(saved.id) === item.id));
            try {
                if (remaining.length) localStorage.setItem(legacyKey, JSON.stringify(remaining));
                else localStorage.removeItem(legacyKey);
            } catch (_) { /* Server state is authoritative; the next import remains idempotent. */ }
            if (typeof renderProfile === 'function') await renderProfile();
            if (remaining.length) {
                const notice = document.querySelector('[data-legacy-import-status]');
                if (notice) notice.textContent = `${remaining.length} işletme aktarılamadı. İşletme artık yayında olmayabilir.`;
            }
        };
    }

    return {
        load, set, legacyPanel, bindLegacyPanel,
        get: () => items,
        has: id => items.some(item => Number(item.id) === Number(id)),
        clear: () => { items = []; loaded = false; request = null; }
    };
})();
