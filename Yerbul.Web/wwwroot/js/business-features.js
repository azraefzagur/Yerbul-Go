window.businessFeatures = (() => {
    const labels = { wifi: 'Wi-Fi', sockets: 'Priz', outdoor: 'Açık alan',
        accessible: 'Erişilebilirlik', pets: 'Evcil hayvan', vegan: 'Vegan seçenek' };
    const keys = Object.keys(labels);
    const t = source => window.yerbulI18n?.userText(source) || source;
    function parse(json) {
        try { return typeof json === 'string' ? JSON.parse(json) || {} : json || {}; }
        catch (_) { return {}; }
    }
    const escape = value => String(value ?? '').replace(/[&<>"']/g, char =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);
    function badges(json) {
        const values = parse(json);
        const enabled = keys.filter(key => values[key] === true);
        return enabled.length ? `<div class="business-feature-badges" aria-label="İşletme özellikleri">${enabled
            .map(key => `<span>${escape(t(labels[key]))}</span>`).join('')}
            <small>${escape(t('İşletme tarafından belirtilmiş'))}</small></div>` : '';
    }
    function filter(current = []) {
        return `<div class="business-feature-filters" role="group" aria-label="İşletme özellikleri">
            ${keys.map(key => `<button type="button" data-feature-filter="${key}" aria-pressed="${current.includes(key)}"
                class="${current.includes(key) ? 'selected' : ''}">${escape(t(labels[key]))}</button>`).join('')}</div>`;
    }
    async function mountOwner(container, amenities) {
        if (!container) return;
        const values = parse(amenities);
        container.innerHTML = `<h3>${escape(t('İşletme özellikleri'))}</h3><p>${escape(t('Belirtilmeyen özellikler arama filtresinde eşleşmez.'))}</p>
            <div class="owner-feature-grid">${keys.map(key => `<label>${escape(t(labels[key]))}
                <select data-owner-feature="${key}"><option value="">${escape(t('Belirtilmemiş'))}</option>
                <option value="true">${escape(t('Var'))}</option><option value="false">${escape(t('Yok'))}</option></select></label>`).join('')}</div>
            <button type="button" class="primary-button" data-save-features>${escape(t('Özellikleri kaydet'))}</button>
            <p data-features-status role="status"></p>`;
        container.querySelectorAll('[data-owner-feature]').forEach(select => {
            const value = values[select.dataset.ownerFeature];
            select.value = value === true ? 'true' : value === false ? 'false' : '';
        });
        container.querySelector('[data-save-features]').onclick = async event => {
            const button = event.currentTarget;
            const status = container.querySelector('[data-features-status]');
            const changes = Object.fromEntries([...container.querySelectorAll('[data-owner-feature]')]
                .map(select => [select.dataset.ownerFeature,
                    select.value === '' ? null : select.value === 'true']));
            button.disabled = true;
            status.textContent = 'Kaydediliyor…';
            try {
                const response = await fetch('/api/business-features/me', { method: 'PUT',
                    credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
                    body: JSON.stringify(changes) });
                if (!response.ok) throw new Error(t('Özellikler kaydedilemedi.'));
                const saved = await response.json();
                if (saved.updatedAt) window.bpLoadedUpdatedAt = saved.updatedAt;
                status.textContent = t('Özellikler kaydedildi.');
            } catch (error) { status.textContent = error.message; }
            finally { button.disabled = false; }
        };
    }
    return { keys, labels, parse, badges, filter, mountOwner };
})();
