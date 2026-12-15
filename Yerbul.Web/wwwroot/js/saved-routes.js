window.savedRoutes = (() => {
    let editor = null;
    const escape = value => String(value ?? '').replace(/[&<>"']/g, char =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);
    const legacyKey = 'saved_yeri_plan';
    function legacyStops() {
        try {
            const saved = JSON.parse(localStorage.getItem(legacyKey) || 'null');
            if (!Array.isArray(saved)) return [];
            return saved.filter(item => item && Number.isSafeInteger(Number(item.id ?? item.businessId)) &&
                Number(item.id ?? item.businessId) > 0).map(item => ({ ...item,
                    id: Number(item.id ?? item.businessId), name: String(item.name || `İşletme #${item.id ?? item.businessId}`) }));
        } catch (_) { return []; }
    }
    function legacyPanel() {
        const stops = legacyStops();
        if (!stops.length) return '';
        return `<section class="legacy-import" aria-label="Eski rota planı">
            <h2>Tarayıcıda kayıtlı eski plan</h2>
            <p>Bu plan eski sürümde yalnızca bu tarayıcıya kaydedilmişti. Duraklarını kontrol edip hesabına kaydedebilirsin.</p>
            <ol>${stops.map(stop => `<li>${escape(stop.name)}</li>`).join('')}</ol>
            <button type="button" class="primary-button" data-open-legacy-route>Planı aç ve bu hesaba kaydet</button>
        </section>`;
    }
    const request = async (url, method = 'GET', body, signal) => {
        const response = await fetch(url, {
            method, credentials: 'same-origin', cache: 'no-store', signal,
            headers: { 'X-Requested-With': 'XMLHttpRequest', ...(body ? { 'Content-Type': 'application/json' } : {}) },
            body: body ? JSON.stringify(body) : undefined
        });
        if (!response.ok) {
            const error = await response.json().catch(() => ({}));
            throw new Error(error.message || `İstek tamamlanamadı (${response.status}).`);
        }
        if (response.status !== 204 && !response.headers.get('content-type')?.includes('application/json'))
            throw new Error('Sunucu güncel değil. Uygulamayı yeniden başlatıp tekrar deneyin.');
        return response.status === 204 ? null : response.json();
    };

    async function list(container) {
        if (!container) return;
        container.innerHTML = '<p role="status">Rotalar yükleniyor…</p>';
        try {
            const routes = await request('/api/me/routes');
            container.innerHTML = legacyPanel() + `<button class="primary-button" type="button" data-new-route>Yeni rota oluştur</button>` +
                (routes.length ? `<div class="saved-route-list">${routes.map(route => `
                    <article class="saved-route-item">
                        <div><strong>${escape(route.name)}</strong><small>${Number(route.stopCount)} durak</small></div>
                        <div><button type="button" data-open-route="${Number(route.id)}">Aç / düzenle</button>
                        <button type="button" data-delete-route="${Number(route.id)}">Sil</button></div>
                    </article>`).join('')}</div>` : '<p>Henüz kaydettiğin bir rota yok.</p>');
            container.querySelector('[data-new-route]').onclick = () => open([]);
            const legacyButton = container.querySelector('[data-open-legacy-route]');
            if (legacyButton) legacyButton.onclick = () => {
                open(legacyStops(), null, 'Yeri planım');
                if (editor) editor.legacySource = true;
            };
            container.querySelectorAll('[data-open-route]').forEach(button =>
                button.onclick = () => openSaved(Number(button.dataset.openRoute)));
            container.querySelectorAll('[data-delete-route]').forEach(button => button.onclick = async () => {
                if (!confirm('Bu rota silinsin mi?')) return;
                button.disabled = true;
                try { await request(`/api/me/routes/${button.dataset.deleteRoute}`, 'DELETE'); await list(container); }
                catch (error) { button.disabled = false; showError(container, error.message); }
            });
        } catch (error) {
            container.innerHTML = `<p role="alert">${escape(error.message)}</p><button type="button" data-retry>Tekrar dene</button>`;
            container.querySelector('[data-retry]').onclick = () => list(container);
        }
    }

    function showError(container, message) {
        let notice = container.querySelector('[data-route-error]');
        if (!notice) {
            notice = document.createElement('p');
            notice.dataset.routeError = '';
            notice.setAttribute('role', 'alert');
            container.prepend(notice);
        }
        notice.textContent = message;
    }

    async function openSaved(id) {
        try {
            const route = await request(`/api/me/routes/${id}`);
            open(route.stops.map(stop => ({
                id: stop.id, name: stop.name || stop.savedName,
                latitude: stop.latitude, longitude: stop.longitude,
                isAvailable: stop.isAvailable
            })), route.id, route.name);
        } catch (error) { alert(error.message); }
    }

    async function openWithBusiness(id) {
        try {
            const business = await request(`/api/businesses/${id}`);
            open([business]);
        } catch (error) { alert(error.message); }
    }

    function close() {
        if (!editor) return;
        editor.previewController?.abort();
        editor.map?.remove();
        editor.backdrop.remove();
        editor = null;
        document.body.style.overflow = '';
    }

    function open(stops = [], id = null, name = '') {
        if (typeof isAuthenticated === 'function' && !isAuthenticated()) {
            if (typeof openYeriLoginModal === 'function') openYeriLoginModal();
            return;
        }
        close();
        const backdrop = document.createElement('div');
        backdrop.className = 'route-editor-backdrop';
        backdrop.innerHTML = `<section class="route-editor" role="dialog" aria-modal="true" aria-labelledby="route-editor-title">
            <header><h2 id="route-editor-title">Rotam</h2><button type="button" data-close aria-label="Kapat">×</button></header>
            <div class="route-editor-body">
                <label>Rota adı <input data-route-name maxlength="100" required placeholder="Örneğin hafta sonu gezisi"></label>
                <div class="route-add-row"><label>Durak ekle <select data-route-business><option value="">İşletme seçin</option></select></label>
                    <button type="button" data-add-stop>Ekle</button></div>
                <p data-route-load role="status">İşletmeler yükleniyor…</p>
                <ol data-route-stops></ol>
                <div class="route-preview-map" data-route-map aria-label="Rota önizlemesi"></div>
                <p data-route-preview role="status">Durak ekleyin.</p>
                <a data-route-directions target="_blank" rel="noopener noreferrer" hidden>Yol tarifini dış haritada aç</a>
                <p data-route-error role="alert"></p>
            </div>
            <footer><button type="button" data-cancel>Vazgeç</button><button type="button" data-save class="primary-button">Kaydet</button></footer>
        </section>`;
        document.body.appendChild(backdrop);
        backdrop.querySelector('.route-editor').dir = window.yerbulI18n?.language === 'ar' ? 'rtl' : 'ltr';
        document.body.style.overflow = 'hidden';
        editor = { backdrop, id, stops: stops.map(stop => ({ ...stop, id: Number(stop.id) })),
            businesses: [], map: null, markers: [], previewController: null, previewSequence: 0 };
        backdrop.querySelector('[data-route-name]').value = name;
        backdrop.querySelector('[data-close]').onclick = close;
        backdrop.querySelector('[data-cancel]').onclick = close;
        backdrop.addEventListener('click', event => { if (event.target === backdrop) close(); });
        backdrop.querySelector('[data-add-stop]').onclick = () => {
            const selected = Number(backdrop.querySelector('[data-route-business]').value);
            const business = editor.businesses.find(item => item.id === selected);
            if (!business || editor.stops.some(item => item.id === selected)) return;
            if (editor.stops.length >= 10) return showError(backdrop, 'En fazla 10 durak eklenebilir.');
            editor.stops.push(business);
            draw();
        };
        backdrop.querySelector('[data-save]').onclick = save;
        loadBusinesses(editor);
        draw();
        backdrop.querySelector('[data-route-name]').focus();
    }

    async function loadBusinesses(activeEditor) {
        try {
            const businesses = await request('/api/businesses');
            if (editor !== activeEditor) return;
            activeEditor.businesses = businesses.filter(item => item.isActive && item.isApproved)
                .map(item => ({ ...item, id: Number(item.id) }));
            activeEditor.stops = activeEditor.stops.map(stop => {
                const current = activeEditor.businesses.find(item => item.id === stop.id);
                return current || { ...stop, isAvailable: false, latitude: null, longitude: null };
            });
            draw();
            const select = activeEditor.backdrop.querySelector('[data-route-business]');
            select.innerHTML = '<option value="">İşletme seçin</option>' + activeEditor.businesses
                .map(item => `<option value="${item.id}">${escape(item.name)}</option>`).join('');
            activeEditor.backdrop.querySelector('[data-route-load]').textContent = '';
        } catch (error) {
            if (editor === activeEditor) showError(activeEditor.backdrop, error.message);
        }
    }

    function validPoint(stop) {
        return stop.isAvailable !== false && Number.isFinite(Number(stop.latitude)) &&
            Number.isFinite(Number(stop.longitude)) && stop.latitude != null && stop.longitude != null &&
            Math.abs(Number(stop.latitude)) <= 90 && Math.abs(Number(stop.longitude)) <= 180;
    }

    function draw() {
        const state = editor;
        if (!state) return;
        state.routeCoordinates = null;
        const list = state.backdrop.querySelector('[data-route-stops]');
        list.innerHTML = state.stops.map((stop, index) => `<li>
            <span><strong>${escape(stop.name)}</strong>${stop.isAvailable === false ? '<small>Artık kullanılamıyor</small>' : !validPoint(stop) ? '<small>Konum belirtilmemiş</small>' : ''}</span>
            <div><button type="button" data-up="${index}" ${index === 0 ? 'disabled' : ''} aria-label="Yukarı taşı">↑</button>
            <button type="button" data-down="${index}" ${index === state.stops.length - 1 ? 'disabled' : ''} aria-label="Aşağı taşı">↓</button>
            <button type="button" data-remove="${index}" aria-label="Durağı kaldır">×</button></div></li>`).join('');
        list.querySelectorAll('[data-up], [data-down], [data-remove]').forEach(button => button.onclick = () => {
            const index = Number(button.dataset.up ?? button.dataset.down ?? button.dataset.remove);
            if (button.hasAttribute('data-remove')) state.stops.splice(index, 1);
            else {
                const other = button.hasAttribute('data-up') ? index - 1 : index + 1;
                [state.stops[index], state.stops[other]] = [state.stops[other], state.stops[index]];
            }
            draw();
        });
        const directions = state.backdrop.querySelector('[data-route-directions]');
        const allValid = state.stops.length >= 2 && state.stops.every(validPoint);
        directions.hidden = !allValid;
        if (allValid) {
            const points = state.stops.map(stop => `${stop.latitude},${stop.longitude}`);
            const params = new URLSearchParams({ api: '1', origin: points[0], destination: points.at(-1),
                travelmode: 'driving' });
            if (points.length > 2) params.set('waypoints', points.slice(1, -1).join('|'));
            directions.href = `https://www.google.com/maps/dir/?${params}`;
        }
        drawMap(state, null);
        preview(state, allValid);
    }

    function drawMap(state, routeCoordinates) {
        const points = state.stops.filter(validPoint).map(stop => [Number(stop.longitude), Number(stop.latitude)]);
        if (routeCoordinates) state.routeCoordinates = routeCoordinates;
        if (typeof maplibregl === 'undefined') return;
        if (!points.length && !state.map) return;
        if (!state.map) {
            const theme = document.documentElement.getAttribute('data-theme');
            state.map = new maplibregl.Map({ container: state.backdrop.querySelector('[data-route-map]'),
                style: `https://tiles.openfreemap.org/styles/${theme === 'dark' ? 'dark' : 'positron'}`,
                center: points[0], zoom: 11 });
            state.map.on('load', () => drawMap(state, state.routeCoordinates));
        }
        state.markers.forEach(marker => marker.remove());
        state.markers = points.map((point, index) => new maplibregl.Marker({ color: '#0d9488' })
            .setLngLat(point).setPopup(new maplibregl.Popup().setText(String(index + 1))).addTo(state.map));
        const line = state.stops.every(validPoint) ? (state.routeCoordinates || (points.length > 1 ? points : null)) : null;
        if (state.map.isStyleLoaded()) {
            if (state.map.getLayer('route-line')) state.map.removeLayer('route-line');
            if (state.map.getSource('route-line')) state.map.removeSource('route-line');
            if (line) {
                state.map.addSource('route-line', { type: 'geojson', data: { type: 'Feature', properties: {},
                    geometry: { type: 'LineString', coordinates: line } } });
                state.map.addLayer({ id: 'route-line', type: 'line', source: 'route-line',
                    paint: { 'line-color': '#0d9488', 'line-width': 4,
                        ...(routeCoordinates ? {} : { 'line-dasharray': [2, 2] }) } });
            }
        }
        if (points.length > 1) state.map.fitBounds(points.reduce((bounds, point) => bounds.extend(point),
            new maplibregl.LngLatBounds(points[0], points[0])), { padding: 45, maxZoom: 14 });
    }

    async function preview(state, allValid) {
        state.previewController?.abort();
        const sequence = ++state.previewSequence;
        const label = state.backdrop.querySelector('[data-route-preview]');
        if (!allValid) {
            label.textContent = state.stops.length < 2 ? 'Yol için en az iki durak ekleyin.' :
                'Bir durak konumsuz veya kullanılamıyor; yol hesaplanamadı.';
            return;
        }
        label.textContent = 'Araç güzergâhı hesaplanıyor…';
        state.previewController = new AbortController();
        try {
            const result = await request('/api/routes/preview', 'POST', {
                businessIds: state.stops.map(stop => stop.id), mode: 'driving'
            }, state.previewController.signal);
            if (editor !== state || sequence !== state.previewSequence) return;
            if (result.available) {
                drawMap(state, result.coordinates);
                label.textContent = `Araç rotası: ${(result.distanceMeters / 1000).toFixed(1)} km · ${Math.round(result.durationSeconds / 60)} dk`;
            } else label.textContent = 'Yol güzergâhı hesaplanamadı. Kesik çizgi durak bağlantısıdır; yol tarifi değildir.';
        } catch (error) {
            if (error.name !== 'AbortError' && editor === state && sequence === state.previewSequence)
                label.textContent = 'Yol güzergâhı hesaplanamadı. Kesik çizgi durak bağlantısıdır; yol tarifi değildir.';
        }
    }

    async function save() {
        const state = editor;
        if (!state) return;
        const name = state.backdrop.querySelector('[data-route-name]').value.trim();
        if (!name || !state.stops.length) return showError(state.backdrop, 'Rota adı ve en az bir durak gerekli.');
        if (state.stops.some(stop => stop.isAvailable === false))
            return showError(state.backdrop, 'Kullanılamayan durakları çıkarın.');
        const button = state.backdrop.querySelector('[data-save]');
        button.disabled = true;
        try {
            const result = await request(state.id ? `/api/me/routes/${state.id}` : '/api/me/routes',
                state.id ? 'PUT' : 'POST', { name, businessIds: state.stops.map(stop => stop.id) });
            state.id = result.id;
            if (state.legacySource) {
                try { localStorage.removeItem(legacyKey); } catch (_) {}
            }
            close();
            const container = document.querySelector('#profile-saved-routes');
            if (container) await list(container);
            if (typeof showToast === 'function') showToast('Rota kaydedildi.');
        } catch (error) {
            showError(state.backdrop, error.message);
        } finally { button.disabled = false; }
    }

    return { list, open, openSaved, openWithBusiness };
})();
