const icons = {
    coffee: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17 8h1a4 4 0 1 1 0 8h-1"/><path d="M3 8h14v9a4 4 0 0 1-4 4H7a4 4 0 0 1-4-4Z"/><line x1="6" y1="2" x2="6" y2="4"/><line x1="10" y1="2" x2="10" y2="4"/><line x1="14" y1="2" x2="14" y2="4"/></svg>',
    utensils: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 2v7c0 1.1.9 2 2 2h4a2 2 0 0 0 2-2V2"/><path d="M7 2v20"/><path d="M21 15V2v0a5 5 0 0 0-5 5v6c0 1.1.9 2 2 2h3Zm0 0v7"/></svg>',
    cart: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="9" cy="21" r="1"/><circle cx="20" cy="21" r="1"/><path d="M1 1h4l2.68 13.39a2 2 0 0 0 2 1.61h9.72a2 2 0 0 0 2-1.61L23 6H6"/></svg>',
    bed: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M2 4v16"/><path d="M2 8h18a2 2 0 0 1 2 2v10"/><path d="M2 17h20"/><path d="M6 8v9"/></svg>',
    dumbbell: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M14.4 14.4 9.6 9.6M18.5 2.1l3.4 3.4M2.1 18.5l3.4 3.4M21.2 5.5l-2.8-2.8M5.5 21.2l-2.8-2.8M18.4 8.5 15.5 5.6M8.5 18.4l-2.9-2.9"/></svg>',
    medical: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 2v20M2 12h20"/></svg>',
    home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m3 9 9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/><polyline points="9 22 9 12 15 12 15 22"/></svg>',
    pin: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 21s7-6.2 7-12a7 7 0 1 0-14 0c0 5.8 7 12 7 12Z"/><circle cx="12" cy="9" r="2.5"/></svg>',
    search: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/></svg>',
    spark: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M13 2 9 10l-7 3 7 3 4 8 4-8 5-3-5-3-4-8Z"/><path d="M19 2v5"/><path d="M21.5 4.5h-5"/></svg>',
    home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m3 11 9-8 9 8"/><path d="M5 10v10h14V10"/><path d="M10 20v-6h4v6"/></svg>',
    globe: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="9"/><path d="M3 12h18"/><path d="M12 3a14 14 0 0 1 0 18"/><path d="M12 3a14 14 0 0 0 0 18"/></svg>',
    chevron: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m6 9 6 6 6-6"/></svg>',
    expand: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M15 3h6v6"/><path d="m21 3-7 7"/><path d="M9 21H3v-6"/><path d="m3 21 7-7"/></svg>',
    target: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="7"/><circle cx="12" cy="12" r="2"/><path d="M12 2v3"/><path d="M12 19v3"/><path d="M2 12h3"/><path d="M19 12h3"/></svg>',
    ticket: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 9a3 3 0 0 0 0 6v3a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-3a3 3 0 0 0 0-6V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2Z"/><path d="M13 5v2"/><path d="M13 17v2"/><path d="M13 11v2"/></svg>',
    grid: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="3" width="7" height="7"/><rect x="14" y="3" width="7" height="7"/><rect x="3" y="14" width="7" height="7"/><rect x="14" y="14" width="7" height="7"/></svg>',
    user: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/></svg>',
    mail: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3 7 9 6 9-6"/></svg>',
    lock: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/></svg>',
    phone: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M22 16.9v3a2 2 0 0 1-2.2 2 19.7 19.7 0 0 1-8.6-3.1 19.1 19.1 0 0 1-6-6A19.7 19.7 0 0 1 2.1 4.2 2 2 0 0 1 4.1 2h3a2 2 0 0 1 2 1.7c.1 1 .4 1.9.7 2.8a2 2 0 0 1-.5 2.1L8.1 9.9a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.5c.9.3 1.8.6 2.8.7a2 2 0 0 1 1.7 2.1Z"/></svg>',
    building: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M6 22V4a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v18"/><path d="M6 12H4a2 2 0 0 0-2 2v8"/><path d="M18 9h2a2 2 0 0 1 2 2v11"/><path d="M10 6h4"/><path d="M10 10h4"/><path d="M10 14h4"/><path d="M10 18h4"/></svg>',
    arrowLeft: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m15 18-6-6 6-6"/></svg>',
    check: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m20 6-11 11-5-5"/></svg>',
    sun: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="5"/><path d="M12 1v2m0 18v2M4.22 4.22l1.42 1.42m12.72 12.72 1.42 1.42M1 12h2m18 0h2M4.22 19.78l1.42-1.42M18.36 5.64l1.42-1.42"/></svg>',
    send: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m22 2-7 20-4-9-9-4Z"/><path d="M22 2 11 13"/></svg>',
    plus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M5 12h14"/><path d="M12 5v14"/></svg>',
    minus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M5 12h14"/></svg>',
    link: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>',
    heart: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"></path></svg>',
    heartFilled: '<svg viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="2"><path d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"></path></svg>'
};

window.yeriChatState = { lastResultIds: [], lastIntent: null };

window.yerbulMapState = {
    currentBusinesses: [],
    isPlan: false,
    selectedBusinessId: null,
    zoomScale: 1,
    translateX: 0,
    translateY: 0
};

window.calculateMapPosition = function(lat, lng) { return null; };

window.renderMapMarkers = function() {
    if (!window.mapInstance || !window.maplibregl) return;

    // Clear existing markers
    if (window.yerbulMapState.markers) {
        window.yerbulMapState.markers.forEach(m => m.remove());
    }
    window.yerbulMapState.markers = [];
    
    // Day plan polyline
    if (window.mapInstance.getSource('plan-route')) {
        window.mapInstance.removeLayer('plan-route-line');
        window.mapInstance.removeSource('plan-route');
    }
    
    if (window.yerbulMapState.isPlan && window.yerbulMapState.currentBusinesses.length > 1) {
        const path = window.yerbulMapState.currentBusinesses.filter(b => b.latitude && b.longitude).map(b => [b.longitude, b.latitude]);
        if (path.length > 1) {
            window.mapInstance.addSource('plan-route', {
                'type': 'geojson',
                'data': {
                    'type': 'Feature',
                    'properties': {},
                    'geometry': { 'type': 'LineString', 'coordinates': path }
                }
            });
            window.mapInstance.addLayer({
                'id': 'plan-route-line',
                'type': 'line',
                'source': 'plan-route',
                'layout': { 'line-join': 'round', 'line-cap': 'round' },
                'paint': { 'line-color': '#3b82f6', 'line-width': 4, 'line-dasharray': [2, 2] }
            });
        }
    }

    const bounds = new maplibregl.LngLatBounds();
    let hasBounds = false;

    // Render new markers
    window.yerbulMapState.currentBusinesses.forEach((b, idx) => {
        if (!b.latitude || !b.longitude) {
            console.warn(`[YerbulMap] Business ${b.name} (${b.id}) has no coordinates, omitting from map.`);
            return;
        }
        
        bounds.extend([b.longitude, b.latitude]);
        hasBounds = true;
        
        let pinClass = "pin";
        let icon = icons.pin;
        
        let catObj = window.yerbulMapState.categories ? window.yerbulMapState.categories.find(c => c.id === b.categoryId) : null;
        let cat = (catObj ? catObj.name : '').toLowerCase();
        let mapIconId = catObj ? catObj.mapIcon : '';

        if (mapIconId === "cart" || cat.includes("market")) { pinClass += " market"; icon = icons.cart; }
        else if (mapIconId === "restaurant" || cat.includes("restoran")) { pinClass += " restaurant"; icon = icons.utensils; }
        else if (mapIconId === "coffee" || cat.includes("kafe") || cat.includes("cafe")) { pinClass += " cafe"; icon = icons.coffee; }
        else if (mapIconId === "medical" || cat.includes("eczane") || cat.includes("sağlık") || cat.includes("hastane")) { pinClass += " health"; icon = icons.medical; }
        else if (mapIconId === "gym" || cat.includes("spor")) { pinClass += " gym"; icon = icons.dumbbell; }
        else if (mapIconId === "hotel" || cat.includes("otel") || cat.includes("konaklama")) { pinClass += " hotel"; icon = icons.home; }
        else { pinClass += " default"; icon = icons.pin; }
        
        let label = window.yerbulMapState.isPlan ? (idx + 1) : `<div class="icon-inner">${icon}</div>`;
        let badge = b.hasCampaign ? `<div class="campaign-badge" style="position:absolute; top:-4px; right:-4px; background:var(--primary); width:12px; height:12px; border-radius:50%; border:2px solid #fff;"></div>` : '';
        
        let markerStyle = window.yerbulMapState.isPlan 
            ? `background:var(--primary); color:#fff; border-color:var(--primary); border-radius:50%; width:28px; height:28px; display:flex; align-items:center; justify-content:center; font-weight:bold;`
            : ``; 
            
        let isSelected = window.yerbulMapState.selectedBusinessId === String(b.id);
        if (isSelected) pinClass += " selected";

        let distanceStr = b.distance ? `<span>${b.distance} km</span>` : '';
        let ratingStr = b.rating ? `<span>⭐ ${b.rating}</span>` : '';

        // Create DOM element for MapLibre Marker
        const div = document.createElement('div');
        div.className = pinClass;
        div.dataset.businessId = String(b.id);
        div.style.zIndex = isSelected ? "100" : "10";
        // MapLibre uses DOM markers directly
        div.onclick = (e) => { e.stopPropagation(); window.handleMarkerClick(b.id); };
        
        div.innerHTML = `
            <div class="aura"></div>
            ${badge}
            <div class="pin-marker" style="${markerStyle}">${label}</div>
            <div class="pin-card" id="popup-${b.id}">
                <strong>${b.name}</strong>
                <div style="font-size:12px; color:var(--muted); display:flex; gap:6px; flex-wrap: wrap;">
                    <span>${b.categoryName || b.category || ''}</span>
                    ${distanceStr}
                    ${ratingStr}
                </div>
                <div style="display:flex; gap:6px; margin-top:8px;">
                    <button class="outline-button" onclick="event.stopPropagation(); window.history.pushState({}, '', '/business-detail?id=${b.id}'); route();" style="flex:1; height:32px; font-size:12px; padding:6px 10px;">Detay</button>
                    <button class="outline-button" onclick="event.stopPropagation(); window.toggleFavoriteAction(this, ${b.id}, '${(b.name||'').replace(/'/g,"\'").replace(/"/g,"&quot;")}', ${b.categoryId||null}, ${b.rating||0}, '${b.coverImagePath||''}', null, null)" style="flex:1; height:32px; font-size:12px; padding:6px 10px;">Kaydet</button>
                </div>
            </div>
        `;
        
        const marker = new maplibregl.Marker({ element: div, anchor: 'bottom' })
            .setLngLat([b.longitude, b.latitude])
            .addTo(window.mapInstance);
        
        window.yerbulMapState.markers.push(marker);
    });
    
    // Fit Bounds if not explicitly zoomed by user
    if (hasBounds && !window.yerbulMapState.selectedBusinessId) {
        if (window.yerbulMapState.currentBusinesses.length === 1) {
            window.mapInstance.setCenter(bounds.getCenter());
            window.mapInstance.setZoom(15);
        } else {
            window.mapInstance.fitBounds(bounds, { padding: 50, maxZoom: 16 });
        }
    } else if (window.yerbulMapState.selectedBusinessId) {
        // Just center on selected
        const sel = window.yerbulMapState.currentBusinesses.find(b => String(b.id) === window.yerbulMapState.selectedBusinessId);
        if (sel && sel.latitude && sel.longitude) {
            window.mapInstance.flyTo({ center: [sel.longitude, sel.latitude], zoom: 16 });
        }
    }
    
    bindHoverEffects();
};

const app = document.getElementById("app");
const AUTH_KEY = "yerbul:isAuthenticated";
const fallbackLocations = [
    { id: 1, name: "İstanbul", districts: ["Kadıköy", "Beşiktaş", "Şişli", "Üsküdar", "Bakırköy"] },
    { id: 2, name: "Ankara", districts: ["Çankaya", "Yenimahalle", "Keçiören", "Mamak", "Etimesgut"] },
    { id: 3, name: "İzmir", districts: ["Konak", "Bornova", "Karşıyaka", "Buca", "Çeşme"] },
    { id: 4, name: "Trabzon", districts: ["Ortahisar", "Akçaabat", "Yomra", "Arsin", "Sürmene"] },
    { id: 5, name: "Bursa", districts: ["Osmangazi", "Nilüfer", "Yıldırım", "Mudanya"] },
    { id: 6, name: "Antalya", districts: ["Muratpaşa", "Konyaaltı", "Kepez", "Alanya"] }
];

function isAuthenticated() {
    return localStorage.getItem(AUTH_KEY) === "true";
}

function getFavorites() {
    try { return JSON.parse(localStorage.getItem("yerbul:favorites")) || []; } catch { return []; }
}
function isFavorite(id) {
    return getFavorites().some(f => f.id === id);
}
window.toggleFavoriteAction = function(btn, id, name, categoryId, rating, coverImagePath, openTime, address) {
    let favs = getFavorites();
    const isFav = favs.some(f => f.id === id);
    if (isFav) {
        favs = favs.filter(f => f.id !== id);
        btn.innerHTML = icons.heart + ' Kaydet';
        btn.style.color = '';
        btn.classList.remove('saved');
    } else {
        favs.push({id, name, categoryId, rating, coverImagePath, openTime, address});
        btn.innerHTML = icons.heartFilled + ' Kaydedildi';
        btn.style.color = '#ef4444';
        btn.classList.add('saved');
    }
    localStorage.setItem("yerbul:favorites", JSON.stringify(favs));
}

function brand(className = "brand") {
    return `<a href="/" class="${className}"><span class="brand-mark">${icons.pin}</span><span>Yerbul<span class="go">Go</span></span></a>`;
}

function topbar() {
    const authenticated = isAuthenticated();
    return `<header class="topbar">
        ${brand()}
        <div class="top-actions">
            <div class="lang-select">
                ${icons.globe} <span class="lang-text">TR</span> ${icons.chevron}
            </div>
            <button class="icon-button" aria-label="Tema değiştir">${icons.sun}</button>
            ${authenticated ? `<button class="profile-btn" data-logout><div class="avatar-small">${icons.user}</div> Çıkış Yap</button>` : `<a class="primary-button" href="/auth">Giriş Yap</a>`}
        </div>
    </header>`;
}

function bottomNav(active = "home", accountType = "individual") {
    if (accountType === "business") {
        return `<nav class="bottom-nav floating">
            <a class="nav-item ${active === "home" ? "active home" : ""}" href="/"><span class="nav-icon">${icons.grid}</span><span>Panel</span></a>
            <a class="nav-item ${active === "campaigns" ? "active campaigns" : ""}" href="#" onclick="alert('Yakında!'); return false;"><span class="nav-icon">${icons.ticket}</span><span>Kampanyalarım</span></a>
            <a class="nav-item ${active === "menu" ? "active" : ""}" href="#" onclick="alert('Yakında!'); return false;"><span class="nav-icon">${icons.grid}</span><span>Menüm</span></a>
            <a class="nav-item ${active === "business-profile" ? "active" : ""}" href="#" onclick="window.history.pushState({}, '', '/business-profile'); route(); return false;"><span class="nav-icon">${icons.building}</span><span>İşletmem</span></a>
        </nav>`;
    }
    return `<nav class="bottom-nav floating">
        <a class="nav-item ${active === "home" ? "active home" : ""}" href="/"><span class="nav-icon">${icons.home}</span><span>Anasayfa</span></a>
        <a class="nav-item ${active === "campaigns" ? "active campaigns" : ""}" href="/campaigns"><span class="nav-icon">${icons.ticket}</span><span>Kampanyalar</span></a>
        <a class="nav-item ${active === "categories" ? "active" : ""}" href="/categories"><span class="nav-icon">${icons.grid}</span><span>Kategoriler</span></a>
        <a class="nav-item ${active === "profile" ? "active" : ""}" href="/profile.html"><span class="nav-icon">${icons.user}</span><span>Profil</span></a>
    </nav>`;
}


window.loadMapCategory = async function(categoryId) {
    try {
        const url = categoryId === 'all' ? '/api/businesses' : `/api/businesses?categoryId=${categoryId}`;
        const res = await fetch(url);
        if (res.ok) {
            window.yerbulMapState.currentBusinesses = await res.json();
            window.yerbulMapState.isPlan = false;
            window.renderMapMarkers();
        }
    } catch(e) {
        console.error("Map data fetch failed:", e);
    }
};

window.handleMapFilterClick = function(btn, categoryId) {
    // UI Update
    document.querySelectorAll('.map-filter-btn').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    
    // Fetch and render markers
    window.loadMapCategory(categoryId);
};

async function renderHome(active = "home") {
    let prefCats = [];
    let allCats = [];
    let profileData = null;
    let businessData = null;

    // Temporary loading shell
    app.innerHTML = `<div class="app-shell">${topbar()}<main class="home-layout" style="display:flex; justify-content:center; align-items:center;"><div class="spinner"></div></main>${bottomNav("home")}</div>`;

    try {
        const catRes = await fetch('/api/categories');
        if (catRes.ok) { allCats = await catRes.json(); window.yerbulMapState.categories = allCats; }
        
        if (isAuthenticated()) {
            const meRes = await fetch('/api/auth/me', { cache: 'no-store' });
            if (meRes.ok) {
                profileData = await meRes.json();
                if (profileData.preferences) {
                    try {
                        const prefs = typeof profileData.preferences === 'string' ? JSON.parse(profileData.preferences) : profileData.preferences;
                        prefCats = prefs.preferredCategories || [];
                    } catch(e) {}
                }
                if (profileData.accountType === "business") {
                    try {
                        const bRes = await fetch('/api/businesses/me', { cache: 'no-store' });
                        if (bRes.ok) {
                            businessData = await bRes.json();
                        }
                    } catch (e) {}
                }
            }
        }
    } catch(e) {}

    // Safe fallback if empty preferredCategories or not logged in
    if (prefCats.length === 0) {
        prefCats = allCats.slice(0, 3).map(c => ({ id: c.id, name: c.name }));
    }

    const preferredCatIds = prefCats.map(c => c.id);
    const otherCats = allCats.filter(c => !preferredCatIds.includes(c.id));

    let filterHtml = `<button class="map-filter-btn active" onclick="window.handleMapFilterClick(this, 'all')"><span class="filter-icon">${icons.target}</span> Tümü</button>`;
    
    prefCats.forEach(c => {
        filterHtml += `<button class="map-filter-btn" onclick="window.handleMapFilterClick(this, ${c.id})">${getCategoryIcon(c.name)} ${c.name}</button>`;
    });

    if (otherCats.length > 0) {
        filterHtml += `
            <div style="position:relative;" class="more-dropdown-container">
                <button class="more" onclick="this.nextElementSibling.classList.toggle('show'); event.stopPropagation();">${icons.link} Daha Fazlası ${icons.chevron}</button>
                <div class="more-dropdown" style="display:none; position:absolute; top:100%; right:0; background:#fff; box-shadow:0 4px 12px rgba(0,0,0,0.1); border-radius:8px; padding:8px; z-index:100; min-width:150px; flex-direction:column; gap:4px;">
                    ${otherCats.map(c => `<button class="map-filter-btn outline-button" onclick="window.handleMapFilterClick(this, ${c.id}); this.parentElement.classList.remove('show');" style="border:none; justify-content:flex-start; text-align:left; width:100%; font-size: 13px;">${getCategoryIcon(c.name)} ${c.name}</button>`).join('')}
                </div>
            </div>
            <style>
                .more-dropdown.show { display: flex !important; }
            </style>
        `;
    }

    // Close dropdown when clicking outside
    document.addEventListener('click', (e) => {
        if (!e.target.closest('.more-dropdown-container')) {
            document.querySelectorAll('.more-dropdown').forEach(d => d.classList.remove('show'));
        }
    }, {once: true}); // attach loosely or handled dynamically


    const isBusiness = profileData?.accountType === "business";
    const accountType = profileData?.accountType || "individual";

    if (isBusiness) {
        // Business Dashboard Logic
        let businessName = "Bilgi Bulunamadı";
        let businessCategory = "Kategori Belirtilmedi";
        let isApprovedText = "Onay Bekliyor";
        
        if (businessData) {
            businessName = businessData.name || businessName;
            const bCat = allCats.find(c => c.id === businessData.categoryId);
            businessCategory = bCat ? bCat.name : businessCategory;
            isApprovedText = businessData.isApproved ? "Onaylı İşletme" : "Onay Bekliyor";
        } else if (profileData) {
            businessName = profileData.fullName ? profileData.fullName + " İşletmesi" : businessName;
            const pCat = allCats.find(c => c.id === parseInt(profileData.businessType));
            businessCategory = pCat ? pCat.name : businessCategory;
        }

        let completedFields = 0;
        let totalFields = 5;
        const missingFields = [];
        
        if (businessData && businessData.address && businessData.address.trim().length > 0) completedFields++; else missingFields.push("Açık adres eksik");
        if (profileData && profileData.phone) completedFields++; else missingFields.push("Telefon");
        if (businessData && businessData.latitude && businessData.longitude) completedFields++; else missingFields.push("Harita konumu doğrulanmadı");
        if (businessData && (businessData.logoPath || businessData.coverImagePath)) completedFields++; else missingFields.push("İşletme Görseli / Logo");
        if (businessData && businessData.openTime && businessData.closeTime) completedFields++; else missingFields.push("Çalışma Saatleri");
        
        const completionPercentage = Math.round((completedFields / totalFields) * 100);

        const alerts = [];
        if (completionPercentage < 100) alerts.push("İşletme profiliniz eksik, lütfen tamamlayın.");

        app.innerHTML = `<div class="app-shell">
            ${topbar()}
            <main class="home-layout">
                <section class="left-panel" style="position: relative;">
                    <div class="chat-header">
                        <div class="mascot-small">
                            <model-viewer src="/yeri.glb" autoplay style="width: 100%; height: 100%; background-color: transparent;"></model-viewer>
                        </div>
                        <div class="header-text">
                            <h1>Yeri ile Keşfet</h1>
                            <p>İşletmene özel asistanın</p>
                        </div>
                    </div>
                    <div class="chat-scroll" data-chat-scroll style="padding-bottom: 120px;">
                        <div class="message ai">
                            <div class="msg-content">Merhaba! İşletmenle ilgili bana danışmak istediğin bir şey var mı?<span class="msg-time">${new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })}</span></div>
                        </div>
                    </div>
                    
                    <div class="chat-input-area" style="position: absolute; bottom: 0; left: 0; right: 0; background: #f8fafc; padding: 12px; border-top: 1px solid var(--line);">
                        <form class="chat-form" data-yeri-search>
                            <input type="text" placeholder="Yeri'ye işletmeni sor..." style="width: 100%; border: none; background: #fff; padding: 12px 48px 12px 16px; border-radius: 24px; box-shadow: 0 2px 8px rgba(0,0,0,0.05);">
                            <button type="submit" class="send-btn" aria-label="Gönder" style="position: absolute; right: 16px; bottom: 16px; width: 36px; height: 36px; border-radius: 50%; background: var(--primary); color: #fff; border: none; display: flex; align-items: center; justify-content: center; cursor: pointer;">${icons.send}</button>
                        </form>
                    </div>
                </section>
                <section class="dashboard-wrapper" style="flex: 1; position: relative; display: flex; flex-direction: column; overflow: hidden; background: #E8EDF3;">
                    <div class="dashboard-section" style="padding: 24px; overflow-y: auto; width: 100%; flex: 1;">
                    
                    <div class="dashboard-header" style="background: #fff; padding: 24px; border-radius: 16px; margin-bottom: 24px; border: 1px solid #DCE3EA; box-shadow: 0 4px 18px rgba(15, 23, 42, 0.06); display: flex; align-items: center; gap: 16px;">
                        <div style="width: 64px; height: 64px; border-radius: 50%; background: var(--primary-light); display: flex; align-items: center; justify-content: center; color: var(--primary); overflow: hidden;">
                            ${businessData && businessData.logoPath ? `<img src="${businessData.logoPath}?t=${Date.now()}" style="width: 100%; height: 100%; object-fit: contain;" onerror="this.style.display='none'; this.parentElement.innerHTML='${icons.building.replace(/'/g, "\\'")}';" />` : icons.building}
                        </div>
                        <div>
                            <h2 style="margin: 0; font-size: 24px; color: var(--text);">${businessName}</h2>
                            <div style="display: flex; gap: 12px; margin-top: 8px; font-size: 14px; color: var(--subtext);">
                                <span style="display: flex; align-items: center; gap: 4px;">${icons.grid} ${businessCategory}</span>
                                <span style="display: flex; align-items: center; gap: 4px; color: var(--success);">${icons.check} ${isApprovedText}</span>
                            </div>
                        </div>
                    </div>

                    <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 16px;">
                        <div class="dashboard-card" style="background: #fff; padding: 20px; border-radius: 16px; border: 1px solid #DCE3EA; box-shadow: 0 4px 18px rgba(15, 23, 42, 0.06); display: flex; flex-direction: column; height: 100%;">
                            <h3 style="margin: 0 0 12px 0; font-size: 16px;">İşletme Profilini Tamamla</h3>
                            <div style="margin-bottom: 12px;">
                                <div style="display: flex; justify-content: space-between; margin-bottom: 6px; font-size: 13px; font-weight: 500;">
                                    <span>Tamamlanma Oranı</span>
                                    <span>%${completionPercentage}</span>
                                </div>
                                <div style="height: 6px; background: #EEF2F6; border-radius: 999px; overflow: hidden; border: 1px solid #D5DEE8;">
                                    <div style="height: 100%; width: ${completionPercentage}%; background: var(--primary); border-radius: 999px;"></div>
                                </div>
                            </div>
                            ${missingFields.length > 0 ? `
                            <ul style="list-style: none; padding: 0; margin: 0; display: flex; flex-direction: column; gap: 8px;">
                                ${missingFields.map(field => `
                                    <li style="display: flex; align-items: center; gap: 6px; font-size: 13px; color: var(--subtext);">
                                        <span style="color: #ef4444; width: 14px; height: 14px;">${icons.target || ''}</span> Eksik: ${field}
                                    </li>
                                `).join('')}
                            </ul>
                            <button class="primary-button" onclick="window.history.pushState({}, '', '/business-profile'); route(); return false;" style="margin-top: auto; margin-left: auto; width: auto; padding: 6px 16px; font-size: 13px;">Profili Düzenle</button>
                            ` : `<p style="color: var(--success); font-size: 13px; margin: 0; padding: 8px; background: #f0fdf4; border-radius: 8px;">Tebrikler! Profiliniz tamamen dolu.</p>`}
                        </div>

                        <div class="dashboard-card" style="background: #fff; padding: 20px; border-radius: 16px; border: 1px solid #DCE3EA; box-shadow: 0 4px 18px rgba(15, 23, 42, 0.06); display: flex; flex-direction: column; height: 100%;">
                            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px;">
                                <h3 style="margin: 0; font-size: 16px;">İstatistikler</h3>
                                <select style="border: 1px solid var(--line); border-radius: 6px; padding: 4px 8px; font-size: 12px; color: var(--subtext); background: #f8fafc; cursor: pointer; height: fit-content;">
                                    <option>Son 7 Gün</option>
                                    <option>Son 30 Gün</option>
                                    <option>Tüm Zamanlar</option>
                                </select>
                            </div>

                            <!-- Toplam Görüntülenme (Donut / Metric) -->
                            <div style="display: flex; align-items: center; gap: 16px; padding: 16px; background: #f0fdfa; border-radius: 12px; margin-bottom: 12px; border: 1px solid #ccfbf1;">
                                <div style="position: relative; width: 56px; height: 56px; border-radius: 50%; background: conic-gradient(#e2e8f0 100%, transparent 0); display: flex; align-items: center; justify-content: center; flex-shrink: 0;">
                                    <div style="width: 44px; height: 44px; background: #f0fdfa; border-radius: 50%;"></div>
                                </div>
                                <div>
                                    <div style="font-size: 13px; color: #0f766e; font-weight: 500; margin-bottom: 2px;">Toplam Görüntülenme</div>
                                    <div style="font-size: 24px; font-weight: 700; color: var(--text); line-height: 1;">—</div>
                                    <div style="font-size: 12px; color: #0f766e; opacity: 0.8; margin-top: 2px;">Henüz veri yok</div>
                                </div>
                            </div>

                            <!-- Günlük Görüntülenme (Bar chart placeholder) -->
                            <div style="padding: 12px; background: #f8fafc; border-radius: 12px; margin-bottom: 12px; border: 1px solid var(--line);">
                                <div style="font-size: 12px; color: var(--subtext); margin-bottom: 12px; font-weight: 500;">Günlük Görüntülenme</div>
                                <div style="display: flex; align-items: flex-end; justify-content: space-between; height: 40px; padding: 0 6px;">
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                    <div style="width: 10%; height: 100%; background: #e2e8f0; border-radius: 3px 3px 0 0; opacity: 0.4;"></div>
                                </div>
                                <div style="display: flex; justify-content: space-between; margin-top: 6px; font-size: 10px; color: #94a3b8; padding: 0 6px;">
                                    <span>Pzt</span><span>Sal</span><span>Çar</span><span>Per</span><span>Cum</span><span>Cmt</span><span>Paz</span>
                                </div>
                            </div>

                            <!-- Two small metric cards -->
                            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px; margin-top: auto;">
                                <div style="padding: 12px; background: #eff6ff; border-radius: 12px; border: 1px solid #dbeafe;">
                                    <div style="display: flex; align-items: center; gap: 6px; color: #1d4ed8; margin-bottom: 6px;">
                                        <div style="width: 20px; height: 20px; display: flex; align-items: center; justify-content: center; background: #dbeafe; border-radius: 4px;">${icons.heart || icons.star || ''}</div> 
                                        <span style="font-size: 12px; font-weight: 500;">Kaydedilme</span>
                                    </div>
                                    <div style="font-size: 20px; font-weight: 700; color: var(--text);">—</div>
                                </div>
                                <div style="padding: 12px; background: #fff1f2; border-radius: 12px; border: 1px solid #ffe4e6;">
                                    <div style="display: flex; align-items: center; gap: 6px; color: #be123c; margin-bottom: 6px;">
                                        <div style="width: 20px; height: 20px; display: flex; align-items: center; justify-content: center; background: #ffe4e6; border-radius: 4px;">${icons.ticket || ''}</div>
                                        <span style="font-size: 12px; font-weight: 500;">Kampanya Gös.</span>
                                    </div>
                                    <div style="font-size: 20px; font-weight: 700; color: var(--text);">—</div>
                                </div>
                            </div>
                        </div>
                    </div>
                    </div>
                    <div style="position: absolute; bottom: 0; left: 0; right: 0; display: flex; justify-content: center; pointer-events: none; z-index: 100;">
                        ${bottomNav(active, accountType).replace('class="bottom-nav floating"', 'class="bottom-nav floating" style="position: relative; left: auto; transform: none; bottom: 24px; pointer-events: auto;"')}
                    </div>
                </section>
            </main>
        </div>`;
    } else {
    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="home-layout">
            <section class="left-panel" style="position: relative;">
                <div class="chat-header">
                    <div class="mascot-small">
                        <model-viewer src="/yeri.glb" autoplay style="width: 100%; height: 100%; background-color: transparent;"></model-viewer>
                    </div>
                    <div class="header-text">
                        <h1>Yeri ile Keşfet</h1>
                        <p>Yerin iyi, Yeri yanında!</p>
                    </div>
                </div>
                <div class="chat-scroll" data-chat-scroll style="padding-bottom: 120px;">
                    <div class="message ai">
                        <div class="msg-content">Merhaba! Bugün etrafında ne arıyorsun? Sana uygun yerleri bulabilirim.<span class="msg-time">${new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })}</span></div>
                    </div>
                </div>
                
                <div class="chat-input-area" style="position: absolute; bottom: 0; left: 0; right: 0; background: #f8fafc; padding: 12px; border-top: 1px solid var(--line);">
                    <div style="display: flex; gap: 8px; margin-bottom: 12px; overflow-x: auto; padding-bottom: 4px; scrollbar-width: none;">
                        <button class="quick-prompt-btn" style="flex-shrink: 0; padding: 6px 12px; background: #fff; border: 1px solid var(--line); border-radius: 16px; font-size: 12px; color: var(--text); cursor: pointer; white-space: nowrap;">☕ Çalışabileceğim bir kafe</button>
                        <button class="quick-prompt-btn" style="flex-shrink: 0; padding: 6px 12px; background: #fff; border: 1px solid var(--line); border-radius: 16px; font-size: 12px; color: var(--text); cursor: pointer; white-space: nowrap;">🛒 Yakın market</button>
                        <button class="quick-prompt-btn" style="flex-shrink: 0; padding: 6px 12px; background: #fff; border: 1px solid var(--line); border-radius: 16px; font-size: 12px; color: var(--text); cursor: pointer; white-space: nowrap;">🍽️ İyi bir restoran</button>
                        <button class="quick-prompt-btn" style="flex-shrink: 0; padding: 6px 12px; background: #fff; border: 1px solid var(--line); border-radius: 16px; font-size: 12px; color: var(--text); cursor: pointer; white-space: nowrap;">🎟️ Kampanyalı yerler</button>
                    </div>
                    <form class="chat-form" data-yeri-search>
                        <input type="text" placeholder="Yeri'ye bir şey sor..." style="width: 100%; border: none; background: #fff; padding: 12px 48px 12px 16px; border-radius: 24px; box-shadow: 0 2px 8px rgba(0,0,0,0.05);">
                        <button type="submit" class="send-btn" aria-label="Gönder" style="position: absolute; right: 16px; bottom: 16px; width: 36px; height: 36px; border-radius: 50%; background: var(--primary); color: #fff; border: none; display: flex; align-items: center; justify-content: center; cursor: pointer;">${icons.send}</button>
                    </form>
                </div>
            </section>
            <section class="map-section">
                <div class="map-filters">
                    ${filterHtml}
                </div>
                <div class="map-frame" style="position:relative;">
                    <div id="yerbul-map" style="width: 100%; height: 100%; position: absolute; inset: 0;"></div>
                    <div class="map-pins" id="dynamic-map-pins" style="display:none; pointer-events:none;">
                        <!-- Hidden container for fallback or temporary elements -->
                    </div>
                </div>
                <div class="map-controls-right">
                    <button class="map-control" aria-label="Genişlet">${icons.expand}</button>
                    <div class="zoom-controls">
                        <button class="map-control">${icons.plus}</button>
                        <button class="map-control">${icons.minus}</button>
                    </div>
                </div>
                <button class="locate-me-btn">${icons.target} Konumumu Bul</button>
                <div class="map-mascot">
                    <model-viewer src="/yeri.glb" style="width: 100%; height: 100%; background-color: transparent;"></model-viewer>
                </div>
                <div style="position: absolute; bottom: 0; left: 0; right: 0; display: flex; justify-content: center; pointer-events: none; z-index: 100;">
                    ${bottomNav(active, accountType).replace('class="bottom-nav floating"', 'class="bottom-nav floating" style="position: relative; left: auto; transform: none; bottom: 24px; pointer-events: auto;"')}
                </div>
            </section>
        </main>
    </div>`;
    
    // Quick Prompt listeners
    const quickPrompts = document.querySelectorAll('.quick-prompt-btn');
    const searchForm = document.querySelector('.chat-form');
    const searchInput = searchForm?.querySelector('input');
    
    quickPrompts.forEach(btn => {
        btn.addEventListener('click', () => {
            if (searchInput) {
                searchInput.value = btn.innerText.replace(/[\uD800-\uDBFF][\uDC00-\uDFFF]\s*/, ''); // strip emoji
                searchForm.dispatchEvent(new Event('submit'));
            }
        });
    });

    bindGlobalActions();

    // Properly initialize MapLibre on every home render
    const mapEl = document.getElementById("yerbul-map");
    if (mapEl) {
        // Since SPA routing destroys and recreates the DOM container,
        // we must destroy the old map instance and create a new one bound to the new DOM node.
        if (window.mapInstance) {
            window.mapInstance.remove();
            window.mapInstance = null;
        }
        window.mapInstance = new maplibregl.Map({
            container: 'yerbul-map',
            style: 'https://tiles.openfreemap.org/styles/positron', // Clean OpenFreeMap roadmap style
            center: [29.0010, 41.0450],
            zoom: 14,
            attributionControl: true
        });
        
        window.mapInstance.on('load', () => {
            // Force resize in case container dimensions changed during SPA render
            window.mapInstance.resize();
            // Load initial map pins
            window.loadMapCategory('all');
        });
    }


    }
    if (active === "home") {
        fetchNearbyInsights();
    }
}

async function fetchNearbyInsights() {
    console.log("[NearbyInsights] started");
    if (window.yeri_insight_shown) {
        console.log("[NearbyInsights] already shown in this page load, skipping");
        return; 
    }
    window.yeri_insight_shown = true;

    setTimeout(async () => {
        let lat = 41.0422; // default map center (Beşiktaş)
        let lng = 29.0028;
        console.log("[NearbyInsights] location source: default center");
        try {
            if (navigator.permissions && navigator.permissions.query) {
                const result = await navigator.permissions.query({name:'geolocation'});
                if (result.state === 'granted') {
                    const pos = await new Promise((res, rej) => navigator.geolocation.getCurrentPosition(res, rej));
                    lat = pos.coords.latitude;
                    lng = pos.coords.longitude;
                    console.log("[NearbyInsights] location source: geolocation");
                }
            }
        } catch(e) {
            console.log("[NearbyInsights] location source: geolocation error", e);
        }

        try {
            console.log(`[NearbyInsights] fetching for lat=${lat}, lng=${lng}`);
            const res = await fetch(`/api/chat/insight?lat=${lat}&lng=${lng}`);
            console.log(`[NearbyInsights] response status: ${res.status}`);
            
            if (res.status === 200) {
                const data = await res.json();
                console.log("[NearbyInsights] selected insight:", data);
                if (data && data.text) {
                    const chatScroll = document.querySelector(".chat-scroll");
                    if (chatScroll) {
                        let btnHtml = "";
                        if (data.actionType === "map_focus") {
                            btnHtml = `<button class="outline-button" onclick="focusBusinessOnMap(${data.businessId})" style="font-size:12px; padding:6px 10px;">📍 Haritada Göster</button>`;
                        } else if (data.actionType === "detail") {
                            btnHtml = `<button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${data.businessId}'); route();" style="font-size:12px; padding:6px 10px;">🔍 Detay</button>`;
                        } else if (data.actionType === "campaigns") {
                            btnHtml = `<button class="outline-button" onclick="window.history.pushState({}, '', '/campaigns'); route();" style="font-size:12px; padding:6px 10px;">🎟️ Kampanyaları Gör</button>`;
                        } else if (data.actionType === "category_search") {
                            btnHtml = `<button class="outline-button" onclick="document.querySelector('.chat-form input').value='${data.categoryName}'; document.querySelector('.chat-form').dispatchEvent(new Event('submit'));" style="font-size:12px; padding:6px 10px;">✨ Keşfet</button>`;
                        }

                        const msgHtml = `<div class="message ai" style="margin-top: 12px; animation: fadeIn 0.3s ease;">
                            <div class="msg-content" style="border: 1px solid var(--primary); background: #f0f7ff; max-width: 90%;">
                                <div style="font-weight: 600; font-size: 13px; color: var(--primary); margin-bottom: 4px;">✨ Yeri'den bir fikir</div>
                                ${data.text}
                                <div style="margin-top: 8px; display: flex; gap: 6px;">
                                    ${btnHtml}
                                </div>
                                <span class="msg-time">${new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })}</span>
                            </div>
                        </div>`;
                        chatScroll.insertAdjacentHTML("beforeend", msgHtml);
                        chatScroll.scrollTop = chatScroll.scrollHeight;
                        console.log("[NearbyInsights] rendered");
                    } else {
                        console.log("[NearbyInsights] error: chatScroll container not found");
                    }
                }
            } else {
                console.log("[NearbyInsights] candidates found: none");
            }
        } catch(e) {
            console.error("[NearbyInsights] error", e);
        }
    }, 1000);
}

function authShell(content, tall = false, showBack = true) {
    app.innerHTML = `<main class="auth-page">
        <section class="auth-card ${tall ? "tall" : ""}">
            <div class="auth-card-top">
                <a class="crumb" href="/">${icons.home} Anasayfa</a>
                ${showBack ? `<button class="back-link" data-back>${icons.arrowLeft} Geri</button>` : ""}
            </div>
            ${content}
        </section>
    </main>`;
    const back = document.querySelector("[data-back]");
    if (back) back.addEventListener("click", () => renderAuth("start"));
}

function renderAuth(mode = "start") {
    if (mode === "login") {
        authShell(`${brand("brand-card")}
            <h1 class="auth-title">Giriş Yap</h1>
            <p class="auth-subtitle">E-posta ve şifrenizle giriş yapın</p>
            <form class="form-stack">
                ${field("E-posta", icons.mail, "ornek@email.com", "email", true)}
                ${passwordField("Şifre", false, true)}
                <a class="forgot-link" href="#">Şifremi Unuttum</a>
                <button class="primary-button" type="button" data-login-complete>Giriş Yap</button>
            </form>`);
        bindLoginButtons();
        fetch('/api/categories').then(r => r.json()).then(cats => {
            const grid = document.getElementById('dynamic-interests');
            if(grid) {
                grid.innerHTML = cats.map(c => interest(c.id, c.name, c.image || 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=500&q=80')).join('');
                bindInterestCards();
            }
        });
        return;
    }

    if (mode === "account") {
        authShell(`${brand("brand-card")}
            <h1 class="auth-title">Hesap Türü Seçin</h1>
            <p class="auth-subtitle">Size uygun hesap türünü seçin</p>
            <div class="choice-grid">
                <button class="choice-card" data-auth="personal">${icons.user}<strong>Bireysel Hesap</strong><span>Kişisel kullanım için</span></button>
                <button class="choice-card" data-auth="business">${icons.building}<strong>Kurumsal Hesap</strong><span>İşletme sahipleri için</span></button>
            </div>`);
        bindAuthButtons();
        return;
    }

    if (mode === "personal" || mode === "business") {
        const businessFields = mode === "business" ? `
            <div class="field"><label>İşletme Türü *</label><div class="radio-row"><label><input type="radio" checked> Şahıs Şirketi</label><label><input type="radio"> Limited veya Anonim Şirketi</label></div></div>
            <div class="form-row" style="display:grid; grid-template-columns: 1fr 1fr; gap: 16px;">
                ${selectField("Vergi Dairesi İli *", "İl seçin", "tax-city", true)}
                ${selectField("Vergi Dairesi *", "Önce il seçin", "tax-office", true)}
            </div>
            <div class="form-row" style="display:grid; grid-template-columns: 1fr 1fr; gap: 16px;">
                ${field("Vergi Kimlik No *", "", "1234567890", "text", true)}
                ${field("TC Kimlik No *", "", "12345678901", "text", true)}
            </div>
            <div class="field">
                <label>İşletme Kategorisi *</label>
                <div class="input-wrap select-wrap">
                    <select data-category-select required><option value="">Kategori seçin</option></select>
                    ${icons.chevron}
                </div>
            </div>` : "";
        authShell(`${brand("brand-card")}
            <h1 class="auth-title">${mode === "business" ? "Kurumsal Hesap" : "Bireysel Hesap"}</h1>
            <p class="auth-subtitle">${mode === "business" ? "İşletme bilgilerinizi girin" : "Kişisel bilgilerinizi girin"}</p>
            <form class="form-stack">
                ${mode === "business" ? `
                <div class="form-row" style="display:grid; grid-template-columns: 1fr 1fr; gap: 16px;">
                    ${field("Yetkili Kişi Ad Soyad *", icons.user, "Adınız Soyadınız", "text", true)}
                    ${field("İşletme Adı / Ticari Unvan *", icons.building, "İşletme Adı", "text", true)}
                </div>
                ${field("Açık Adres *", icons.mapPin, "Mahalle, cadde, sokak, bina no...", "text", true)}
                ` : `
                ${field("İsim Soyisim *", icons.user, "Adınız Soyadınız", "text", true)}
                `}
                ${field("E-posta *", icons.mail, "ornek@email.com", "email", true)}
                ${passwordField("Şifre *", true, true)}
                ${field(`Telefon ${mode === "business" ? "*" : "(opsiyonel)"}`, icons.phone, "05XX XXX XX XX", "tel", mode === "business")}
                <div class="form-row">${selectField("İl", "İl seçin", "city", true)}${selectField("İlçe", "İlçe seçin", "district", true)}</div>
                ${businessFields}
                <label class="check-row"><input type="checkbox" required><span><a href="#">Üyelik Sözleşmesi</a>'ni okudum ve kabul ediyorum *</span></label>
                <button class="primary-button" type="button" ${mode === "personal" ? 'data-auth="intro"' : "data-login-complete"} data-validate-step="profile">${mode === "personal" ? "Devam Et →" : "Hesap Oluştur"}</button>
            </form>`, true);
        bindAuthButtons();
        bindLoginButtons();
        bindLocationSelects();
        bindPasswordRules();
        if (mode === "business") bindBusinessFormExtra();
        return;
    }

    if (mode === "intro") {
        authShell(`${brand("brand-card")}
            <h1 class="auth-title">Seni Tanıyalım</h1>
            <p class="auth-subtitle">Adım 2/3 · Kısa birkaç soru</p>
            <div class="step-icon">${icons.spark}</div>
            <h2 class="auth-title">Seni daha iyi tanıyalım</h2>
            <p class="auth-subtitle">Bu bilgiler sana özel kampanya ve öneriler sunmamıza yardımcı olur. İstediğini boş bırakabilirsin.</p>
            ${pillSet("Yaş aralığın", ["18-24", "25-34", "35-44", "45+"])}
            ${pillSet("Cinsiyet", ["Kadın", "Erkek", "Belirtmek istemiyorum"], "three")}
            ${pillSet("Ne sıklıkla kampanya/fırsat arıyorsun?", ["Günlük", "Haftalık", "Ara sıra"], "three")}
            ${pillSet("Bütçe tercihin", ["Ekonomik", "Orta", "Premium"], "three")}
            ${field("İlgi/hobi (opsiyonel)", "", "Örn: spor, kahve, sohbet, sinema")}
            <button class="primary-button" type="button" data-auth="interests" data-validate-step="intro">Devam Et →</button>`, true);
        bindAuthButtons();
        bindPillGroups();
        return;
    }

    if (mode === "interests") {
        authShell(`${brand("brand-card")}
            <h1 class="auth-title">İlgi Alanların</h1>
            <p class="auth-subtitle">Adım 3/3</p>
            <div class="step-icon">${icons.spark}</div>
            <h2 class="auth-title">İlgi alanlarını seç</h2>
            <p class="auth-subtitle">Sana en uygun işletme ve kampanyaları önerebilmemiz için ilgilendiğin kategorileri seç. (En az 1)</p>
            <div class="interest-grid" id="dynamic-interests">
                <div class="spinner"></div><p>Kategoriler yükleniyor...</p>
            </div>
            <div class="selected-count" data-selected-count>0 kategori seçildi</div>
            <button class="primary-button" type="button" data-login-complete data-validate-step="interests">Hesap Oluştur</button>`, true);
        bindInterestCards();
        bindLoginButtons();
        fetch('/api/categories').then(r => r.json()).then(cats => {
            const grid = document.getElementById('dynamic-interests');
            if(grid) {
                grid.innerHTML = cats.map(c => interest(c.id, c.name, c.image || 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=500&q=80')).join('');
                bindInterestCards();
            }
        });
        return;
    }

    authShell(`${brand("brand-card")}
        <h1 class="auth-title">Hoş Geldiniz</h1>
        <p class="auth-subtitle">Devam etmek için bir seçenek belirleyin</p>
        <div class="auth-actions">
            <button class="primary-button" data-auth="login">Giriş Yap</button>
            <button class="outline-button" data-auth="account">Hesap Oluştur</button>
            <div class="divider">VEYA</div>
            <button class="outline-button"><strong style="color:#4285f4">G</strong> Google ile giriş yap</button>
        </div>`, false, false);
    bindAuthButtons();
}

function field(label, icon, placeholder, type = "text", required = false) {
    return `<div class="field"><label>${label}</label><div class="input-wrap">${icon || ""}<input type="${type}" placeholder="${placeholder}"${required ? " required" : ""}></div></div>`;
}

function passwordField(label, showRules, required = false) {
    return `<div class="field password-field">
        <label>${label}</label>
        <div class="input-wrap">${icons.lock}<input type="password" placeholder="••••••••" data-password-input${required ? " required" : ""}></div>
        ${showRules ? `<div class="password-rules" data-password-rules>
            <div data-rule="length"><span></span>En az 8 karakter</div>
            <div data-rule="upper"><span></span>En az 1 büyük harf</div>
            <div data-rule="special"><span></span>En az 1 özel karakter</div>
            <div data-rule="number"><span></span>En az 1 sayı</div>
        </div>` : ""}
    </div>`;
}

function selectField(label, placeholder, role = "", required = false) {
    const attr = role ? ` data-${role}-select` : "";
    return `<div class="field"><label>${label}</label><div class="input-wrap select-wrap"><select${attr}${required ? " required" : ""}><option value="">${placeholder}</option></select>${icons.chevron}</div></div>`;
}

function pillSet(title, items, extra = "", selectedValue = null) {
    return `<div class="field"><label>${title}</label><div class="pill-grid ${extra}" data-pill-group>${items.map((item) => `<button class="pill ${item === selectedValue ? 'active' : ''}" type="button">${item}</button>`).join("")}</div></div>`;
}

function interest(id, name, image, isSelected = false) {
    const style = image ? ` style="background-image:url('${image}')"` : "";
    return `<button class="interest-card ${isSelected ? 'selected' : ''}" type="button" data-id="${id}" data-name="${name}">
        <span class="interest-card-inner">
            <span class="interest-face interest-front"><span>${name}</span></span>
            <span class="interest-face interest-back"${style}><span>${name}</span><span class="check">${icons.check}</span></span>
        </span>
    </button>`;
}

function bindAuthButtons() {
    document.querySelectorAll("[data-auth]").forEach((button) => {
        button.addEventListener("click", () => {
            if (!validateStep(button.dataset.validateStep)) return;
            
            if (button.dataset.validateStep === "profile") {
                window.registrationData = collectRegistrationData();
            } else if (button.dataset.validateStep === "intro") {
                window.registrationData = { ...(window.registrationData || {}), ...collectIntroData() };
            }
            
            renderAuth(button.dataset.auth);
        });
    });
}


window.loadTaxOffices = async function(cityId, officeSelect) {
    console.log('tax city id:', cityId);
    if (!cityId) {
        officeSelect.innerHTML = '<option value="">Önce il seçin</option>';
        officeSelect.disabled = true;
        return;
    }
    officeSelect.innerHTML = '<option value="">Yükleniyor...</option>';
    officeSelect.disabled = true;
    try {
        const url = `/api/locations/cities/${cityId}/tax-offices`;
        console.log('tax office URL:', url);
        
        const res = await fetch(url, { cache: "no-store" });
        
        console.log('status:', res.status);
        console.log('content-type:', res.headers.get('content-type'));
        
        if (!res.ok) throw new Error(`API hatası: ${res.status} ${res.statusText}`);
        
        // Ensure we only parse as JSON if the content type is actually JSON
        const contentType = res.headers.get("content-type");
        if (contentType && contentType.indexOf("application/json") === -1) {
            const text = await res.text();
            console.error("Beklenmeyen yanıt (JSON değil):", text.substring(0, 100));
            throw new Error("Sunucu JSON yerine HTML/Text döndürdü (Bkz. Console)");
        }
        
        const offices = await res.json();
        console.log('tax offices response:', offices);
        
        officeSelect.innerHTML = '<option value="">Vergi dairesi seçin</option>';
        if (Array.isArray(offices) && offices.length > 0) {
            offices.forEach(o => {
                officeSelect.insertAdjacentHTML('beforeend', `<option value="${o.id}">${o.name}</option>`);
            });
            officeSelect.disabled = false;
        } else {
            officeSelect.innerHTML = '<option value="">Vergi dairesi bulunamadı</option>';
        }
    } catch(e) {
        console.error("Tax office fetch error:", e);
        officeSelect.innerHTML = `<option value="">Hata: ${e.message}</option>`;
    }
}

function bindBusinessFormExtra() {
    const taxCitySelect = document.querySelector("[data-tax-city-select]");
    const taxOfficeSelect = document.querySelector("[data-tax-office-select]");
    const categorySelect = document.querySelector("[data-category-select]");

    if (taxCitySelect && taxOfficeSelect) {
        taxOfficeSelect.disabled = true;
        loadCities().then(cities => {
            taxCitySelect.innerHTML = '<option value="">İl seçin</option>';
            cities.forEach(city => {
                taxCitySelect.insertAdjacentHTML('beforeend', `<option value="${city.id}">${city.name}</option>`);
            });
        });
        taxCitySelect.addEventListener("change", (e) => {
            const selectedCityId = e.target.value;
            window.loadTaxOffices(selectedCityId, taxOfficeSelect);
        });
    }

    if (categorySelect) {
        fetch('/api/categories')
            .then(r => r.json())
            .then(cats => {
                cats.forEach(c => categorySelect.insertAdjacentHTML('beforeend', `<option value="${c.id}">${c.name}</option>`));
            })
            .catch(e => console.error("Category fetch error:", e));
    }
}

function collectRegistrationData() {
    const form = document.querySelector(".form-stack");
    if (!form) return {};

    const accountType = document.querySelector(".auth-title")?.innerText.includes("Kurumsal") ? "business" : "individual";

    return {
        accountType: accountType,
        fullName: form.querySelector('input[placeholder="Adınız Soyadınız"]')?.value,
        businessName: accountType === "business" ? form.querySelector('input[placeholder="İşletme Adı"]')?.value : null,
        address: accountType === "business" ? form.querySelector('input[placeholder="Mahalle, cadde, sokak, bina no..."]')?.value : null,
        categoryId: accountType === "business" ? (form.querySelector("[data-category-select]")?.value ? parseInt(form.querySelector("[data-category-select]").value) : null) : null,
        email: form.querySelector('input[type="email"]')?.value,
        password: form.querySelector('input[type="password"]')?.value,
        phone: form.querySelector('input[type="tel"]')?.value,
        city: form.querySelector("[data-city-select] option:checked")?.text,
        cityId: form.querySelector("[data-city-select] option:checked")?.value,
        district: form.querySelector("[data-district-select] option:checked")?.text,
        districtId: form.querySelector("[data-district-select] option:checked")?.value,
        businessType: form.querySelector('input[type="radio"]:checked')?.parentElement.innerText.trim(),
        taxOffice: form.querySelector("[data-tax-office-select] option:checked")?.value ? form.querySelector("[data-tax-office-select] option:checked")?.text : null,
        taxCity: form.querySelector("[data-tax-city-select] option:checked")?.value ? form.querySelector("[data-tax-city-select] option:checked")?.text : null,
        taxNumber: form.querySelector('input[placeholder="1234567890"]')?.value,
        tcKimlikNo: form.querySelector('input[placeholder="12345678901"]')?.value
    };
}

function bindPillGroups() {
    document.querySelectorAll("[data-pill-group]").forEach((group) => {
        group.querySelectorAll(".pill").forEach((button) => {
            button.addEventListener("click", () => {
                group.querySelectorAll(".pill").forEach((item) => item.classList.remove("active"));
                button.classList.add("active");
                group.classList.remove("field-error");
                document.querySelector("[data-step-error]")?.remove();
            });
        });
    });
}

function bindInterestCards() {
    const cards = document.querySelectorAll(".interest-card");
    const counter = document.querySelector("[data-selected-count]");

    const updateCounter = () => {
        const count = document.querySelectorAll(".interest-card.selected").length;
        if (counter) counter.textContent = `${count} kategori seçildi`;
    };

    cards.forEach((card) => {
        card.addEventListener("click", () => {
            card.classList.toggle("selected");
            document.querySelector(".interest-grid")?.classList.remove("field-error");
            document.querySelector("[data-step-error]")?.remove();
            updateCounter();
        });
    });

    updateCounter();
}

function bindLocationSelects() {
    const citySelects = document.querySelectorAll("[data-city-select]");
    citySelects.forEach(async (citySelect) => {
        const row = citySelect.closest(".form-row");
        const districtSelect = row ? row.querySelector("[data-district-select]") : null;
        const cities = await loadCities();

        citySelect.innerHTML = `<option value="">İl seçin</option>`;
        cities.forEach((city) => {
            citySelect.insertAdjacentHTML("beforeend", `<option value="${city.id}">${city.name}</option>`);
        });

        if (districtSelect) {
            districtSelect.innerHTML = `<option value="">Önce il seçin</option>`;
            districtSelect.disabled = true;
        }

        citySelect.addEventListener("change", async () => {
            citySelect.closest(".field")?.classList.remove("field-error");
            document.querySelector("[data-step-error]")?.remove();
            if (!districtSelect) return;
            const cityId = citySelect.value;
            districtSelect.innerHTML = `<option value="">İlçe seçin</option>`;
            districtSelect.disabled = !cityId;
            if (!cityId) return;

            const districts = await loadDistricts(cityId, cities);
            districts.forEach((district) => {
                districtSelect.insertAdjacentHTML("beforeend", `<option value="${district.id || district.name}">${district.name}</option>`);
            });
        });

        districtSelect?.addEventListener("change", () => {
            districtSelect.closest(".field")?.classList.remove("field-error");
            document.querySelector("[data-step-error]")?.remove();
        });
    });
}

async function loadCities() {
    try {
        const response = await fetch("/api/locations/cities");
        if (!response.ok) throw new Error("City API failed");
        const cities = await response.json();
        if (Array.isArray(cities) && cities.length > 0) return cities;
    } catch {
        // Local fallback keeps the form usable before the database is seeded.
    }
    return fallbackLocations.map(({ id, name }) => ({ id, name }));
}

async function loadDistricts(cityId, loadedCities) {
    try {
        const response = await fetch(`/api/locations/cities/${cityId}/districts`);
        if (!response.ok) throw new Error("District API failed");
        const districts = await response.json();
        if (Array.isArray(districts) && districts.length > 0) return districts;
    } catch {
        // Local fallback keeps the form usable before the database is seeded.
    }

    const fallbackCity = fallbackLocations.find((city) => String(city.id) === String(cityId))
        || fallbackLocations.find((city) => city.name === loadedCities.find((item) => String(item.id) === String(cityId))?.name);

    return (fallbackCity?.districts || []).map((name, index) => ({ id: `${cityId}-${index}`, name }));
}

function bindPasswordRules() {
    document.querySelectorAll("[data-password-input]").forEach((input) => {
        const fieldElement = input.closest(".password-field");
        const rulesElement = fieldElement ? fieldElement.querySelector("[data-password-rules]") : null;
        if (!rulesElement) return;

        const update = () => {
            const value = input.value;
            const checks = {
                length: value.length >= 8,
                upper: /[A-ZÇĞİÖŞÜ]/.test(value),
                special: /[^A-Za-z0-9ÇĞİÖŞÜçğıöşü]/.test(value),
                number: /\d/.test(value)
            };

            Object.entries(checks).forEach(([rule, passed]) => {
                const item = rulesElement.querySelector(`[data-rule="${rule}"]`);
                if (item) item.classList.toggle("passed", passed);
            });
        };

        input.addEventListener("input", update);
        input.addEventListener("input", () => {
            input.closest(".field")?.classList.remove("field-error");
            document.querySelector("[data-step-error]")?.remove();
        });
        input.addEventListener("focus", () => rulesElement.classList.add("visible"));
        input.addEventListener("blur", () => rulesElement.classList.toggle("visible", input.value.length > 0));
        update();
    });
}

function bindLoginButtons() {
    document.querySelectorAll("[data-login-complete]").forEach((button) => {
        button.addEventListener("click", async () => {
            if (!validateStep(button.dataset.validateStep)) return;
            
            button.disabled = true;
            const originalText = button.innerText;
            button.innerText = "Lütfen Bekleyin...";

            try {
                let response;
                if (originalText === "Giriş Yap") {
                    const form = document.querySelector(".form-stack");
                    const email = form.querySelector('input[type="email"]').value;
                    const password = form.querySelector('input[type="password"]').value;
                    
                    response = await fetch("/api/auth/login", {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        body: JSON.stringify({ email, password })
                    });
                } else {
                    if (button.dataset.validateStep === "profile") {
                        window.registrationData = collectRegistrationData();
                    } else if (button.dataset.validateStep === "interests") {
                        window.registrationData = { ...(window.registrationData || {}), ...collectInterestsData() };
                    }
                    const data = window.registrationData || {};
                    response = await fetch("/api/auth/register", {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        body: JSON.stringify(data)
                    });
                }

                if (!response.ok) {
                    const err = await response.json();
                    throw new Error(err.message || "Bir hata oluştu.");
                }

                localStorage.setItem(AUTH_KEY, "true");
                window.history.pushState({}, "", "/");
                renderHome("home");
            } catch (error) {
                alert(error.message);
                button.disabled = false;
                button.innerText = originalText;
            }
        });
    });
}

function validateStep(step) {
    if (!step) return true;

    if (step === "profile") {
        const form = document.querySelector(".form-stack");
        if (!form) return true;

        let isValid = true;
        form.querySelectorAll("[required]").forEach((input) => {
            const fieldElement = input.closest(".field") || input.closest(".check-row");
            const valid = input.type === "checkbox" ? input.checked : Boolean(input.value.trim()) && input.checkValidity();
            fieldElement?.classList.toggle("field-error", !valid);
            if (!valid) isValid = false;
        });

        const password = form.querySelector("[data-password-input]");
        const passwordValid = !password || isPasswordValid(password.value);
        password?.closest(".field")?.classList.toggle("field-error", !passwordValid);
        if (!passwordValid) isValid = false;

        if (!isValid) showStepError("Lütfen zorunlu alanları doğru şekilde doldurun.");
        return isValid;
    }

    if (step === "intro") {
        const groups = [...document.querySelectorAll("[data-pill-group]")];
        const isValid = groups.every((group) => group.querySelector(".pill.active"));
        groups.forEach((group) => group.classList.toggle("field-error", !group.querySelector(".pill.active")));
        if (!isValid) showStepError("Lütfen zorunlu seçimleri tamamlayın.");
        return isValid;
    }

    if (step === "interests") {
        const isValid = document.querySelectorAll(".interest-card.selected").length > 0;
        document.querySelector(".interest-grid")?.classList.toggle("field-error", !isValid);
        if (!isValid) showStepError("Lütfen en az 1 ilgi alanı seçin.");
        return isValid;
    }

    return true;
}

function isPasswordValid(value) {
    return value.length >= 8
        && /[A-ZÇĞİÖŞÜ]/.test(value)
        && /[^A-Za-z0-9ÇĞİÖŞÜçğıöşü]/.test(value)
        && /\d/.test(value);
}

function showStepError(message) {
    let error = document.querySelector("[data-step-error]");
    if (!error) {
        error = document.createElement("div");
        error.className = "step-error";
        error.dataset.stepError = "";
        const form = document.querySelector(".form-stack") || document.querySelector(".auth-card");
        form?.appendChild(error);
    }
    error.textContent = message;
}

function bindGlobalActions() {
    const searchForm = document.querySelector(".chat-form") || document.querySelector("[data-yeri-search]");
    if (searchForm) {
        searchForm.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!isAuthenticated()) {
                openYeriLoginModal();
                return;
            }
            
            const input = searchForm.querySelector("input");
            const message = input.value.trim();
            if (!message) return;
            
            input.value = "";
            const chatScroll = document.querySelector(".chat-scroll");
            if (!chatScroll) return;

            const time = new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
            
            const userMsg = document.createElement("div");
            userMsg.className = "message user";
            userMsg.innerHTML = `${message}<span class="msg-time">${time} <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" class="double-check"><path d="m18 6-11 11-5-5"/><path d="m22 6-11 11-5-5" stroke-dasharray="16" stroke-dashoffset="16" opacity="0.6"/></svg></span>`;
            chatScroll.appendChild(userMsg);
            chatScroll.scrollTop = chatScroll.scrollHeight;

            const aiMsg = document.createElement("div");
            aiMsg.className = "message ai";
            aiMsg.innerHTML = `<div class="msg-content">Yeri senin için en uygun yerleri arıyor...<span class="msg-time">${time}</span></div>`;
            chatScroll.appendChild(aiMsg);
            chatScroll.scrollTop = chatScroll.scrollHeight;
            
            // disable form submission while processing
            const sendBtn = searchForm.querySelector("button[type='submit']");
            if (sendBtn) sendBtn.disabled = true;

            try {
                const res = await fetch("/api/chat", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ 
                        message,
                        previousResultIds: window.yeriChatState?.lastResultIds 
                    })
                });
                const data = await res.json();
                
                let html = `${(data.message || "").replace(/\n/g, "<br>")}`;
                
                if (data.action === "search" && data.results && data.results.length > 0) {
                    if (!window.yeriChatState) window.yeriChatState = {};
                    window.yeriChatState.lastResultIds = data.results.map(r => r.id);
                    window.yerbulMapState.currentBusinesses = data.results;
                    window.yerbulMapState.isPlan = false;
                    
                    html += `<div style="display:flex; flex-direction:column; gap:16px; margin-top:16px;">`;
                    data.results.forEach((b, idx) => {
                        const distance = b.distance ? String(b.distance) : "0.5";
                        const isFav = isFavorite(b.id);
                        const favColor = isFav ? "var(--primary-dark)" : "var(--muted)";
                        const favIcon = isFav ? icons.heartFilled : icons.heart;
                        
                        const bNameSafe = (b.name||'').replace(/'/g, "\\'");
                        
                        let bImgSafe = b.coverImagePath;
                        if (!bImgSafe) {
                            if (b.category === 'Market') bImgSafe = 'https://images.unsplash.com/photo-1604719312566-8912e9227c6a?auto=format&fit=crop&w=800&q=80';
                            else if (b.category === 'Restoran') bImgSafe = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80';
                            else if (b.category === 'Kafe') bImgSafe = 'https://images.unsplash.com/photo-1501339847302-ac426a4a7cbb?auto=format&fit=crop&w=800&q=80';
                            else if (b.category === 'Eczane') bImgSafe = 'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80';
                            else bImgSafe = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80';
                        }
                        
                        html += `
                        <div class="recommendation-card" data-card-id="${b.id}" style="width:100%; max-width:320px; padding:10px; background:#fff; border-radius:12px; border:1px solid var(--line); display:flex; flex-direction:column; overflow:hidden; box-shadow:0 4px 12px rgba(0,0,0,0.04); font-size:13px; transition: transform 0.2s ease, box-shadow 0.2s ease;">
                            <div style="display:flex; gap:10px;">
                                <div style="width:80px; height:80px; border-radius:8px; flex-shrink:0; background-image:url('${bImgSafe}'); background-size:cover; background-position:center;"></div>
                                <div style="flex:1; display:flex; flex-direction:column; justify-content:center;">
                                    <div style="display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:4px;">
                                        <div style="font-weight:700; color:var(--text); font-size:14px; display:-webkit-box; -webkit-line-clamp:2; -webkit-box-orient:vertical; overflow:hidden; line-height:1.2;">${b.name}</div>
                                        ${b.rating ? `<span style="background:var(--soft); color:var(--primary-dark); padding:2px 6px; border-radius:6px; font-weight:700; font-size:12px;">★ ${b.rating}</span>` : ''}
                                    </div>
                                    <div style="color:var(--muted); font-size:12px; display:flex; gap:6px; margin-bottom:4px;">
                                        <span>${b.category}</span>
                                        <span>•</span>
                                        <span>${distance} km</span>
                                        ${b.openTime && b.closeTime ? `<span>•</span><span style="color:var(--green)">Açık</span>` : ''}
                                    </div>
                                    ${b.hasCampaign ? `<div style="display:inline-flex; align-items:center; gap:4px; font-size:11px; background:#fef3c7; color:#b45309; padding:2px 6px; border-radius:4px; font-weight:600; width:fit-content; margin-bottom:4px;">${icons.spark} Kampanya</div>` : ''}
                                    ${b.recommendationReason ? `<div style="font-size:12px; color:var(--blue); font-style:italic; display:-webkit-box; -webkit-line-clamp:2; -webkit-box-orient:vertical; overflow:hidden; line-height:1.3;">"${b.recommendationReason}"</div>` : ''}
                                </div>
                            </div>
                            <div style="margin-top:10px; display:flex; flex-wrap:wrap; gap:6px;">
                                <button class="primary-button" onclick="focusBusinessOnMap(${b.id})" style="flex:1; height:32px; padding:0 8px; font-size:12px; display:flex; justify-content:center; align-items:center; gap:4px;">
                                    ${icons.target} Haritada Göster
                                </button>
                                <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${b.id}'); route();" style="flex:1; height:32px; padding:0 8px; font-size:12px;">
                                    Detay
                                </button>
                                <button class="outline-button ${isFav ? 'saved' : ''}" onclick="window.toggleFavoriteAction(this, ${b.id}, '${bNameSafe}', ${b.categoryId || 0}, ${b.rating || 8}, '${bImgSafe}', '${b.openTime || ''}', '')" style="height:32px; padding:0 10px; color:${favColor};">
                                    ${favIcon}
                                </button>
                            </div>
                        </div>`;
                    });
                    html += `</div>`;
                    window.renderMapMarkers();
                } else if (data.action === "decision" && data.winner) {
                    if (!window.yeriChatState) window.yeriChatState = {};
                    const allResults = [data.winner, ...(data.alternatives || [])];
                    window.yeriChatState.lastResultIds = allResults.map(r => r.id);
                    window.yerbulMapState.currentBusinesses = allResults;
                    window.yerbulMapState.isPlan = false;

                    html += `<div style="display:flex; flex-direction:column; gap:16px; margin-top:16px;">`;
                    
                    html += `
                    <div class="decision-winner-card" data-card-id="${data.winner.id}" style="width:100%; max-width:320px; background: linear-gradient(145deg, #fffbeb, #fef3c7); border-radius:12px; border:2px solid #fbbf24; display:flex; flex-direction:column; overflow:hidden; box-shadow:0 4px 16px rgba(251, 191, 36, 0.2); font-size:13px; transition: transform 0.2s ease;">
                        <div style="background: #f59e0b; color: white; padding: 6px 12px; font-weight: 700; font-size: 13px; display: flex; align-items: center; gap: 6px;">
                            ✨ Yeri'nin Seçimi
                        </div>
                        <div style="padding:10px; display:flex; flex-direction:column; gap:6px;">
                            <div style="display:flex; justify-content:space-between; align-items:center;">
                                <div style="font-weight:800; color:#92400e; font-size:15px; display:-webkit-box; -webkit-line-clamp:2; -webkit-box-orient:vertical; overflow:hidden; line-height:1.2;">${data.winner.name}</div>
                                <div style="background:#fef3c7; color:#b45309; padding:2px 6px; border-radius:8px; font-weight:800; font-size:12px; border: 1px solid #fcd34d;">
                                    ${data.winner.decisionScore}% Uyum
                                </div>
                            </div>
                            <div style="color:#b45309; font-size:12px; display:flex; gap:6px; margin-bottom:2px;">
                                <span>${data.winner.category}</span>
                                <span>•</span>
                                <span>${data.winner.distance ? String(data.winner.distance) : "0.5"} km</span>
                                <span>•</span>
                                <span>★ ${data.winner.rating || 'N/A'}</span>
                            </div>
                            <div style="display:flex; flex-wrap:wrap; gap:4px;">
                                ${(data.winner.matchReasons || []).map(r => `<span style="background:white; color:#d97706; border:1px solid #fde68a; padding:2px 6px; border-radius:12px; font-size:11px; font-weight:600;">✓ ${r}</span>`).join('')}
                            </div>
                            <div style="font-size:12px; color:#92400e; font-style:italic; background:rgba(255,255,255,0.5); padding:6px; border-radius:8px; margin-top:2px; display:-webkit-box; -webkit-line-clamp:3; -webkit-box-orient:vertical; overflow:hidden; line-height:1.3;">
                                "${data.message}"
                            </div>
                        </div>
                        <div style="padding: 10px; background: rgba(255,255,255,0.6); border-top: 1px solid #fde68a; display: flex; flex-wrap:wrap; gap: 6px;">
                            <button class="primary-button" onclick="focusBusinessOnMap(${data.winner.id})" style="flex: 1; height:32px; padding:0 8px; font-size: 12px; display: flex; justify-content: center; align-items: center; gap: 4px; background: #f59e0b; border-color: #f59e0b; color: white;">
                                ${icons.target} Haritada Göster
                            </button>
                            <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${data.winner.id}'); route();" style="flex: 1; height:32px; padding:0 8px; font-size: 12px; border-color: #fcd34d; color: #b45309;">
                                Detay
                            </button>
                        </div>
                    </div>`;

                    if (data.alternatives && data.alternatives.length > 0) {
                        html += `<div style="font-weight: 700; color: var(--text); font-size: 13px; margin-top: 8px;">Diğer güçlü seçenekler:</div>`;
                        data.alternatives.forEach(b => {
                            html += `
                            <div class="recommendation-card" data-card-id="${b.id}" style="width:100%; max-width:320px; background:#fff; border-radius:12px; border:1px solid var(--line); display:flex; flex-direction:column; overflow:hidden; box-shadow:0 4px 12px rgba(0,0,0,0.04); font-size:13px;">
                                <div style="padding:10px; display:flex; flex-direction:column;">
                                    <div style="display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:4px;">
                                        <div style="font-weight:700; color:var(--text); font-size: 13px;">${b.name}</div>
                                        <span style="background:var(--soft); color:var(--primary-dark); padding:2px 6px; border-radius:6px; font-weight:700; font-size:11px;">${b.decisionScore}% Uyum</span>
                                    </div>
                                    <div style="display:flex; flex-wrap:wrap; gap:4px; margin-top: 2px;">
                                        ${(b.matchReasons || []).map(r => `<span style="background:var(--bg); color:var(--muted); padding:2px 6px; border-radius:12px; font-size:11px;">✓ ${r}</span>`).join('')}
                                    </div>
                                </div>
                                <div style="padding: 8px 10px; background: #f8fafc; border-top: 1px solid var(--line); display: flex; gap: 6px;">
                                    <button class="outline-button" onclick="focusBusinessOnMap(${b.id})" style="flex: 1; height:32px; padding: 0 8px; font-size: 12px;">${icons.target} Haritada Göster</button>
                                </div>
                            </div>`;
                        });
                    }
                    html += `</div>`;
                    window.renderMapMarkers();
                } else if (data.action === "plan") {
                    if (!window.yeriChatState) window.yeriChatState = {};
                    window.yeriChatState.currentPlan = data.results;
                    window.yeriChatState.lastResultIds = data.results.map(r => r.id);
                    
                    window.yerbulMapState.currentBusinesses = data.results;
                    window.yerbulMapState.isPlan = true;
                    
                    let planHtml = renderPlanCard(data.results);
                    html += planHtml;
                    window.renderMapMarkers();
                } else if (data.action === "replace_stop") {
                    if (window.yeriChatState && window.yeriChatState.currentPlan) {
                        let idx = data.targetIndex;
                        if (idx >= 0 && idx < window.yeriChatState.currentPlan.length) {
                            window.yeriChatState.currentPlan[idx] = data.newStop;
                            window.yeriChatState.lastResultIds = window.yeriChatState.currentPlan.map(r => r.id);
                        }
                        
                        window.yerbulMapState.currentBusinesses = window.yeriChatState.currentPlan;
                        window.yerbulMapState.isPlan = true;
                        
                        let planHtml = renderPlanCard(window.yeriChatState.currentPlan);
                        html += planHtml;
                        window.renderMapMarkers();
                    } else {
                        html += `<div style="font-size:12px; color:var(--muted); margin-top:8px;">Plan bulunamadı. Lütfen yeni bir plan oluşturun.</div>`;
                    }
                } else if (data.action === "discovery") {
                    window.yeriChatState.lastResultIds = data.ids;
                    let discHtml = `<div style="display:flex; flex-direction:column; gap:8px; margin-top:12px; width:100%; max-width:320px;">
                        <div style="font-weight: 700; color: var(--primary-dark); font-size: 14px; margin-bottom: 4px;">✨ Yeri bugün senin için seçti</div>
                        <div style="display:flex; flex-direction:column; gap:8px;">`;
                    
                    data.results.forEach(item => {
                        discHtml += `
                        <div class="recommendation-card" data-card-id="${item.id}" style="background:#fff; border-radius:8px; border:1px solid var(--line); display:flex; flex-direction:column; overflow:hidden; box-shadow:0 2px 8px rgba(0,0,0,0.02); font-size:12px; transition: transform 0.2s ease;">
                            <div style="padding:8px 12px; display:flex; flex-direction:column; gap:4px;">
                                <div style="display:flex; align-items:center; gap:6px;">
                                    <span style="font-size:14px;">${item.icon}</span>
                                    <span style="font-weight:700; color:var(--text); font-size: 13px;">${item.category}</span>
                                </div>
                                <div style="font-size:13px; color:var(--text); font-weight:600; padding-left:22px;">${item.name}</div>
                                <div style="font-size:11px; color:var(--muted); padding-left:22px;">${item.distance ? item.distance.toFixed(1) : "0.5"} km</div>
                            </div>
                            <div style="padding: 6px 8px; background: #f8fafc; border-top: 1px solid var(--line); display: flex; gap: 6px;">
                                <button class="outline-button" onclick="focusBusinessOnMap(${item.id})" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px;">
                                    Haritada Göster
                                </button>
                                <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${item.id}'); route();" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px;">
                                    Detay
                                </button>
                            </div>
                        </div>`;
                    });
                    discHtml += `</div></div>`;
                    html += discHtml;
                } else if (data.action === "compare") {
                    window.yerbulMapState.currentBusinesses = data.results;
                    window.yerbulMapState.isPlan = false;
                    
                    let compareHtml = renderCompareCard(data.results, data.winnerId);
                    html += compareHtml;
                    window.renderMapMarkers();
                } else if (data.action === "map_focus" && data.businessId) {
                    setTimeout(() => focusBusinessOnMap(data.businessId), 500);
                } else if (data.action === "open_detail" && data.businessId) {
                    setTimeout(() => {
                        window.history.pushState({}, '', '/business-detail?id=' + data.businessId); 
                        route();
                    }, 500);
                } else if (data.action === "favorite" && data.businessId) {
                    setTimeout(() => {
                        if (!isFavorite(data.businessId)) {
                            let favs = JSON.parse(localStorage.getItem('yerbul_favorites') || '[]');
                            favs.push({ id: data.businessId, name: 'Kaydedilen İşletme', categoryId: 1, rating: 5, imageUrl: '', openTime: '', address: '' });
                            localStorage.setItem('yerbul_favorites', JSON.stringify(favs));
                        }
                    }, 500);
                } else if (data.action === "show_route") {
                    if (window.yeriChatState && window.yeriChatState.currentPlan && window.yeriChatState.currentPlan.length >= 2) {
                        window.yerbulMapState.currentBusinesses = window.yeriChatState.currentPlan;
                        window.yerbulMapState.isPlan = true;
                        window.renderMapMarkers();
                        setTimeout(() => {
                            const mapSection = document.querySelector(".map-section");
                            if (mapSection) mapSection.scrollIntoView({ behavior: 'smooth' });
                        }, 100);
                    } else {
                        html = "Önce sana bir rota oluşturalım.";
                    }
                } else if (!data.results || data.results.length === 0) {
                    // Empty state actions
                    html += `<div style="display:flex; flex-direction:column; gap:8px; margin-top:12px;">
                        <button class="outline-button" onclick="document.querySelector('.chat-form input').value='Daha uzağa bak'; document.querySelector('.chat-form').dispatchEvent(new Event('submit'))" style="font-size:13px; text-align:left; padding:8px 12px;">🔍 Daha uzağa bak</button>
                        <button class="outline-button" onclick="document.querySelector('.chat-form input').value='Kampanya şartını kaldır'; document.querySelector('.chat-form').dispatchEvent(new Event('submit'))" style="font-size:13px; text-align:left; padding:8px 12px;">❌ Kampanya şartını kaldır</button>
                    </div>`;
                }

                aiMsg.querySelector(".msg-content").innerHTML = `${html}<span class="msg-time">${time}</span>`;
                
                // Replaced inline hover logic because it's handled by bindHoverEffects internally.
                
            } catch (err) {
                console.error(err);
                aiMsg.querySelector(".msg-content").innerHTML = `Yeri şu anda sana cevap veremiyor. Daha sonra tekrar dener misin?<span class="msg-time">${time}</span>`;
            }
            if (sendBtn) sendBtn.disabled = false;
            chatScroll.scrollTop = chatScroll.scrollHeight;
        });
    }

    const searchInput = document.querySelector("[data-yeri-search]");
    if (searchInput) {
        searchInput.addEventListener("click", () => {
            if (!isAuthenticated()) openYeriLoginModal();
        });
    }

    const logout = document.querySelector("[data-logout]");
    if (logout) {
        logout.addEventListener("click", () => {
            localStorage.removeItem(AUTH_KEY);
            renderHome("home");
        });
    }

    // --- Map Controls: Zoom ---
    const zoomControls = document.querySelectorAll('.zoom-controls .map-control');
    if (zoomControls.length >= 2) {
        const changeMapZoom = (delta) => {
            if (window.mapInstance) {
                window.mapInstance.zoomTo(window.mapInstance.getZoom() + delta, {duration: 300});
            }
        };
        const zIn = zoomControls[0].cloneNode(true);
        const zOut = zoomControls[1].cloneNode(true);
        zoomControls[0].parentNode.replaceChild(zIn, zoomControls[0]);
        zoomControls[1].parentNode.replaceChild(zOut, zoomControls[1]);
        
        zIn.addEventListener('click', () => changeMapZoom(1));
        zOut.addEventListener('click', () => changeMapZoom(-1));
    }

    // --- Map Controls: Locate Me ---
    const locateBtn = document.querySelector('.locate-me-btn');
    if (locateBtn) {
        const newLocateBtn = locateBtn.cloneNode(true);
        locateBtn.parentNode.replaceChild(newLocateBtn, locateBtn);
        newLocateBtn.addEventListener('click', () => {
            if (!navigator.geolocation) {
                alert("Tarayıcınız konum özelliğini desteklemiyor.");
                return;
            }
            newLocateBtn.innerHTML = `<span class="spinner" style="width:14px; height:14px; border-width:2px; margin-right:4px;"></span> Aranıyor...`;
            
            navigator.geolocation.getCurrentPosition((pos) => {
                const lat = pos.coords.latitude;
                const lng = pos.coords.longitude;
                
                if (window.mapInstance) {
                    window.mapInstance.flyTo({ center: [lng, lat], zoom: 16 });
                    
                    if (window.yerbulMapState.userMarker) {
                        window.yerbulMapState.userMarker.setLngLat([lng, lat]);
                    } else {
                        const userPin = document.createElement('div');
                        userPin.className = 'user-location-marker';
                        userPin.style.zIndex = '10000';
                        userPin.innerHTML = `
                            <div class="user-location-visual">
                                <svg viewBox="0 0 24 24" fill="currentColor">
                                  <path d="M12,2A2,2 0 0,1 14,4A2,2 0 0,1 12,6A2,2 0 0,1 10,4A2,2 0 0,1 12,2M10.5,7H13.5A2,2 0 0,1 15.5,9V14.5H14V22H10V14.5H8.5V9A2,2 0 0,1 10.5,7Z"/>
                                </svg>
                            </div>
                        `;
                        
                        window.yerbulMapState.userMarker = new maplibregl.Marker({ element: userPin, anchor: 'bottom' })
                            .setLngLat([lng, lat])
                            .addTo(window.mapInstance);
                    }
                }
                
                newLocateBtn.innerHTML = `${icons.target} Konum Bulundu`;
                setTimeout(() => { newLocateBtn.innerHTML = `${icons.target} Konumumu Bul`; }, 3000);
            }, (err) => {
                newLocateBtn.innerHTML = `${icons.target} Konumumu Bul`;
                alert("Konum alınamadı. Lütfen tarayıcı ayarlarına izin verin.");
            });
        });
    }

    bindHoverEffects();
}

window.highlightBusinessPin = function(id) {
    const cards = document.querySelectorAll(".result-card, .plan-card, .recommendation-card");
    const pins = document.querySelectorAll(".pin");
    const mapMascot = document.querySelector(".map-mascot");
    const mapFrame = document.querySelector(".map-frame");

    cards.forEach(c => c.classList.remove("selected"));
    pins.forEach(p => {
        p.classList.remove("selected");
        const aura = p.querySelector(".aura");
        if (aura) aura.remove();
    });

    // Normalize IDs for comparison
    const targetId = String(id);

    const card = Array.from(cards).find(c => (c.dataset.id === targetId || c.dataset.cardId === targetId));
    if (card) card.classList.add("selected");

    const pin = Array.from(pins).find(p => (p.dataset.businessId === targetId));
    
    if (pin) {
        pin.classList.add("selected");
        if (!pin.querySelector(".aura")) {
            pin.insertAdjacentHTML('afterbegin', '<div class="aura"></div>');
        }

        if (mapMascot) {
            const mapSection = document.querySelector(".map-section");
            if (!mapSection) return;
            const pinRect = pin.getBoundingClientRect();
            const sectionRect = mapSection.getBoundingClientRect();
            
            // Calculate pin position relative to .map-section
            let relativeLeft = pinRect.left - sectionRect.left;
            let relativeTop = pinRect.top - sectionRect.top;

            let yeriRectBefore = mapMascot.getBoundingClientRect();
            let yeriLeft = relativeLeft + 40; // Default: right of pin
            let yeriTop = relativeTop - 30;   // Default: slightly above
            
            if (relativeLeft > sectionRect.width - 100) {
                yeriLeft = relativeLeft - 80;
            }
            if (relativeTop > sectionRect.height - 100) {
                yeriTop = relativeTop - 80;
            }

            // Ensure Yeri doesn't go completely out of bounds
            yeriLeft = Math.max(24, Math.min(yeriLeft, sectionRect.width - 80));
            yeriTop = Math.max(24, Math.min(yeriTop, sectionRect.height - 100));

            mapMascot.style.left = `${yeriLeft}px`;
            mapMascot.style.top = `${yeriTop}px`;
            mapMascot.style.transform = `translate(0, 0)`; 
            mapMascot.classList.add("flying");

            // Give the browser a tick to update bounding rect before logging
            setTimeout(() => {
                let yeriRectAfter = mapMascot.getBoundingClientRect();
                
                // Adjust popup position if it overflows map boundaries
                const popup = pin.querySelector('.pin-card');
                if (popup) {
                    popup.className = "pin-card"; // reset
                    const pRect = popup.getBoundingClientRect();
                    if (pinRect.left + pRect.width > sectionRect.right - 20) {
                        popup.classList.add("popup-left");
                    }
                    if (pinRect.top - (pRect.height/2) < sectionRect.top + 20) {
                        popup.classList.add("popup-bottom");
                    } else if (pinRect.bottom + (pRect.height/2) > sectionRect.bottom - 20) {
                        popup.classList.add("popup-top");
                    }
                }

                console.log("[MAP TEST] focus details:", {
                    clickedBusinessId: targetId,
                    "marker selector used": `[data-business-id="${targetId}"]`,
                    "marker found": !!pin,
                    "marker dataset businessId": pin.dataset.businessId,
                    "marker bounding rect": pinRect,
                    "map section bounding rect": sectionRect,
                    "Yeri element found": true,
                    "Yeri bounding rect BEFORE": yeriRectBefore,
                    "Yeri bounding rect AFTER": yeriRectAfter,
                    "final marker classes": pin.className,
                    "final Yeri inline top": mapMascot.style.top,
                    "final Yeri inline left": mapMascot.style.left,
                    "final Yeri transform": mapMascot.style.transform
                });
            }, 10);

            if (mapMascot.flyTimeout) clearTimeout(mapMascot.flyTimeout);

            mapMascot.flyTimeout = setTimeout(() => {
                mapMascot.classList.remove("flying");
            }, 1200);
        }
    } else {
        console.warn("[MAP TEST] marker not found for id", targetId);
    }
};

function bindHoverEffects() {
    const cards = document.querySelectorAll(".result-card, .plan-card, .recommendation-card");
    const pins = document.querySelectorAll(".pin");

    cards.forEach(card => {
        card.addEventListener("mouseenter", () => window.highlightBusinessPin(card.dataset.id || card.dataset.cardId));
    });
    
    pins.forEach(pin => {
        pin.addEventListener("mouseenter", () => window.highlightBusinessPin(pin.dataset.businessId));
        pin.addEventListener("mouseleave", () => {
            if (window.yerbulMapState.selectedBusinessId !== pin.dataset.businessId) {
                pin.classList.remove("selected", "hovered");
            }
        });
    });
}

function openYeriLoginModal() {
    if (document.querySelector(".yeri-modal-backdrop")) return;

    const modal = document.createElement("div");
    modal.className = "yeri-modal-backdrop";
    modal.innerHTML = `<section class="yeri-modal" role="dialog" aria-modal="true" aria-labelledby="yeri-modal-title">
        <header class="yeri-modal-head">
            <span class="mini-yeri-icon">${icons.spark}</span>
            <div><h2 id="yeri-modal-title">Yeri</h2><p>Yapay zeka asistanın ile şehri keşfet</p></div>
            <button class="modal-close" aria-label="Kapat">×</button>
        </header>
        <div class="yeri-modal-body">
            <div class="login-required-icon">${icons.arrowLeft}</div>
            <h3>Üyelik Gerekli</h3>
            <p>Yeri'yi kullanmak için lütfen giriş yapın veya hesap oluşturun.</p>
            <a class="primary-button" href="/auth">${icons.arrowLeft} Giriş Yap</a>
        </div>
        <form class="yeri-modal-input">
            <input disabled placeholder="Giriş yapın...">
            <button disabled aria-label="Gönder">${icons.search}</button>
        </form>
    </section>`;
    document.body.appendChild(modal);

    modal.addEventListener("click", (event) => {
        if (event.target === modal || event.target.closest(".modal-close")) {
            modal.remove();
        }
    });
}

function yeriMascot() {
    return `<aside class="yeri-mascot" aria-label="Yeri asistan">
        <model-viewer src="/yeri.glb" autoplay style="width: 100%; height: 100%; background-color: transparent;"></model-viewer>
        <div class="yeri-name">Yeri</div>
    </aside>`;
}

async function renderBusiness() {
    const params = new URLSearchParams(window.location.search);
    const id = parseInt(params.get("id"));
    
    if (!id) {
        app.innerHTML = '<div class="app-shell"><main class="content-page" style="padding: 2rem;"><h1>İşletme ID bulunamadı</h1><button class="outline-button" onclick="window.history.back()">Geri Dön</button></main></div>';
        return;
    }

    app.innerHTML = `<div class="app-shell"><main class="content-page"><div class="campaigns-loading"><div class="spinner"></div><p>İşletme yükleniyor...</p></div></main></div>`;

    try {
        const response = await fetch(`/api/businesses/${id}`);
        if (!response.ok) throw new Error("İşletme bulunamadı");
        
        const business = await response.json();
        
        const categoryMap = {1: 'Restoran', 2: 'Kafe', 7: 'Market', 8: 'Eczane'};
        const categoryName = categoryMap[business.categoryId] || 'İşletme';
        
        let imageUrl = business.coverImagePath;
        if (!imageUrl) {
            if (categoryName === 'Market') imageUrl = 'https://images.unsplash.com/photo-1604719312566-8912e9227c6a?auto=format&fit=crop&w=800&q=80';
            else if (categoryName === 'Restoran') imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80';
            else if (categoryName === 'Kafe') imageUrl = 'https://images.unsplash.com/photo-1501339847302-ac426a4a7cbb?auto=format&fit=crop&w=800&q=80';
            else if (categoryName === 'Eczane') imageUrl = 'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80';
            else imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80';
        }

        // Fetch campaigns for this business
        let activeCampaignHtml = '';
        let hasCampaign = false;
        try {
            const campRes = await fetch('/api/campaigns');
            if (campRes.ok) {
                const allCampaigns = await campRes.json();
                const today = new Date();
                today.setHours(0, 0, 0, 0);
                const businessCampaigns = allCampaigns.filter(c => {
                    const end = new Date(c.endDate);
                    end.setHours(0, 0, 0, 0);
                    return c.businessId === id && end >= today;
                });
                hasCampaign = businessCampaigns.length > 0;
                if (hasCampaign) {
                    activeCampaignHtml = `
                        <div class="panel" style="margin-top: 24px; border: 1px solid #fed7aa; background: #fff7ed; padding: 20px; border-radius: 16px;">
                            <h3 style="margin: 0 0 16px 0; color: #ea580c; font-size: 16px; display: flex; align-items: center; gap: 8px;">
                                ${icons.spark} Bu işletmede fırsat var
                            </h3>
                            <div style="display: flex; flex-direction: column; gap: 16px;">
                                ${businessCampaigns.map(c => `
                                    <div style="display: flex; justify-content: space-between; align-items: center; gap: 16px;">
                                        <div>
                                            <h4 style="margin: 0 0 4px 0; font-size: 16px; color: var(--text);">${c.title}</h4>
                                            <p style="margin: 0 0 8px 0; font-size: 13px; color: var(--muted);">${c.description}</p>
                                            <span style="font-size: 12px; font-weight: 500; color: #ea580c; display: inline-flex; align-items: center; gap: 4px;">
                                                <svg style="width: 14px; height: 14px;" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z"></path></svg>
                                                ${getRemainingTimeText(c.endDate)}
                                            </span>
                                        </div>
                                        <button class="primary-button outline" onclick="document.querySelector('.campaigns-link').click(); setTimeout(() => document.querySelector('[data-campaign-id=\\'${c.id}\\']').click(), 500);" style="white-space: nowrap; font-size: 13px; padding: 6px 12px; border-color: #fdba74; color: #ea580c;">Kampanyayı Gör</button>
                                    </div>
                                `).join('')}
                            </div>
                        </div>
                    `;
                }
            }
        } catch (e) {
            console.error('Failed to fetch campaigns', e);
        }

        const ratingNum = parseFloat(business.rating || '8.7');
        const isHighlyRated = ratingNum >= 8.0;
        
        let insightText = "";
        if (isHighlyRated && hasCampaign) {
            insightText = "Yüksek puanı ve aktif kampanyasıyla şu an en iyi seçeneklerden biri.";
        } else if (isHighlyRated) {
            insightText = "Yakınlığı ve yüksek puanıyla güçlü seçeneklerden biri.";
        } else if (hasCampaign) {
            insightText = "Şu anda aktif bir kampanyası da bulunuyor, değerlendirmelisin.";
        } else {
            insightText = "Konumuna yakın, değerlendirebileceğin seçeneklerden biri.";
        }

        const isFav = isFavorite(business.id);
        const favIcon = isFav ? icons.heartFilled : icons.heart;
        const favText = isFav ? 'Kaydedildi' : 'Kaydet';
        const favColor = isFav ? '#ef4444' : '';

        const bizNameSafe = (business.name || '').replace(/'/g, "\\'");
        const bizImgSafe = (imageUrl || '').replace(/'/g, "\\'");
        const bizAddrSafe = (business.address || '').replace(/'/g, "\\'");

        app.innerHTML = `<div class="app-shell">
            ${topbar()}
            <main class="content-page" style="padding-bottom: 100px;">
                <div class="content-wrap" style="max-width: 800px; margin: 0 auto; padding-top: 24px;">
                    
                    <div style="background: #fff; border-radius: 20px; overflow: hidden; box-shadow: 0 4px 20px rgba(0,0,0,0.06); margin-bottom: 24px;">
                        <!-- Minimal Hero Image -->
                        <div style="width: 100%; height: 200px; background-image: url('${imageUrl}'); background-size: cover; background-position: center; position: relative;">
                            <div style="position: absolute; top: 16px; left: 16px; background: rgba(255,255,255,0.9); backdrop-filter: blur(4px); padding: 6px 12px; border-radius: 8px; font-size: 13px; font-weight: 600; color: var(--blue); display: flex; align-items: center; gap: 6px; box-shadow: 0 2px 8px rgba(0,0,0,0.1);">
                                ${icons.grid} ${categoryName}
                            </div>
                        </div>
                        
                        <div style="padding: 24px;">
                            <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; margin-bottom: 16px;">
                                <div>
                                    <h1 style="margin: 0 0 8px 0; font-size: 24px; color: var(--text);">${business.name}</h1>
                                    <div style="display: flex; flex-wrap: wrap; gap: 8px; align-items: center; font-size: 13px; color: var(--muted);">
                                        <span style="display: flex; align-items: center; gap: 4px; background: #f1f5f9; padding: 4px 8px; border-radius: 6px; font-weight: 500; color: #475569;">${icons.target} Yakınında</span>
                                        ${isHighlyRated ? `<span style="display: flex; align-items: center; gap: 4px; background: #f0fdf4; padding: 4px 8px; border-radius: 6px; font-weight: 500; color: #166534;">${icons.spark} Yüksek puan</span>` : ''}
                                        ${hasCampaign ? `<span style="display: flex; align-items: center; gap: 4px; background: #fff7ed; padding: 4px 8px; border-radius: 6px; font-weight: 500; color: #ea580c;">${icons.ticket} Kampanyalı</span>` : ''}
                                    </div>
                                </div>
                                <div style="text-align: center; background: #f8fafc; padding: 8px 16px; border-radius: 12px; border: 1px solid #e2e8f0; flex-shrink: 0;">
                                    <span style="display: block; font-size: 11px; color: var(--muted); font-weight: 600; text-transform: uppercase;">YeriAI Skoru</span>
                                    <strong style="font-size: 20px; color: var(--primary-dark);">${ratingNum.toFixed(1)}</strong>
                                </div>
                            </div>

                            ${business.address ? `<div style="display: flex; align-items: flex-start; gap: 8px; color: var(--text-light); font-size: 14px; margin-bottom: 12px;">
                                <div style="color: var(--muted); margin-top: 2px;">${icons.pin}</div>
                                <span style="line-height: 1.5;">${business.address}</span>
                            </div>` : ''}

                            ${business.openTime && business.closeTime ? `<div style="display: flex; align-items: center; gap: 8px; color: var(--text-light); font-size: 14px; margin-bottom: 16px;">
                                <div style="color: var(--green);">${icons.check}</div>
                                <span>Şu an açık <span style="color: var(--muted);">(${business.openTime.substring(0,5)} - ${business.closeTime.substring(0,5)})</span></span>
                            </div>` : ''}

                            <!-- Action Bar -->
                            <div style="display: flex; gap: 12px; margin-top: 24px; padding-top: 24px; border-top: 1px solid var(--line); flex-wrap: wrap;">
                                <button class="primary-button" onclick="focusBusinessOnMap(${business.id})" style="flex: 1; min-width: 140px; display: flex; justify-content: center; align-items: center; gap: 8px; font-size: 14px; padding: 10px;">
                                    ${icons.target} Haritada Göster
                                </button>
                                <button class="outline-button ${isFav ? 'saved' : ''}" onclick="window.toggleFavoriteAction(this, ${business.id}, '${bizNameSafe}', ${business.categoryId}, ${ratingNum}, '${bizImgSafe}', '${business.openTime || ''}', '${bizAddrSafe}')" style="flex: 1; min-width: 140px; display: flex; justify-content: center; align-items: center; gap: 8px; font-size: 14px; padding: 10px; color: ${favColor};">
                                    ${favIcon} ${favText}
                                </button>
                                ${business.phone ? `
                                <button class="outline-button" onclick="window.location.href='tel:${business.phone}'" style="flex: 1; min-width: 100px; display: flex; justify-content: center; align-items: center; gap: 8px; font-size: 14px; padding: 10px; background: #f0fdf4; border-color: #bbf7d0; color: #16a34a;">
                                    ${icons.phone} Ara
                                </button>` : ''}
                            </div>
                        </div>
                    </div>

                    <!-- Yeri'nin Yorumu -->
                    <div style="background: linear-gradient(to right, #f0f9ff, #e0f2fe); border-radius: 16px; padding: 20px; display: flex; gap: 16px; align-items: center; margin-bottom: 24px; border: 1px solid #bae6fd;">
                        <div style="width: 48px; height: 48px; background: var(--blue); border-radius: 50%; display: flex; align-items: center; justify-content: center; color: white; flex-shrink: 0; box-shadow: 0 4px 12px rgba(2,132,199,0.2);">
                            ${icons.spark}
                        </div>
                        <div>
                            <h3 style="margin: 0 0 4px 0; font-size: 15px; color: var(--primary-dark);">Yeri'nin Yorumu</h3>
                            <p style="margin: 0; font-size: 14px; color: #0369a1; line-height: 1.5;">${insightText}</p>
                        </div>
                    </div>

                    ${activeCampaignHtml}

                    ${business.description ? `
                    <div class="panel" style="background: #fff; padding: 24px; border-radius: 16px; box-shadow: 0 2px 8px rgba(0,0,0,0.03); margin-top: 24px;">
                        <h2 style="font-size: 18px; margin: 0 0 12px 0; color: var(--primary-dark);">Hakkında</h2>
                        <p style="color: var(--text); line-height: 1.6; margin: 0; font-size: 15px;">${business.description}</p>
                    </div>` : ''}
                    
                </div>
            </main>
            ${isAuthenticated() ? yeriMascot() : ""}
            ${bottomNav()}
        </div>`;
        bindGlobalActions();
    } catch (error) {
        app.innerHTML = `<div class="app-shell"><main class="content-page" style="padding: 2rem;"><h1>İşletme Bulunamadı</h1><p>${error.message}</p><button class="outline-button" onclick="window.history.back()">Geri Dön</button></main></div>`;
    }
}


window.removeFavorite = function(id) {
    let favs = getFavorites();
    favs = favs.filter(f => f.id !== id);
    localStorage.setItem("yerbul:favorites", JSON.stringify(favs));
    renderProfile();
}

async function renderProfile() {
    const favs = getFavorites();
    const categoryMap = {1: 'Restoran', 2: 'Kafe', 7: 'Market', 8: 'Eczane'};
    
    let favListHtml = '';
    if (favs.length === 0) {
        favListHtml = '<p style="color: var(--muted); text-align: center; padding: 24px;">Henüz kaydettiğin bir yer yok.</p>';
    } else {
        favListHtml = favs.map(f => {
            const catName = categoryMap[f.categoryId] || 'İşletme';
            let imageUrl = f.coverImagePath;
            if (!imageUrl) {
                if (catName === 'Market') imageUrl = 'https://images.unsplash.com/photo-1604719312566-8912e9227c6a?auto=format&fit=crop&w=400&q=80';
                else if (catName === 'Restoran') imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=400&q=80';
                else if (catName === 'Kafe') imageUrl = 'https://images.unsplash.com/photo-1501339847302-ac426a4a7cbb?auto=format&fit=crop&w=400&q=80';
                else if (catName === 'Eczane') imageUrl = 'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=400&q=80';
                else imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=400&q=80';
            }
            
            const ratingNum = parseFloat(f.rating || '8.7');

            return `
            <div style="background: #fff; border-radius: 12px; border: 1px solid var(--line); box-shadow: 0 2px 8px rgba(0,0,0,0.02); overflow: hidden; display: flex; flex-direction: column; margin-bottom: 16px;">
                <div style="display: flex; flex-direction: row; align-items: stretch;">
                    <div style="width: 100px; flex-shrink: 0; background-image: url('${imageUrl}'); background-size: cover; background-position: center;"></div>
                    <div style="padding: 16px; flex: 1; display: flex; flex-direction: column; justify-content: center;">
                        <span style="font-size: 11px; color: var(--blue); font-weight: 600; text-transform: uppercase;">${catName}</span>
                        <h3 style="margin: 4px 0 8px 0; font-size: 16px; color: var(--text);">${f.name}</h3>
                        <div style="display: flex; gap: 8px;">
                            <span style="background: #f1f5f9; color: #475569; padding: 2px 6px; border-radius: 4px; font-size: 11px; font-weight: 500;">Yakınında</span>
                            <span style="background: var(--soft); color: var(--primary-dark); padding: 2px 6px; border-radius: 4px; font-size: 11px; font-weight: 700;">★ ${ratingNum.toFixed(1)}</span>
                        </div>
                    </div>
                </div>
                <div style="padding: 12px; background: #fafafa; border-top: 1px solid var(--line); display: flex; gap: 8px;">
                    <button class="primary-button" onclick="focusBusinessOnMap(${f.id})" style="flex: 1; padding: 6px; font-size: 12px; display: flex; justify-content: center; align-items: center; gap: 4px;">
                        ${icons.target} Haritada Göster
                    </button>
                    <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${f.id}'); route();" style="flex: 1; padding: 6px; font-size: 12px;">
                        Detay
                    </button>
                    <button class="outline-button" onclick="window.removeFavorite(${f.id})" style="padding: 6px 12px; font-size: 12px; color: #ef4444; border-color: #fca5a5;">
                        Kaldır
                    </button>
                </div>
            </div>`;
        }).join('');
    }

    let profileData = null;
    let preferences = {};
    if (isAuthenticated()) {
        try {
            app.innerHTML = `<div class="app-shell">${topbar()}<main class="content-page"><div class="spinner"></div></main>${bottomNav("profile")}</div>`;
            const res = await fetch('/api/auth/me', { cache: 'no-store' });
            if (res.ok) {
                profileData = await res.json();
                if (profileData.preferences) {
                    try {
                        preferences = typeof profileData.preferences === 'string' ? JSON.parse(profileData.preferences) : profileData.preferences;
                    } catch(err) {
                        console.error("Failed to parse preferences:", err);
                        preferences = {};
                    }
                }
            } else {
                console.error("GET /api/auth/me returned", res.status);
            }
        } catch(e) {
            console.error("GET /api/auth/me error:", e);
        }
    }

    const ageRange = preferences.ageRange || "";
    const gender = preferences.gender || "";
    const campaignFrequency = preferences.campaignFrequency || "";
    const budgetPreference = preferences.budgetPreference || "";
    const hobby = preferences.hobby || "";
    const prefCats = preferences.preferredCategories || [];

    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="content-page"><div class="content-wrap profile-panel">
            <aside class="profile-side"><div class="avatar">${icons.user}</div><h2>${profileData?.fullName || 'Kullanıcı'}</h2><p>${profileData?.accountType === 'business' ? 'Kurumsal' : 'Bireysel'} Hesap</p></aside>
            <section class="profile-main">
                <h1 style="margin-bottom: 24px; color: var(--primary-dark);">Kaydettiklerim</h1>
                <div class="favorite-list" style="display: block; margin-bottom: 40px;">
                    ${favListHtml}
                </div>
                
                <h1 style="margin-bottom: 16px; font-size: 20px; color: var(--primary-dark);">Tercihlerim</h1>
                <div class="preferences-section" style="background: #fff; padding: 20px; border-radius: 12px; border: 1px solid var(--line);">
                    <style>
                        .compact-preferences { display: grid; grid-template-columns: 1fr; gap: 16px; margin-bottom: 20px; }
                        @media (min-width: 768px) { .compact-preferences { grid-template-columns: 1fr 1fr; } }
                        .compact-preferences .field { margin-bottom: 0; }
                        .compact-preferences .pill-grid { gap: 6px; }
                        .compact-preferences .pill { padding: 6px 12px; font-size: 13px; min-height: 36px; }
                        .compact-preferences input { padding: 8px 12px; font-size: 13px; height: 38px; }
                        .compact-preferences-cats { grid-column: 1 / -1; }
                        .compact-preferences-cats .interest-grid { display: flex; flex-wrap: wrap; gap: 8px; grid-template-columns: none; }
                        .compact-preferences-cats .interest-card { width: auto; height: auto; aspect-ratio: auto; border-radius: 20px; padding: 6px 16px; border: 1px solid var(--line); background: #f8fafc; }
                        .compact-preferences-cats .interest-card.selected { background: var(--primary-light); border-color: var(--primary); }
                        .compact-preferences-cats .interest-card-inner { position: static; width: auto; height: auto; }
                        .compact-preferences-cats .interest-face { position: static; width: auto; height: auto; display: flex; align-items: center; justify-content: center; font-size: 13px; font-weight: 500; color: #475569; background: none; box-shadow: none; padding: 0; border: none; }
                        .compact-preferences-cats .interest-back { display: none; }
                        .compact-preferences-cats .interest-card.selected .interest-back { display: flex; color: var(--primary-dark); }
                        .compact-preferences-cats .interest-card.selected .interest-front { display: none; }
                        .compact-preferences-cats .interest-face span { margin-top: 0; }
                        .compact-preferences-cats .interest-face .check { width: 14px; height: 14px; margin-left: 6px; background: var(--primary-dark); }
                    </style>
                    <form id="preferences-form">
                        <div class="compact-preferences">
                            ${pillSet("Yaş aralığın", ["18-24", "25-34", "35-44", "45+"], "", ageRange)}
                            ${pillSet("Cinsiyet", ["Kadın", "Erkek", "Belirtmek istemiyorum"], "", gender)}
                            ${pillSet("Kampanya Sıklığı", ["Günlük", "Haftalık", "Ara sıra"], "", campaignFrequency)}
                            ${pillSet("Bütçe", ["Ekonomik", "Orta", "Premium"], "", budgetPreference)}
                            <div class="field" style="grid-column: 1 / -1;"><label>İlgi/hobi (opsiyonel)</label><div class="input-wrap"><input type="text" id="pref-hobby" placeholder="Örn: spor, kahve, sohbet, sinema" value="${hobby}"></div></div>
                            <div class="field compact-preferences-cats"><label>Tercih edilen kategoriler</label>
                                <div class="interest-grid" id="profile-interests">
                                    <div class="spinner"></div><p>Kategoriler yükleniyor...</p>
                                </div>
                            </div>
                        </div>
                        <button type="button" class="primary-button" id="save-preferences-btn" style="width: 100%; max-width: 250px;">Tercihleri Kaydet</button>
                    </form>
                </div>

            </section>
        </div></main>
        ${isAuthenticated() ? yeriMascot() : ""}
        ${bottomNav("profile")}
    </div>`;
    bindGlobalActions();

    bindPillGroups();
    fetch('/api/categories').then(r => r.json()).then(cats => {
        const grid = document.getElementById('profile-interests');
        if (grid) {
            grid.innerHTML = cats.map(c => {
                const isSelected = prefCats.find(pc => pc.id == c.id) != null;
                return interest(c.id, c.name, c.image || 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=500&q=80', isSelected);
            }).join('');
            bindInterestCards();
        }
    });

    document.getElementById('save-preferences-btn')?.addEventListener('click', async (e) => {
            const btn = e.target;
            const orig = btn.innerText;
            btn.innerText = "Kaydediliyor...";
            btn.disabled = true;
            
            const getPillValue = (labelText) => {
                const labels = Array.from(document.querySelectorAll('#preferences-form .field label'));
                const label = labels.find(l => l.innerText.includes(labelText));
                return label ? label.parentElement.querySelector('.pill.active')?.innerText : undefined;
            };

            const safePrefs = {
                ageRange: getPillValue("Yaş aralığın"),
                gender: getPillValue("Cinsiyet"),
                campaignFrequency: getPillValue("Kampanya Sıklığı"),
                budgetPreference: getPillValue("Bütçe"),
                hobby: document.getElementById('pref-hobby')?.value,
                preferredCategories: Array.from(document.querySelectorAll('#profile-interests .interest-card.selected')).map(c => ({
                    id: parseInt(c.dataset.id),
                    name: c.dataset.name
                }))
            };

            try {
                const res = await fetch('/api/auth/me/preferences', {
                    method: 'PUT',
                    headers: {'Content-Type': 'application/json'},
                    body: JSON.stringify(safePrefs)
                });
                if (res.ok) {
                    btn.innerText = "Kaydedildi!";
                    setTimeout(() => { btn.innerText = orig; btn.disabled = false; }, 2000);
                } else {
                    btn.innerText = "Hata oluştu";
                    setTimeout(() => { btn.innerText = orig; btn.disabled = false; }, 2000);
                }
            } catch(err) {
                btn.innerText = "Bağlantı hatası";
                setTimeout(() => { btn.innerText = orig; btn.disabled = false; }, 2000);
            }
        });
}

function renderChat() {
    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="content-page">
            <section class="chat-panel">
                <div class="chat-head"><h1>YeriAI</h1><p>Aradığın yeri tarif et, sana uygun işletmeleri bulalım.</p></div>
                <div class="messages">
                    <div class="message ai">Merhaba, bugün yakınında ne arıyorsun?</div>
                    <div class="message user">Sessiz, deniz manzaralı bir kahveci arıyorum.</div>
                    <div class="message ai">Denizatı Kafe ve Liman Kahvecisi kriterlerine uygun görünüyor.</div>
                </div>
                <form class="chat-input"><input class="input-wrap" placeholder="Ne aradığını yaz..."><button class="primary-button">Gönder</button></form>
            </section>
        </main>
        ${isAuthenticated() ? yeriMascot() : ""}
        ${bottomNav()}
    </div>`;
    bindGlobalActions();}

function renderUnderConstruction(activeMenu) {
    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="content-page" style="display: flex; justify-content: center; align-items: center; height: 100%;">
            <div style="text-align: center; padding: 2rem;">
                <h1 style="font-size: 2.5rem; color: var(--primary); margin-bottom: 1rem;">🚧 Yapım Aşamasında 🚧</h1>
                <p style="color: var(--text-muted); font-size: 1.2rem;">Bu sayfa şu an yapım aşamasında. Çok yakında sizlerle!</p>
            </div>
        </main>
        ${isAuthenticated() ? yeriMascot() : ""}
        ${bottomNav(activeMenu)}
    </div>`;
    bindGlobalActions();}

let currentCampaigns = [];

async function renderCampaigns() {
    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="content-page campaigns-page">
            <div class="content-wrap">
                <div class="campaigns-header">
                    <div class="header-text">
                        <h1>Kampanyalar</h1>
                        <p>Yakınındaki işletmelerin güncel fırsatlarını keşfet.</p>
                    </div>
                    <div class="campaign-filters" data-campaign-filters id="dynamic-campaign-filters">
                        <button class="filter-chip active" data-category="Tümü">Tümü</button>
                    </div>
                </div>
                
                <div class="campaigns-content" id="campaigns-content">
                    <div class="campaigns-loading">
                        <div class="spinner"></div>
                        <p>Kampanyalar yükleniyor...</p>
                    </div>
                </div>
            </div>
        </main>
        ${bottomNav("campaigns")}
    </div>`;
    bindGlobalActions();
    
    document.querySelectorAll('.filter-chip').forEach(btn => {
        btn.addEventListener('click', (e) => {
            document.querySelectorAll('.filter-chip').forEach(b => b.classList.remove('active'));
            e.target.classList.add('active');
            fetchAndRenderCampaigns(e.target.dataset.category);
        });
    });

    fetch('/api/categories').then(r => r.json()).then(cats => {
        const filters = document.getElementById('dynamic-campaign-filters');
        if(filters) {
            cats.forEach(c => {
                const btn = document.createElement('button');
                btn.className = 'filter-chip';
                btn.dataset.category = c.name;
                btn.innerText = c.name;
                btn.addEventListener('click', (e) => {
                    document.querySelectorAll('.filter-chip').forEach(b => b.classList.remove('active'));
                    e.target.classList.add('active');
                    fetchAndRenderCampaigns(e.target.dataset.category);
                });
                filters.appendChild(btn);
            });
        }
    });

    await fetchAndRenderCampaigns("Tümü");
}

async function fetchAndRenderCampaigns(category) {
    const container = document.getElementById('campaigns-content');
    if (!container) return;

    container.innerHTML = `<div class="campaigns-loading"><div class="spinner"></div><p>Kampanyalar yükleniyor...</p></div>`;

    try {
        const query = category && category !== "Tümü" ? `?category=${encodeURIComponent(category)}` : "";
        const res = await fetch(`/api/campaigns${query}`);
        if (!res.ok) throw new Error("API hatası");
        const campaigns = await res.json();
        currentCampaigns = campaigns;
        
        if (campaigns.length === 0) {
            container.innerHTML = `
                <div class="empty-state">
                    <div class="empty-icon">${icons.ticket}</div>
                    <h3>Aktif Kampanya Bulunamadı</h3>
                    <p>Şu anda bu kategoride aktif kampanya bulunmuyor.</p>
                    <button class="outline-button" onclick="document.querySelector('.filter-chip[data-category=\\'Tümü\\']').click()">Tüm Kategorileri Gör</button>
                </div>
            `;
            return;
        }

        container.innerHTML = `<div class="campaigns-grid">${campaigns.map(c => renderCampaignCard(c)).join("")}</div>`;
        
        document.querySelectorAll('[data-campaign-id]').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.campaignId;
                const campaign = currentCampaigns.find(c => c.id == id);
                if (campaign) showCampaignDetail(campaign);
            });
        });

    } catch (err) {
        container.innerHTML = `
            <div class="error-state">
                <p>Kampanyalar yüklenirken bir hata oluştu. Lütfen tekrar deneyin.</p>
                <button class="outline-button" onclick="fetchAndRenderCampaigns('${category}')">Tekrar Dene</button>
            </div>
        `;
    }
}

function getRemainingTimeText(endDate) {
    const now = new Date();
    const end = new Date(endDate);
    const diffTime = end.getTime() - now.getTime();
    const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));
    
    if (diffDays < 0) return "Süresi doldu";
    if (diffDays === 0) return "Bugün bitiyor";
    if (diffDays === 1) return "Yarın bitiyor";
    if (diffDays <= 15) return `${diffDays} gün kaldı`;
    return `${end.toLocaleDateString('tr-TR', { day: 'numeric', month: 'long' })}'e kadar`;
}

function renderCampaignCard(campaign) {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const campaignEnd = new Date(campaign.endDate);
    campaignEnd.setHours(0, 0, 0, 0);
    const isExpired = campaignEnd < today;
    const opacityStyle = isExpired ? 'opacity: 0.6; filter: grayscale(1);' : '';
    const badgeBg = isExpired ? 'var(--muted)' : 'var(--orange)';
    
    return `
        <div class="campaign-card-ui" style="${opacityStyle}">
            <div class="campaign-image" style="background-image: url('${campaign.imageUrl}')">
                <div class="campaign-badge" style="background: ${badgeBg}">${isExpired ? 'Süresi Doldu' : campaign.discountLabel}</div>
            </div>
            <div class="campaign-info">
                <div class="campaign-meta">
                    <span class="business-name">${campaign.businessName}</span>
                    <span class="distance-badge">${icons.target} ${campaign.distance}</span>
                </div>
                <h3 class="campaign-title">${campaign.title}</h3>
                <p class="campaign-desc">${campaign.description}</p>
            </div>
            <div class="campaign-footer" style="padding: 16px 20px; border-top: 1px solid var(--line); display: flex; justify-content: space-between; align-items: center; background: #fafafa;">
                <span class="campaign-date" style="font-size: 13px; color: var(--muted); font-weight: 500;">
                    <svg style="width: 14px; height: 14px; vertical-align: text-bottom; margin-right: 4px;" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z"></path></svg>
                    ${getRemainingTimeText(campaign.endDate)}
                </span>
                <button class="primary-button" data-campaign-id="${campaign.id}" style="padding: 8px 16px; font-size: 14px;" ${isExpired ? 'disabled' : ''}>Detayları Gör</button>
            </div>
        </div>
    `;
}

window.focusBusinessOnMap = function(businessId) {
    console.log("[MAP TEST] focusBusinessOnMap called with:", businessId);
    
    const modal = document.querySelector(".yeri-modal-backdrop");
    const cmpModal = document.querySelector(".campaign-modal-backdrop");
    if (modal) modal.remove();
    if (cmpModal) cmpModal.remove();
    document.body.style.overflow = "";

    if (window.location.pathname !== "/") {
        window.history.pushState({}, "", "/");
        route();
    }

    setTimeout(() => {
        const mapSection = document.querySelector(".map-section");
        const mapPins = document.getElementById("dynamic-map-pins");
        
        console.log("[MAP TEST] Containers:", {
            "focusBusinessOnMap called": true,
            "mapSection found": !!mapSection,
            "mapPins container found": !!mapPins
        });
        
        if (mapSection) {
            mapSection.scrollIntoView({ behavior: 'smooth' });
        }

        window.yerbulMapState.selectedBusinessId = String(businessId);
        
        // Step 1: Render markers so DOM elements exist properly (removes old auras, injects fresh selected states based on state)
        window.renderMapMarkers(); 
        
        // Give the DOM a tick to apply the new elements, then highlight
        setTimeout(() => {
            if (window.highlightBusinessPin) {
                window.highlightBusinessPin(String(businessId));
            }
        }, 50);

    }, 100);
}

window.handleMarkerClick = function(id) {
    event.stopPropagation();
    window.focusBusinessOnMap(id);
    
    // Highlight chat card
    const cards = document.querySelectorAll(".result-card");
    cards.forEach(c => c.classList.remove("highlight-pulse"));
    
    const targetCard = Array.from(cards).find(c => c.dataset.id === String(id));
    if (targetCard) {
        targetCard.classList.add("highlight-pulse");
        targetCard.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }
}

window.handleChatCardHover = function(id, isHover) {
    const pins = document.querySelectorAll(".pin");
    const pin = Array.from(pins).find(p => p.dataset.businessId === String(id));
    if (pin) {
        if (isHover) pin.classList.add("hovered");
        else pin.classList.remove("hovered");
    }
}

// Map cleanup on empty click
document.addEventListener('DOMContentLoaded', () => {
    document.addEventListener('click', (e) => {
        if (e.target.closest('.map-section') && !e.target.closest('.pin') && !e.target.closest('.map-mascot')) {
            if (window.yerbulMapState.selectedBusinessId) {
                window.yerbulMapState.selectedBusinessId = null;
                const pins = document.querySelectorAll(".pin");
                pins.forEach(p => p.classList.remove("selected", "hovered"));
                const mapMascot = document.querySelector(".map-mascot");
                if (mapMascot) {
                    mapMascot.style.left = '24px';
                    mapMascot.style.top = '24px';
                }
            }
        }
    });
});

window.focusAllPlanOnMap = function() {
    if (window.location.pathname !== "/") {
        window.history.pushState({}, "", "/");
        route();
    }
    setTimeout(() => {
        const mapSection = document.querySelector(".map-section");
        if (mapSection) mapSection.scrollIntoView({ behavior: 'smooth' });
        window.yerbulMapState.selectedBusinessId = null;
        window.yerbulMapState.isPlan = true;
        window.renderMapMarkers();
    }, 100);
}

window.drawRoutePolyline = function(stops) {
    // Replaced by SVG generated inside renderMapMarkers
}

function savePlan() {
    if (!window.yeriChatState || !window.yeriChatState.currentPlan) return;
    localStorage.setItem("saved_yeri_plan", JSON.stringify(window.yeriChatState.currentPlan));
    alert("Rotanız kaydedildi! (Demo V1)");
}

function renderPlanCard(stops) {
    let html = `<div style="display:flex; flex-direction:column; gap:8px; margin-top:12px; width:100%; max-width:320px;">`;
    html += `<div style="font-weight: 700; color: var(--primary-dark); display: flex; align-items: center; gap: 8px; font-size: 14px; margin-bottom: 4px;">🗺️ Yeri Rotam</div>`;
    
    stops.forEach((b, idx) => {
        const distance = b.distance ? String(b.distance) : "0.5";
        const isFav = isFavorite(b.id);
        const favColor = isFav ? "var(--primary-dark)" : "var(--muted)";
        const favIcon = isFav ? icons.heartFilled : icons.heart;

        const bNameSafe = (b.name||'').replace(/'/g, "\\'");
        
        html += `
        <div class="recommendation-card plan-card" data-card-id="${b.id}" style="background:#fff; border-radius:8px; border:1px solid var(--line); display:flex; flex-direction:column; overflow:hidden; box-shadow:0 2px 8px rgba(0,0,0,0.02); font-size:12px; transition: transform 0.2s ease;">
            <div style="display:flex; align-items:stretch;">
                <div style="width:28px; background:var(--primary); color:#fff; display:flex; align-items:center; justify-content:center; font-weight:bold; font-size:13px;">${idx + 1}</div>
                <div style="padding:8px; flex:1; display:flex; flex-direction:column; justify-content:center;">
                    <div style="font-weight:700; color:var(--text); font-size: 13px; display:-webkit-box; -webkit-line-clamp:1; -webkit-box-orient:vertical; overflow:hidden;">${b.name}</div>
                    <div style="color:var(--muted); font-size:11px; display:flex; gap:6px; margin-top:2px;">
                        <span>${b.category}</span>
                        <span>•</span>
                        <span>${distance} km</span>
                    </div>
                </div>
            </div>
            <div style="padding: 6px 8px; background: #f8fafc; border-top: 1px solid var(--line); display: flex; gap: 6px;">
                <button class="outline-button" onclick="focusBusinessOnMap(${b.id})" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px; display: flex; justify-content: center; align-items: center;">
                    Haritada Göster
                </button>
                <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${b.id}'); route();" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px;">
                    Detay
                </button>
                <button class="outline-button ${isFav ? 'saved' : ''}" onclick="window.toggleFavoriteAction(this, ${b.id}, '${bNameSafe}', ${b.categoryId || 0}, ${b.rating || 8}, '', '${b.openTime || ''}', '')" style="height:28px; padding: 0 8px; color: ${favColor};">
                    ${favIcon}
                </button>
            </div>
        </div>`;
    });
    
    html += `
        <div style="display:flex; flex-wrap:wrap; gap:6px; margin-top:4px;">
            <button class="primary-button" onclick="focusAllPlanOnMap()" style="flex:1; height:32px; padding: 0 8px; display: flex; justify-content: center; align-items: center; gap: 6px; font-size: 12px;">
                🗺️ Haritada Rotayı Göster
            </button>
            <button class="outline-button" onclick="savePlan()" style="flex:1; height:32px; padding: 0 8px; display: flex; justify-content: center; align-items: center; gap: 6px; font-size: 12px;">
                💾 Rotayı Kaydet
            </button>
        </div>
    </div>`;
    
    drawRoutePolyline(stops);
    
    return html;
}

function renderCompareCard(results, winnerId) {
    if (!results || results.length === 0) return "";
    
    let html = `<div style="display:flex; flex-direction:column; gap:8px; margin-top:12px; width:100%; max-width:320px;">
        <div style="font-weight: 700; color: var(--primary-dark); font-size: 14px; margin-bottom: 4px;">📊 Karşılaştırma Sonucu</div>
        <div class="compare-container" style="display:flex; flex-direction:column; gap:6px;">
    `;
    
    results.forEach((b, idx) => {
        const isWinner = b.id === winnerId;
        const borderStyle = isWinner ? `border:2px solid #fbbf24; background: linear-gradient(145deg, #fffbeb, #fef3c7); box-shadow:0 4px 12px rgba(251,191,36,0.15);` : `border:1px solid var(--line); background:#fff;`;
        
        html += `
        <div class="compare-card" style="border-radius:8px; ${borderStyle} display:flex; flex-direction:column; overflow:hidden; font-size:12px; transition: transform 0.2s ease;">
            ${isWinner ? `<div style="background: #f59e0b; color: white; padding: 4px 8px; font-weight: 700; font-size: 11px; display: flex; align-items: center; gap: 4px;">✨ Yeri'nin Seçimi</div>` : ''}
            <div style="padding:8px; display:flex; flex-direction:column; justify-content:center;">
                <div style="font-weight:700; color:var(--text); font-size: 13px; display:-webkit-box; -webkit-line-clamp:1; -webkit-box-orient:vertical; overflow:hidden;">${idx + 1}. ${b.name}</div>
                <div style="color:var(--muted); font-size:11px; display:flex; flex-wrap:wrap; gap:4px; margin-top:4px;">
                    <span>${b.distance ? String(b.distance) : "0.5"} km</span>
                    <span>•</span>
                    <span style="color:var(--primary-dark); font-weight:600;">%${b.decisionScore || 85} Uyum</span>
                    ${b.hasCampaign ? `<span>•</span><span style="color:#b45309; font-weight:600;">Kampanya</span>` : ''}
                </div>
            </div>
            <div style="padding: 6px 8px; background: rgba(255,255,255,0.5); border-top: 1px solid ${isWinner ? '#fde68a' : 'var(--line)'}; display: flex; gap: 6px;">
                <button class="${isWinner ? 'primary-button' : 'outline-button'}" onclick="focusBusinessOnMap(${b.id})" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px; display: flex; justify-content: center; align-items: center; ${isWinner ? 'background: #f59e0b; border-color: #f59e0b; color: white;' : ''}">
                    Haritada Göster
                </button>
                <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${b.id}'); route();" style="flex: 1; height:28px; padding: 0 4px; font-size: 11px; ${isWinner ? 'border-color: #fcd34d; color: #b45309;' : ''}">
                    Detay
                </button>
            </div>
        </div>
        `;
    });
    
    html += `</div></div>`;
    
    setTimeout(() => {
        if (winnerId) {
            focusBusinessOnMap(winnerId);
        }
    }, 500);
    
    return html;
}

function showCampaignDetail(campaign) {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const campaignEnd = new Date(campaign.endDate);
    campaignEnd.setHours(0, 0, 0, 0);
    const isExpired = campaignEnd < today;
    
    const startDate = new Date(campaign.startDate).toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' });
    const endDate = new Date(campaign.endDate).toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' });
    
    const modal = document.createElement("div");
    modal.className = "campaign-modal-backdrop";
    // Reuse backdrop styles but without conflicts
    modal.style.cssText = "position: fixed; inset: 0; display: grid; place-items: center; padding: 20px; background: rgba(0, 0, 0, 0.68); backdrop-filter: blur(5px); z-index: 9999;";
    
    modal.innerHTML = `<section class="campaign-detail-dialog" role="dialog" style="
        width: min(720px, calc(100vw - 40px)); 
        height: auto; 
        max-height: calc(100vh - 40px); 
        display: flex; 
        flex-direction: column; 
        overflow: hidden; 
        background: #fff; 
        border-radius: 16px; 
        box-shadow: 0 10px 25px rgba(0,0,0,0.1);
        margin: auto;
    ">
        <header style="position: sticky; top: 0; background: #fff; z-index: 10; padding: 20px 24px; border-bottom: 1px solid var(--line); display: flex; justify-content: space-between; align-items: flex-start; flex-shrink: 0;">
            <div>
                <h2 style="margin: 0 0 4px 0; font-size: 20px; color: var(--text);">${campaign.businessName}</h2>
                <p style="margin: 0; font-size: 13px; color: var(--muted);">${campaign.category}</p>
            </div>
            <button class="modal-close" aria-label="Kapat" style="background: none; border: none; font-size: 28px; cursor: pointer; color: var(--muted); padding: 0; line-height: 1; margin-top: -4px;">&times;</button>
        </header>
        
        <div style="padding: 24px; overflow-y: auto; flex: 1; display: block;">
            ${isExpired ? `<div style="background: var(--red); color: white; padding: 8px 12px; border-radius: 6px; font-weight: 600; font-size: 13px; margin-bottom: 16px; text-align: center;">SÜRESİ DOLDU</div>` : ''}
            
            <div style="display: flex; gap: 8px; margin-bottom: 16px;">
                <span class="badge" style="background: ${isExpired ? '#e2e8f0' : 'var(--soft)'}; color: ${isExpired ? '#64748b' : 'var(--blue)'}; padding: 4px 8px; border-radius: 4px; font-size: 12px; font-weight: 600;">${campaign.discountLabel}</span>
                <span class="badge" style="background: #f1f5f9; color: #475569; padding: 4px 8px; border-radius: 4px; font-size: 12px; font-weight: 600;">${icons.target} ${campaign.distance}</span>
            </div>
            
            <h3 style="font-size: 22px; margin: 0 0 8px 0; color: var(--text); font-weight: 700; line-height: 1.3;">${campaign.title}</h3>
            <p style="color: var(--text-light); line-height: 1.5; margin: 0 0 24px 0; font-size: 15px;">${campaign.description}</p>
            
            ${campaign.conditions ? `
            <div style="margin-bottom: 20px;">
                <h4 style="font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.5px; margin: 0 0 6px 0;">Kampanya Koşulları</h4>
                <p style="font-size: 14px; color: var(--text); margin: 0; line-height: 1.5; border-left: 3px solid var(--primary); padding-left: 12px;">${campaign.conditions}</p>
            </div>` : ''}

            <div style="margin-bottom: 20px;">
                <h4 style="font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.5px; margin: 0 0 6px 0;">Geçerlilik</h4>
                <p style="font-size: 14px; color: var(--text); margin: 0;">
                    ${startDate} - ${endDate} 
                    <span style="color: ${isExpired ? 'var(--red)' : 'var(--orange)'}; font-weight: 600; margin-left: 8px;">(${getRemainingTimeText(campaign.endDate)})</span>
                </p>
            </div>

            ${campaign.address ? `
            <div style="margin-bottom: 8px;">
                <h4 style="font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.5px; margin: 0 0 6px 0;">İşletme Adresi</h4>
                <p style="font-size: 14px; color: var(--text); margin: 0; line-height: 1.4;">${campaign.address}</p>
            </div>` : ''}
        </div>
        
        <footer style="padding: 16px 24px; border-top: 1px solid var(--line); background: #fafafa; display: flex; gap: 12px; flex-shrink: 0; flex-wrap: wrap;">
            <button class="primary-button" onclick="focusBusinessOnMap(${campaign.businessId})" style="flex: 1; display: flex; justify-content: center; align-items: center; gap: 8px; min-width: 140px; margin: 0;">
                ${icons.target} Haritada Göster
            </button>
            <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${campaign.businessId}'); route(); document.querySelector('.campaign-modal-backdrop').remove(); document.body.style.overflow = '';" style="flex: 1; min-width: 140px; margin: 0;">
                İşletmeyi Gör
            </button>
        </footer>
    </section>`;

    document.body.appendChild(modal);
    document.body.style.overflow = "hidden";

    const closeBtn = modal.querySelector(".modal-close");
    const close = () => {
        modal.remove();
        document.body.style.overflow = "";
        document.removeEventListener("keydown", escHandler);
    };

    closeBtn.addEventListener("click", close);
    modal.addEventListener("click", (e) => {
        if (e.target === modal) close();
    });

    const escHandler = (e) => {
        if (e.key === "Escape") close();
    };
    document.addEventListener("keydown", escHandler);
}

function route() {
    const path = window.location.pathname.toLowerCase();
    if (path.includes("business-profile")) return renderBusinessProfile();
    if (path.includes("auth")) return renderAuth("start");
    if (path.includes("profile")) return renderProfile();
    if (path.includes("business-detail")) return renderBusiness();
    if (path.includes("ai-chat")) return renderChat();
    if (path.includes("campaigns")) return renderCampaigns();
    if (path.includes("categories")) {
        const params = new URLSearchParams(window.location.search);
        if (params.get("id")) return renderCategoryResults(params.get("id"));
        if (params.get("q")) return renderCategoryResults(null, params.get("q"));
        return renderCategories();
    }
    return renderHome("home");
}

document.addEventListener("DOMContentLoaded", route);





// ==========================================
// CATEGORIES MODULE
// ==========================================

function getCategoryIcon(name) {
    if (!name) return icons.target;
    if (name.includes('Market')) return icons.ticket;
    if (name.includes('Restoran')) return icons.pin;
    if (name.includes('Kafe')) return icons.grid;
    if (name.includes('Eczane')) return icons.building;
    if (name.includes('Hastane')) return icons.building;
    if (name.includes('ATM')) return icons.pin;
    if (name.includes('Alışveriş')) return icons.ticket;
    return icons.target;
}

function getCategorySubtitle(name) {
    if (!name) return 'Mekanları keşfet';
    const subs = {
        'Market': 'Yakındaki marketleri keşfet',
        'Kafe': 'Kahve ve çalışma mekanları',
        'Eczane': 'Yakındaki eczaneleri bul',
        'Hastane': 'Sağlık kuruluşlarını keşfet',
        'Restoran': 'Lezzetli yemekler',
        'ATM': 'Nakit ihtiyaçların için',
        'Akaryakıt': 'Yakındaki istasyonlar',
        'Alışveriş': 'Giyim, teknoloji ve daha fazlası',
        'Spor': 'Spor salonları ve tesisler',
        'Eğlence': 'Eğlence mekanları'
    };
    return subs[name] || 'Mekanları keşfet';
}

async function renderCategories() {
    app.innerHTML = `<div class="app-shell"><main class="content-page"><div class="campaigns-loading"><div class="spinner"></div><p>Kategoriler yükleniyor...</p></div></main>${bottomNav("categories")}</div>`;

    try {
        const res = await fetch('/api/categories');
        if (!res.ok) throw new Error("Kategoriler yüklenemedi");
        const categories = await res.json();

        app.innerHTML = `<div class="app-shell">
            ${topbar()}
            <main class="content-page" style="padding-bottom: 100px;">
                <div class="content-wrap" style="max-width: 1000px; margin: 0 auto; padding: 24px 16px;">
                    
                    <!-- HERO SECTION -->
                    <section style="margin-bottom: 32px; text-align: center;">
                        <h1 style="font-size: 28px; color: var(--primary-dark); margin: 0 0 12px 0;">Ne arıyorsun?</h1>
                        <p style="color: var(--muted); font-size: 16px; margin: 0 0 24px 0;">İhtiyacın olan yeri keşfet, Yeri sana en uygun seçenekleri bulsun.</p>
                        
                        <div style="position: relative; max-width: 500px; margin: 0 auto;">
                            <form id="cat-search-form" onsubmit="event.preventDefault(); const q=document.getElementById('cat-search').value.trim(); if(q) { window.history.pushState({}, '', '/categories?q=' + encodeURIComponent(q)); route(); }">
                                <input type="text" id="cat-search" placeholder="Market, kafe veya bir yer ara..." 
                                    style="width: 100%; height: 54px; padding: 0 48px 0 20px; border-radius: 12px; border: 1px solid var(--line); font-size: 15px; box-shadow: 0 4px 12px rgba(0,0,0,0.03);">
                                <button type="submit"
                                    style="position: absolute; right: 8px; top: 8px; width: 38px; height: 38px; border-radius: 8px; border: none; background: var(--primary); color: white; display: grid; place-items: center; cursor: pointer;">
                                    ${icons.search}
                                </button>
                            </form>
                        </div>
                    </section>

                    <!-- CATEGORY GRID -->
                    <section style="margin-bottom: 40px;">
                        <h2 style="font-size: 18px; color: var(--text); margin: 0 0 20px 0;">Kategoriler</h2>
                        <div style="display: grid; grid-template-columns: repeat(auto-fill, minmax(140px, 1fr)); gap: 16px;">
                            ${categories.map(c => `
                                <a href="javascript:void(0)" onclick="window.history.pushState({}, '', '/categories?id=${c.id}'); route();" 
                                   style="text-decoration: none; display: flex; flex-direction: column; align-items: center; justify-content: center; background: #fff; padding: 24px 16px; border-radius: 16px; border: 1px solid var(--line); box-shadow: 0 4px 12px rgba(0,0,0,0.02); transition: all 0.2s; cursor: pointer;"
                                   onmouseover="this.style.borderColor='var(--primary)'; this.style.transform='translateY(-2px)';"
                                   onmouseout="this.style.borderColor='var(--line)'; this.style.transform='none';">
                                    <div style="width: 48px; height: 48px; border-radius: 12px; background: var(--soft); color: var(--blue); display: grid; place-items: center; margin-bottom: 12px;">
                                        ${getCategoryIcon(c.name)}
                                    </div>
                                    <strong style="color: var(--text); font-size: 15px; text-align: center; margin-bottom: 4px;">${c.name}</strong>
                                    <span style="color: var(--muted); font-size: 11px; text-align: center; line-height: 1.3;">${getCategorySubtitle(c.name)}</span>
                                </a>
                            `).join('')}
                        </div>
                    </section>

                    <!-- NEED BASED DISCOVERY -->
                    <section>
                        <h2 style="font-size: 18px; color: var(--text); margin: 0 0 20px 0;">Şu an neye ihtiyacın var?</h2>
                        <div style="display: flex; flex-wrap: wrap; gap: 12px;">
                            ${[
                                { label: 'Kahve içmek istiyorum', cat: 'Kafe' },
                                { label: 'Acıktım', cat: 'Restoran' },
                                { label: 'Alışveriş yapacağım', cat: 'Alışveriş' },
                                ].map(n => {
                                const matchedCat = categories.find(c => c.name === n.cat);
                                const onclick = matchedCat ? `window.history.pushState({}, '', '/categories?id=${matchedCat.id}'); route();` : `alert('Yakında!')`;
                                return `
                                <button onclick="${onclick}" style="background: #fff; border: 1px solid var(--line); padding: 12px 20px; border-radius: 20px; font-size: 14px; font-weight: 500; color: var(--text); cursor: pointer; transition: all 0.2s; box-shadow: 0 2px 8px rgba(0,0,0,0.02);"
                                        onmouseover="this.style.borderColor='var(--primary)'; this.style.color='var(--blue)';"
                                        onmouseout="this.style.borderColor='var(--line)'; this.style.color='var(--text)';">
                                    ${n.label}
                                </button>`;
                            }).join('')}
                        </div>
                    </section>
                </div>
            </main>
            ${isAuthenticated() ? yeriMascot() : ""}
            ${bottomNav("categories")}
        </div>`;
        bindGlobalActions();
        
    } catch (e) {
        app.innerHTML = `<div class="app-shell"><main class="content-page" style="padding: 2rem;"><h1>Hata Oluştu</h1><p>${e.message}</p><button class="outline-button" onclick="window.history.back()">Geri Dön</button></main>${bottomNav("categories")}</div>`;
    }
}

async function renderCategoryResults(categoryId, query = "") {
    app.innerHTML = `<div class="app-shell"><main class="content-page"><div class="campaigns-loading"><div class="spinner"></div><p>Sonuçlar yükleniyor...</p></div></main>${bottomNav("categories")}</div>`;
    
    try {
        const url = categoryId 
            ? `/api/businesses?categoryId=${categoryId}`
            : `/api/businesses?search=${encodeURIComponent(query)}`;
            
        const res = await fetch(url);
        let businesses = res.ok ? await res.json() : [];
        
        let headerTitle = "Kategori Sonuçları";
        let headerSubtitle = "Yakınınızdaki işletmeler";
        
        if (categoryId) {
            const catRes = await fetch('/api/categories');
            if (catRes.ok) {
                const cats = await catRes.json();
                const matched = cats.find(c => c.id == categoryId);
                if (matched) {
                    headerTitle = matched.name;
                    headerSubtitle = getCategorySubtitle(matched.name);
                }
            }
        } else if (query) {
            headerTitle = `"${query}" Sonuçları`;
            headerSubtitle = `Arama sonuçları`;
        }
        
        if (businesses.length === 0) {
            app.innerHTML = `<div class="app-shell">
                ${topbar()}
                <main class="content-page" style="padding-bottom: 100px;">
                    <div class="content-wrap" style="max-width: 800px; margin: 0 auto; padding: 24px 16px;">
                        <button onclick="window.history.pushState({}, '', '/categories'); route();" style="background:none; border:none; color:var(--muted); font-size:14px; margin-bottom:16px; cursor:pointer; display:flex; align-items:center; gap:4px;">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" style="width:16px; height:16px; transform:rotate(180deg)"><path d="m6 9 6 6 6-6"/></svg> Geri
                        </button>
                        <div class="empty-state" style="text-align:center; padding: 60px 20px; background: #fff; border-radius: 16px; box-shadow: 0 4px 12px rgba(0,0,0,0.03);">
                            <div class="empty-icon" style="font-size: 48px; color: var(--line); margin-bottom: 16px;">${icons.target}</div>
                            <h3 style="color: var(--primary-dark); font-size: 20px; margin-bottom: 8px;">Sonuç Bulunamadı</h3>
                            <p style="color: var(--muted); margin-bottom: 24px;">Bu arama için henüz yakınında bir işletme bulamadık.</p>
                            <button class="primary-button" onclick="window.history.pushState({}, '', '/'); route();">Haritada Keşfet</button>
                        </div>
                    </div>
                </main>
                ${isAuthenticated() ? yeriMascot() : ""}
                ${bottomNav("categories")}
            </div>`;
            bindGlobalActions();
            return;
        }

        // Active Campaigns for badges
        let allCampaigns = [];
        try {
            const campRes = await fetch('/api/campaigns');
            if (campRes.ok) allCampaigns = await campRes.json();
        } catch (e) {}

        const today = new Date();
        today.setHours(0,0,0,0);
        
        app.innerHTML = `<div class="app-shell">
            ${topbar()}
            <main class="content-page" style="padding-bottom: 100px;">
                <div class="content-wrap" style="max-width: 800px; margin: 0 auto; padding: 24px 16px;">
                    <button onclick="window.history.pushState({}, '', '/categories'); route();" style="background:none; border:none; color:var(--muted); font-size:14px; margin-bottom:16px; cursor:pointer; display:flex; align-items:center; gap:4px;">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" style="width:16px; height:16px; transform:rotate(180deg)"><path d="m6 9 6 6 6-6"/></svg> Geri
                    </button>
                    
                    <h1 style="font-size: 24px; color: var(--text); margin: 0 0 4px 0;">${headerTitle}</h1>
                    <p style="color: var(--muted); font-size: 14px; margin: 0 0 24px 0;">${headerSubtitle}</p>
                    
                    <div style="display: flex; flex-direction: column; gap: 16px;">
                        ${businesses.map(b => {
                            const bCampaigns = allCampaigns.filter(c => {
                                const end = new Date(c.endDate); end.setHours(0,0,0,0);
                                return c.businessId === b.id && end >= today;
                            });
                            return renderBusinessResultCard(b, bCampaigns.length > 0);
                        }).join('')}
                    </div>
                </div>
            </main>
            ${isAuthenticated() ? yeriMascot() : ""}
            ${bottomNav("categories")}
        </div>`;
        bindGlobalActions();
        
    } catch(e) {
        app.innerHTML = `<div class="app-shell"><main class="content-page" style="padding: 2rem;"><h1>Hata Oluştu</h1><p>${e.message}</p><button class="outline-button" onclick="window.history.back()">Geri Dön</button></main>${bottomNav("categories")}</div>`;
    }
}

function renderBusinessResultCard(business, hasCampaign) {
    const categoryMap = {1: 'Restoran', 2: 'Kafe', 7: 'Market', 8: 'Eczane', 10: 'Hastane', 11: 'ATM', 12: 'Akaryakıt', 13: 'Alışveriş', 14: 'Spor', 15: 'Eğlence'};
    const catName = categoryMap[business.categoryId] || 'İşletme';
    
    let imageUrl = business.coverImagePath;
    if (!imageUrl) {
        if (catName === 'Market') imageUrl = 'https://images.unsplash.com/photo-1604719312566-8912e9227c6a?auto=format&fit=crop&w=400&q=80';
        else if (catName === 'Restoran') imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=400&q=80';
        else if (catName === 'Kafe') imageUrl = 'https://images.unsplash.com/photo-1501339847302-ac426a4a7cbb?auto=format&fit=crop&w=400&q=80';
        else if (catName === 'Eczane') imageUrl = 'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=400&q=80';
        else imageUrl = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=400&q=80';
    }

    return `
    <div style="background: #fff; border-radius: 16px; border: 1px solid var(--line); box-shadow: 0 4px 12px rgba(0,0,0,0.02); overflow: hidden; display: flex; flex-direction: column;">
        <div style="display: flex; flex-direction: row; align-items: stretch;">
            <div style="width: 120px; flex-shrink: 0; background-image: url('${imageUrl}'); background-size: cover; background-position: center;"></div>
            <div style="padding: 16px; flex: 1; display: flex; flex-direction: column; justify-content: center;">
                <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 8px;">
                    <div>
                        <span style="font-size: 11px; color: var(--blue); font-weight: 600; text-transform: uppercase; letter-spacing: 0.5px;">${catName}</span>
                        <h3 style="margin: 4px 0 8px 0; font-size: 18px; color: var(--text);">${business.name}</h3>
                    </div>
                    ${business.rating ? `<div style="background: var(--soft); color: var(--primary-dark); padding: 4px 8px; border-radius: 8px; font-weight: 700; font-size: 13px;">★ ${business.rating}</div>` : ''}
                </div>
                
                <div style="display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px;">
                    <span style="background: #f1f5f9; color: #475569; padding: 4px 8px; border-radius: 4px; font-size: 11px; font-weight: 500; display: inline-flex; align-items: center; gap: 4px;">
                        ${icons.target} 0.5 km
                    </span>
                    ${business.openTime ? `
                    <span style="background: #ecfdf5; color: #059669; padding: 4px 8px; border-radius: 4px; font-size: 11px; font-weight: 500;">Şu an açık</span>` : ''}
                    ${hasCampaign ? `
                    <span style="background: #fff7ed; color: #ea580c; padding: 4px 8px; border-radius: 4px; font-size: 11px; font-weight: 600; display: inline-flex; align-items: center; gap: 4px;">
                        ${icons.ticket} Kampanyalı
                    </span>` : ''}
                </div>
                <p style="margin: 0; font-size: 13px; color: var(--muted); line-height: 1.4; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;">
                    ${business.description || business.address || 'Detaylı bilgi için tıklayın.'}
                </p>
            </div>
        </div>
        <div style="padding: 12px 16px; background: #fafafa; border-top: 1px solid var(--line); display: flex; gap: 12px;">
            <button class="primary-button" onclick="focusBusinessOnMap(${business.id})" style="flex: 1; padding: 8px; font-size: 13px; display: flex; justify-content: center; align-items: center; gap: 6px;">
                ${icons.target} Haritada Göster
            </button>
            <button class="outline-button" onclick="window.history.pushState({}, '', '/business-detail?id=${business.id}'); route();" style="flex: 1; padding: 8px; font-size: 13px;">
                Detayları Gör
            </button>
        </div>
    </div>`;
}


function collectIntroData() {
    const getPillValue = (labelText) => {
        const labels = Array.from(document.querySelectorAll('.field label'));
        const label = labels.find(l => l.innerText.includes(labelText));
        return label ? label.parentElement.querySelector('.pill.active')?.innerText : undefined;
    };
    return {
        preferences: {
            ageRange: getPillValue("Yaş aralığın"),
            gender: getPillValue("Cinsiyet"),
            campaignFrequency: getPillValue("Ne sıklıkla"),
            budgetPreference: getPillValue("Bütçe tercihin"),
            hobby: document.querySelector('input[placeholder="Örn: spor, kahve, sohbet, sinema"]')?.value
        }
    };
}

function collectInterestsData() {
    const selected = Array.from(document.querySelectorAll('.interest-card.selected')).map(c => ({
        id: parseInt(c.dataset.id),
        name: c.dataset.name
    }));
    const prefs = (window.registrationData && window.registrationData.preferences) ? window.registrationData.preferences : {};
    prefs.preferredCategories = selected;
    return { preferences: prefs };
}



function showToast(message) {
    let toast = document.getElementById("global-toast");
    if (!toast) {
        toast = document.createElement("div");
        toast.id = "global-toast";
        toast.style.cssText = "position:fixed; bottom:80px; left:50%; transform:translateX(-50%); background:#334155; color:#fff; padding:12px 24px; border-radius:30px; font-size:14px; z-index:9999; opacity:0; transition:opacity 0.3s ease; box-shadow:0 4px 12px rgba(0,0,0,0.15); pointer-events:none;";
        document.body.appendChild(toast);
    }
    toast.innerText = message;
    toast.style.opacity = "1";
    setTimeout(() => { toast.style.opacity = "0"; }, 3000);
}

// --- BUSINESS PROFILE ---

async function renderBusinessProfile() {
    app.innerHTML = `<div class="app-shell">
        <main class="content-page" style="padding-bottom: 100px; background: #E8EDF3; min-height: 100vh;">
            <div class="content-wrap" style="max-width: 900px; margin: 0 auto; padding: 24px 16px;">
                
                <!-- Header with Save -->
                <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:20px; position: sticky; top: 0; z-index: 50; background: #E8EDF3; padding: 8px 0;">
                    <h2 style="margin: 0; color: var(--primary-dark); font-size: 22px;">İşletmem</h2>
                    <button id="bp-save-all-btn" class="primary-button" onclick="bpSaveAll()" style="width: auto; padding: 10px 28px; font-size: 14px; font-weight: 600;">Tüm Değişiklikleri Kaydet</button>
                </div>
                
                <div id="bp-loading" style="text-align:center; padding: 40px; color: var(--muted);">Yükleniyor...</div>
                
                <div id="bp-content" style="display: none; flex-direction: column; gap: 8px;">
                    
                    <!-- Accordion: İşletme Bilgileri -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-info')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">İşletme Bilgileri</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-info" style="transition: transform 0.2s; display:inline-block;">▼</span>
                        </div>
                        <div id="bp-sec-info" class="bp-acc-body" style="padding: 0 20px 20px 20px;">
                            <div class="field" style="margin-bottom:12px;">
                                <label>İşletme Adı / Ticari Unvan</label>
                                <input type="text" id="bp-name" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Kategori</label>
                                <select id="bp-category" class="input-field" style="width:100%;"><option value="">Yükleniyor...</option></select>
                            </div>
                            <div class="field" style="margin-bottom:0;">
                                <label>İşletme Telefonu</label>
                                <input type="tel" id="bp-phone" class="input-field" style="width:100%;" />
                            </div>
                        </div>
                    </div>
                    
                    <!-- Accordion: Adres & Konum -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-address')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">Adres & Konum</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-address" style="transition: transform 0.2s; display:inline-block;">▶</span>
                        </div>
                        <div id="bp-sec-address" class="bp-acc-body" style="display:none; padding: 0 20px 20px 20px;">
                            <div class="field" style="margin-bottom:12px;">
                                <label>İl</label>
                                <select id="bp-city" class="input-field" style="width:100%;" onchange="bpLoadDistricts()"></select>
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>İlçe</label>
                                <select id="bp-district" class="input-field" style="width:100%;" onchange="bpLoadNeighborhoods()"></select>
                            </div>
                            <div class="field" style="margin-bottom:12px; position:relative;">
                                <label>Mahalle</label>
                                <input type="text" id="bp-neighborhood-search" class="input-field" style="width:100%;" placeholder="Ara veya seç..." autocomplete="off" onfocus="document.getElementById('bp-neighborhood-dropdown').style.display='block'" oninput="bpFilterNeighborhoods(this.value)" />
                                <input type="hidden" id="bp-neighborhood-id" />
                                <div id="bp-neighborhood-dropdown" style="display:none; position:absolute; top:100%; left:0; right:0; max-height:200px; overflow-y:auto; background:#fff; border:1px solid #ddd; border-radius: 8px; z-index:100; box-shadow: 0 4px 12px rgba(0,0,0,0.1);"></div>
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Açık Adres</label>
                                <textarea id="bp-address" class="input-field" style="width:100%; min-height: 60px; resize: vertical;"></textarea>
                            </div>
                            <div style="margin-bottom: 8px; display:flex; justify-content:space-between; align-items:center;">
                                <label style="font-weight:600; font-size:13px;">Haritada Doğrula</label>
                                <button class="outline-button" onclick="bpUseMyLocation()" style="padding: 4px 12px; font-size: 12px;">${icons.target} Konumumu Kullan</button>
                            </div>
                            <div id="bp-map" style="width:100%; height: 200px; border-radius: 8px; border: 1px solid #DCE3EA; background: #eee;"></div>
                            <input type="hidden" id="bp-lat" />
                            <input type="hidden" id="bp-lng" />
                        </div>
                    </div>
                    
                    <!-- Accordion: Yetkili / Hesap Bilgileri -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-auth')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">Yetkili / Hesap Bilgileri</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-auth" style="transition: transform 0.2s; display:inline-block;">▶</span>
                        </div>
                        <div id="bp-sec-auth" class="bp-acc-body" style="display:none; padding: 0 20px 20px 20px;">
                            <div class="field" style="margin-bottom:12px;">
                                <label>Yetkili Kişi Ad Soyad</label>
                                <input type="text" id="bp-fullname" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Yetkili Telefonu</label>
                                <input type="tel" id="bp-profile-phone" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>TC Kimlik No</label>
                                <input type="text" id="bp-tc" class="input-field" style="width:100%;" placeholder="Maskelenmiş gösterilir" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>İşletme Türü</label>
                                <select id="bp-bustype" class="input-field" style="width:100%;">
                                    <option value="">Seçiniz</option>
                                    <option value="sole">Şahıs Şirketi</option>
                                    <option value="corp">Limited veya Anonim Şirketi</option>
                                </select>
                            </div>
                            <hr style="border:0; border-top: 1px solid #E8EDF3; margin: 16px 0;" />
                            <div class="field" style="margin-bottom:12px;">
                                <label>E-posta (Hesap)</label>
                                <div style="display:flex; gap: 8px;">
                                    <input type="email" id="bp-email" class="input-field" style="flex:1;" readonly />
                                    <button class="outline-button" onclick="bpEditEmail()" style="padding: 0 12px; font-size: 13px;">Değiştir</button>
                                </div>
                            </div>
                            <button class="outline-button" onclick="bpEditPassword()" style="width:100%; font-size: 13px;">Şifre Değiştir</button>
                        </div>
                    </div>
                    
                    <!-- Accordion: Vergi Bilgileri -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-tax')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">Vergi Bilgileri</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-tax" style="transition: transform 0.2s; display:inline-block;">▶</span>
                        </div>
                        <div id="bp-sec-tax" class="bp-acc-body" style="display:none; padding: 0 20px 20px 20px;">
                            <div class="field" style="margin-bottom:12px;">
                                <label>Vergi Dairesi İli</label>
                                <select id="bp-taxcity" class="input-field" style="width:100%;" onchange="bpLoadTaxOffices()"></select>
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Vergi Dairesi</label>
                                <select id="bp-taxoffice" class="input-field" style="width:100%;"></select>
                            </div>
                            <div class="field" style="margin-bottom:0;">
                                <label>Vergi Kimlik No</label>
                                <input type="text" id="bp-taxno" class="input-field" style="width:100%;" />
                            </div>
                        </div>
                    </div>
                    
                    <!-- Accordion: İşletme Logosu -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-logo')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">İşletme Logosu</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-logo" style="transition: transform 0.2s; display:inline-block;">▶</span>
                        </div>
                        <div id="bp-sec-logo" class="bp-acc-body" style="display:none; padding: 0 20px 20px 20px;">
                            <div style="display:flex; gap: 16px; align-items:center;">
                                <div id="bp-logo-container" style="width:80px; height:80px; border-radius:12px; border:2px dashed #DCE3EA; display:flex; align-items:center; justify-content:center; overflow:hidden; background:#f8fafc; flex-shrink:0;">
                                    <span id="bp-logo-placeholder" style="color:#94a3b8; font-size:11px; text-align:center;">Logo yok</span>
                                    <img id="bp-logo-preview" style="width:100%; height:100%; object-fit:contain; display:none;" />
                                </div>
                                <div style="flex:1;">
                                    <input type="file" id="bp-logo-file" accept=".jpg,.jpeg,.png,.webp" style="font-size:13px; margin-bottom:8px;" onchange="bpHandleLogoSelect(this)" />
                                    <p style="font-size:11px; color:var(--muted); margin:0;">Maksimum 5MB. JPG, PNG, WEBP.</p>
                                </div>
                            </div>
                        </div>
                    </div>
                    
                    <!-- Accordion: Çalışma Saatleri -->
                    <div class="bp-accordion-card" style="background: #FFF; border: 1px solid #DCE3EA; border-radius: 12px; box-shadow: 0 2px 8px rgba(15,23,42,0.04); overflow: hidden;">
                        <div class="bp-acc-header" onclick="bpToggleSection('bp-sec-hours')" style="padding: 16px 20px; cursor: pointer; display:flex; justify-content:space-between; align-items:center; user-select:none;">
                            <h3 style="margin: 0; font-size: 15px; font-weight: 600; color: var(--text);">Çalışma Saatleri</h3>
                            <span class="bp-chevron" id="bp-chev-bp-sec-hours" style="transition: transform 0.2s; display:inline-block;">▶</span>
                        </div>
                        <div id="bp-sec-hours" class="bp-acc-body" style="display:none; padding: 0 20px 20px 20px;">
                            <div style="display:flex; gap:16px;">
                                <div class="field" style="flex:1;">
                                    <label>Açılış</label>
                                    <input type="time" id="bp-open" class="input-field" style="width:100%;" />
                                </div>
                                <div class="field" style="flex:1;">
                                    <label>Kapanış</label>
                                    <input type="time" id="bp-close" class="input-field" style="width:100%;" />
                                </div>
                            </div>
                        </div>
                    </div>
                    
                </div>
            </div>
        </main>
        ${bottomNav("business-profile", "business")}
    </div>`;
    
    await bpLoadInitialData();
}

let bpMap = null;
let bpMarker = null;
let bpNeighborhoodsCache = [];
let bpLogoChanged = false;

function bpToggleSection(sectionId) {
    const section = document.getElementById(sectionId);
    const chevron = document.getElementById('bp-chev-' + sectionId);
    if (!section) return;
    
    const isOpen = section.style.display !== 'none';
    
    // Close all sections first (accordion behavior)
    document.querySelectorAll('.bp-acc-body').forEach(el => {
        el.style.display = 'none';
    });
    document.querySelectorAll('.bp-chevron').forEach(el => {
        el.textContent = '▶';
    });
    
    if (!isOpen) {
        section.style.display = 'block';
        if (chevron) chevron.textContent = '▼';
        
        // If opening the map section, init or resize the map
        if (sectionId === 'bp-sec-address') {
            setTimeout(() => {
                if (!window._bpMapInitialized) {
                    bpInitMap(window._bpInitLat, window._bpInitLng);
                } else if (bpMap) {
                    bpMap.resize();
                }
            }, 150);
        }
    }
}

function bpHandleLogoSelect(input) {
    if (input.files && input.files[0]) {
        bpLogoChanged = true;
        const reader = new FileReader();
        reader.onload = function(e) {
            const preview = document.getElementById('bp-logo-preview');
            const placeholder = document.getElementById('bp-logo-placeholder');
            preview.src = e.target.result;
            preview.style.display = 'block';
            if (placeholder) placeholder.style.display = 'none';
        }
        reader.readAsDataURL(input.files[0]);
    }
}

async function bpLoadInitialData() {
    try {
        const [profileRes, businessRes, catsRes, citiesRes] = await Promise.all([
            fetch("/api/auth/me", { cache: 'no-store' }),
            fetch("/api/businesses/me", { cache: 'no-store' }),
            fetch("/api/categories"),
            fetch("/api/locations/cities")
        ]);

        if (profileRes.status === 401 || businessRes.status === 401) {
            logout();
            return;
        }

        const profile = await profileRes.json();
        const business = await businessRes.json();
        const cats = await catsRes.json();
        const cities = await citiesRes.json();

        // Populate category select — API already filters IsActive=1, no need to check isActive
        const catSelect = document.getElementById("bp-category");
        catSelect.innerHTML = `<option value="">Seçiniz</option>`;
        cats.forEach(c => {
            catSelect.innerHTML += `<option value="${c.id}">${c.name}</option>`;
        });
        
        const citySelect = document.getElementById("bp-city");
        const taxCitySelect = document.getElementById("bp-taxcity");
        citySelect.innerHTML = `<option value="">Seçiniz</option>`;
        taxCitySelect.innerHTML = `<option value="">Seçiniz</option>`;
        cities.forEach(c => {
            citySelect.innerHTML += `<option value="${c.id}">${c.name}</option>`;
            taxCitySelect.innerHTML += `<option value="${c.id}">${c.name}</option>`;
        });

        // Profile fields
        document.getElementById("bp-fullname").value = profile.fullName || "";
        document.getElementById("bp-profile-phone").value = profile.phone || "";
        if(profile.tcKimlikNo) document.getElementById("bp-tc").value = "********" + profile.tcKimlikNo.slice(-3);
        if(profile.businessType) document.getElementById("bp-bustype").value = profile.businessType;
        document.getElementById("bp-email").value = profile.email || "";
        
        // Tax info
        if (profile.taxCity) {
            const tCity = cities.find(c => c.name === profile.taxCity);
            if (tCity) {
                taxCitySelect.value = tCity.id;
                await bpLoadTaxOffices(tCity.id, profile.taxOffice);
            }
        }
        document.getElementById("bp-taxno").value = profile.taxNumber || "";

        // Business fields
        document.getElementById("bp-name").value = business.name || "";
        if (business.categoryId) {
            catSelect.value = business.categoryId;
        }
        document.getElementById("bp-phone").value = business.phone || "";
        
        // Address cascade
        if (business.cityId) {
            citySelect.value = business.cityId;
            await bpLoadDistricts(business.cityId, business.districtId);
            if (business.districtId) {
                await bpLoadNeighborhoods(business.districtId, business.neighborhoodId);
            }
        }
        document.getElementById("bp-address").value = business.address || "";
        
        // Logo
        const preview = document.getElementById("bp-logo-preview");
        const placeholder = document.getElementById("bp-logo-placeholder");
        if (business.logoPath) {
            preview.src = business.logoPath + "?t=" + Date.now();
            preview.style.display = "block";
            if (placeholder) placeholder.style.display = "none";
        } else {
            preview.style.display = "none";
            if (placeholder) placeholder.style.display = "block";
        }
        bpLogoChanged = false;
        
        // Hours
        if (business.openTime) document.getElementById("bp-open").value = business.openTime.substring(0,5);
        if (business.closeTime) document.getElementById("bp-close").value = business.closeTime.substring(0,5);

        // Show content
        document.getElementById("bp-loading").style.display = "none";
        document.getElementById("bp-content").style.display = "flex";
        
        // Map
        setTimeout(() => {
            if (document.getElementById("bp-sec-address").style.display !== 'none') {
                bpInitMap(business.latitude, business.longitude);
            } else {
                // Store coords for lazy init
                window._bpInitLat = business.latitude;
                window._bpInitLng = business.longitude;
                window._bpMapInitialized = false;
            }
        }, 100);

    } catch(e) {
        console.error("Error loading business profile:", e);
        const loadingDiv = document.getElementById("bp-loading");
        if (loadingDiv) {
            loadingDiv.innerHTML = `<div style="color:var(--danger); margin-bottom:12px;">İşletme bilgileri yüklenemedi.</div><button class="outline-button" onclick="bpLoadInitialData()">Tekrar Dene</button>`;
        } else {
            showToast("Veriler yüklenirken hata oluştu.");
        }
    }
}

async function bpLoadTaxOffices(cityId, preselectName) {
    if(!cityId) cityId = document.getElementById("bp-taxcity").value;
    const toSelect = document.getElementById("bp-taxoffice");
    toSelect.innerHTML = `<option value="">Seçiniz</option>`;
    if(!cityId) return;
    
    try {
        const res = await fetch(`/api/locations/cities/${cityId}/tax-offices`);
        const offices = await res.json();
        offices.forEach(o => {
            toSelect.innerHTML += `<option value="${o.name}">${o.name}</option>`;
        });
        if(preselectName) toSelect.value = preselectName;
    } catch(e) { console.error("Tax offices load error:", e); }
}

async function bpLoadDistricts(cityId, preselectId) {
    if(!cityId) cityId = document.getElementById("bp-city").value;
    const distSelect = document.getElementById("bp-district");
    distSelect.innerHTML = `<option value="">Seçiniz</option>`;
    document.getElementById("bp-neighborhood-search").value = "";
    document.getElementById("bp-neighborhood-id").value = "";
    bpNeighborhoodsCache = [];
    if(!cityId) return;
    
    try {
        const res = await fetch(`/api/locations/cities/${cityId}/districts`);
        const districts = await res.json();
        districts.forEach(d => {
            distSelect.innerHTML += `<option value="${d.id}">${d.name}</option>`;
        });
        if(preselectId) {
            distSelect.value = preselectId;
        }
    } catch(e) { console.error("Districts load error:", e); }
}

async function bpLoadNeighborhoods(distId, preselectId) {
    if(!distId) distId = document.getElementById("bp-district").value;
    document.getElementById("bp-neighborhood-search").value = "";
    document.getElementById("bp-neighborhood-id").value = "";
    if(!distId) {
        bpNeighborhoodsCache = [];
        return;
    }
    
    try {
        const res = await fetch(`/api/locations/districts/${distId}/neighborhoods`);
        bpNeighborhoodsCache = await res.json();
        if(preselectId) {
            const n = bpNeighborhoodsCache.find(x => x.id == preselectId);
            if(n) {
                document.getElementById("bp-neighborhood-search").value = n.name;
                document.getElementById("bp-neighborhood-id").value = n.id;
            }
        }
    } catch(e) { console.error("Neighborhoods load error:", e); }
}

function bpFilterNeighborhoods(q) {
    const dropdown = document.getElementById("bp-neighborhood-dropdown");
    dropdown.innerHTML = "";
    if(!q) { dropdown.style.display="none"; return; }
    
    const filtered = bpNeighborhoodsCache.filter(n => n.name.toLowerCase().includes(q.toLowerCase())).slice(0,20);
    if(filtered.length === 0) {
        dropdown.innerHTML = `<div style="padding:8px 12px; color:#999; font-size:13px;">Sonuç bulunamadı</div>`;
    } else {
        filtered.forEach(n => {
            const div = document.createElement("div");
            div.style.cssText = "padding:8px 12px; cursor:pointer; border-bottom:1px solid #f1f5f9; font-size:13px;";
            div.innerText = n.name;
            div.onmouseenter = () => div.style.background = "#f1f5f9";
            div.onmouseleave = () => div.style.background = "#fff";
            div.onmousedown = (e) => {
                e.preventDefault();
                document.getElementById("bp-neighborhood-search").value = n.name;
                document.getElementById("bp-neighborhood-id").value = n.id;
                dropdown.style.display="none";
            };
            dropdown.appendChild(div);
        });
    }
    dropdown.style.display="block";
}

document.addEventListener("click", (e) => {
    const search = document.getElementById("bp-neighborhood-search");
    const drop = document.getElementById("bp-neighborhood-dropdown");
    if(search && drop && e.target !== search && !drop.contains(e.target)) {
        drop.style.display = "none";
    }
});

function bpInitMap(lat, lng) {
    if (bpMap) { bpMap.remove(); bpMap = null; bpMarker = null; }
    
    let center = [35.3213, 39.0590];
    let zoom = 5;
    if(lat && lng) {
        center = [parseFloat(lng), parseFloat(lat)];
        zoom = 14;
        document.getElementById("bp-lat").value = lat;
        document.getElementById("bp-lng").value = lng;
    }
    
    bpMap = new maplibregl.Map({
        container: 'bp-map',
        style: 'https://tiles.openfreemap.org/styles/positron',
        center: center,
        zoom: zoom
    });
    
    if(lat && lng) {
        bpMarker = new maplibregl.Marker({ draggable: true, color: "#2563eb" })
            .setLngLat([parseFloat(lng), parseFloat(lat)])
            .addTo(bpMap);
            
        bpMarker.on('dragend', () => {
            const lngLat = bpMarker.getLngLat();
            document.getElementById("bp-lat").value = lngLat.lat;
            document.getElementById("bp-lng").value = lngLat.lng;
        });
    }
    
    bpMap.on('click', (e) => {
        if(!bpMarker) {
            bpMarker = new maplibregl.Marker({ draggable: true, color: "#2563eb" })
                .setLngLat(e.lngLat)
                .addTo(bpMap);
            bpMarker.on('dragend', () => {
                const lngLat = bpMarker.getLngLat();
                document.getElementById("bp-lat").value = lngLat.lat;
                document.getElementById("bp-lng").value = lngLat.lng;
            });
        } else {
            bpMarker.setLngLat(e.lngLat);
        }
        document.getElementById("bp-lat").value = e.lngLat.lat;
        document.getElementById("bp-lng").value = e.lngLat.lng;
    });
    
    window._bpMapInitialized = true;
}

function bpUseMyLocation() {
    // Lazy init map if needed
    if (!window._bpMapInitialized) {
        bpInitMap(null, null);
    }
    if(navigator.geolocation) {
        navigator.geolocation.getCurrentPosition((pos) => {
            const lat = pos.coords.latitude;
            const lng = pos.coords.longitude;
            if (bpMap) bpMap.flyTo({ center: [lng, lat], zoom: 15 });
            if(!bpMarker) {
                bpMarker = new maplibregl.Marker({ draggable: true, color: "#2563eb" })
                    .setLngLat([lng, lat])
                    .addTo(bpMap);
                bpMarker.on('dragend', () => {
                    const lngLat = bpMarker.getLngLat();
                    document.getElementById("bp-lat").value = lngLat.lat;
                    document.getElementById("bp-lng").value = lngLat.lng;
                });
            } else {
                bpMarker.setLngLat([lng, lat]);
            }
            document.getElementById("bp-lat").value = lat;
            document.getElementById("bp-lng").value = lng;
        }, () => {
            showToast("Konum alınamadı.");
        });
    }
}

async function bpSaveAll() {
    const btn = document.getElementById("bp-save-all-btn");
    const origText = btn.innerText;
    btn.innerText = "Kaydediliyor...";
    btn.disabled = true;
    btn.style.opacity = "0.7";

    const errors = [];

    try {
        // 1. Upload Logo if changed
        if (bpLogoChanged) {
            const fileInput = document.getElementById("bp-logo-file");
            if (fileInput && fileInput.files[0]) {
                const formData = new FormData();
                formData.append("file", fileInput.files[0]);
                formData.append("type", "logo");
                
                const logoRes = await fetch("/api/businesses/me/upload", {
                    method: "POST",
                    body: formData
                });
                if (!logoRes.ok) {
                    const errData = await logoRes.json().catch(() => ({}));
                    errors.push("Logo: " + (errData.message || "Yüklenemedi"));
                }
            }
        }

        // 2. Save Profile Data
        const tcVal = document.getElementById("bp-tc").value;
        const citySel = document.getElementById("bp-taxcity");
        let taxCityVal = citySel.options[citySel.selectedIndex]?.text;
        if(taxCityVal === "Seçiniz") taxCityVal = null;
        
        const profilePayload = {
            fullName: document.getElementById("bp-fullname").value || null,
            phone: document.getElementById("bp-profile-phone").value || null,
            businessType: document.getElementById("bp-bustype").value || null,
            taxCity: taxCityVal,
            taxOffice: document.getElementById("bp-taxoffice").value || null,
            taxNumber: document.getElementById("bp-taxno").value || null
        };
        if(tcVal && !tcVal.includes("*")) {
            profilePayload.tcKimlikNo = tcVal;
        }

        const pRes = await fetch("/api/auth/me/profile", {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(profilePayload)
        });
        if (!pRes.ok) {
            const errData = await pRes.json().catch(() => ({}));
            errors.push("Yetkili bilgileri: " + (errData.message || "Kaydedilemedi"));
        }

        // 3. Save Business Data
        const lat = document.getElementById("bp-lat").value;
        const lng = document.getElementById("bp-lng").value;
        const businessPayload = {
            name: document.getElementById("bp-name").value || null,
            categoryId: parseInt(document.getElementById("bp-category").value) || null,
            phone: document.getElementById("bp-phone").value || null,
            cityId: parseInt(document.getElementById("bp-city").value) || null,
            districtId: parseInt(document.getElementById("bp-district").value) || null,
            neighborhoodId: parseInt(document.getElementById("bp-neighborhood-id").value) || null,
            address: document.getElementById("bp-address").value || null,
            latitude: lat ? parseFloat(lat) : null,
            longitude: lng ? parseFloat(lng) : null,
            openTime: document.getElementById("bp-open").value || null,
            closeTime: document.getElementById("bp-close").value || null
        };

        const bRes = await fetch("/api/businesses/me", {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(businessPayload)
        });
        if (!bRes.ok) {
            const errData = await bRes.json().catch(() => ({}));
            errors.push("İşletme bilgileri: " + (errData.message || "Kaydedilemedi"));
        }

        if (errors.length > 0) {
            showToast("Hata: " + errors.join(", "));
        } else {
            showToast("İşletme bilgileriniz güncellendi.");
        }
        
        // Reload to resync with DB
        await bpLoadInitialData();

    } catch (e) {
        console.error("Save error:", e);
        showToast(e.message || "Kaydetme işlemi başarısız.");
    } finally {
        btn.innerText = origText;
        btn.disabled = false;
        btn.style.opacity = "1";
    }
}

function bpEditEmail() {
    const newEmail = prompt("Yeni e-posta adresini girin:");
    if(newEmail) {
        fetch("/api/auth/me/email", {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ newEmail })
        }).then(async res => {
            if (res.ok) {
                document.getElementById("bp-email").value = newEmail;
                showToast("E-posta güncellendi.");
            } else {
                const err = await res.json().catch(() => ({}));
                showToast(err.message || "E-posta güncellenemedi.");
            }
        });
    }
}

function bpEditPassword() {
    const current = prompt("Mevcut şifrenizi girin:");
    if(!current) return;
    const newP = prompt("Yeni şifrenizi girin (en az 6 karakter):");
    if(!newP) return;
    const confirmP = prompt("Yeni şifrenizi tekrar girin:");
    if(newP !== confirmP) {
        showToast("Şifreler eşleşmiyor!");
        return;
    }
    fetch("/api/auth/me/password", {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ currentPassword: current, newPassword: newP, confirmPassword: confirmP })
    }).then(async res => {
        if(res.ok) showToast("Şifreniz güncellendi.");
        else {
            const err = await res.json().catch(() => ({}));
            showToast(err.message || "Şifre güncellenemedi.");
        }
    });
}

// --- END BUSINESS PROFILE ---
