// --- MENU ---

async function renderMenu() {
    window.activeMenuCategory = null;
    window.menuData = { categories: [], items: {}, recentItems: [] };
    
    app.innerHTML = `<div class="app-shell">
        ${topbar()}
        <main class="content-page" style="padding-bottom: 100px; background: #E8EDF3; min-height: 100vh;">
            <div class="content-header" style="background: #fff; border-radius: 16px; padding: 24px; margin: 16px; margin-bottom: 24px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                <div style="display:flex; align-items:center; gap: 16px; margin-bottom: 24px;">
                    <div style="width: 48px; height: 48px; background: var(--primary); color: white; border-radius: 12px; display:flex; align-items:center; justify-content:center;">
                        ${icons.utensils || '🍽️'}
                    </div>
                    <div>
                        <h1 style="margin: 0; font-size: 24px; color: var(--primary-dark);">Menüm</h1>
                        <p style="margin: 4px 0 0 0; color: var(--muted); font-size: 14px;">Menünü birkaç farklı yöntemle kolayca ekle ve yönet.</p>
                    </div>
                </div>

                <div class="menu-action-cards" style="display: flex; gap: 16px; overflow-x: auto; padding-bottom: 8px;">
                    <div onclick="openMenuModal('pdf')" class="menu-action-card" style="flex: 1; min-width: 200px; display: flex; align-items: center; gap: 16px; background: #fdf2f2; padding: 16px; border-radius: 12px; border: 1px solid #fecaca; cursor: pointer; transition: all 0.2s;">
                        <div style="background: white; width: 40px; height: 40px; border-radius: 8px; display:flex; align-items:center; justify-content:center; color: #ef4444; flex-shrink: 0;">📄</div>
                        <div style="flex:1;">
                            <div style="font-weight: 600; font-size: 15px; color: #7f1d1d;">PDF Yükle</div>
                            <div style="font-size: 12px; color: #991b1b; margin-top: 2px;">Menü dosyanı yükle, ürünlerini otomatik çıkar.</div>
                        </div>
                        <div style="color: #ef4444;">${icons.chevron || '>'}</div>
                    </div>

                    <div onclick="openMenuModal('link')" class="menu-action-card" style="flex: 1; min-width: 200px; display: flex; align-items: center; gap: 16px; background: #f0fdf4; padding: 16px; border-radius: 12px; border: 1px solid #bbf7d0; cursor: pointer; transition: all 0.2s;">
                        <div style="background: white; width: 40px; height: 40px; border-radius: 8px; display:flex; align-items:center; justify-content:center; color: #22c55e; flex-shrink: 0;">🔗</div>
                        <div style="flex:1;">
                            <div style="font-weight: 600; font-size: 15px; color: #14532d;">Linkten Aktar</div>
                            <div style="font-size: 12px; color: #166534; margin-top: 2px;">Web sitedeki menü linkini ekle, biz içe aktaralım.</div>
                        </div>
                        <div style="color: #22c55e;">${icons.chevron || '>'}</div>
                    </div>

                    <div onclick="openMenuModal('photo')" class="menu-action-card" style="flex: 1; min-width: 200px; display: flex; align-items: center; gap: 16px; background: #faf5ff; padding: 16px; border-radius: 12px; border: 1px solid #e9d5ff; cursor: pointer; transition: all 0.2s;">
                        <div style="background: white; width: 40px; height: 40px; border-radius: 8px; display:flex; align-items:center; justify-content:center; color: #a855f7; flex-shrink: 0;">📸</div>
                        <div style="flex:1;">
                            <div style="font-weight: 600; font-size: 15px; color: #581c87;">Fotoğraf Tara</div>
                            <div style="font-size: 12px; color: #6b21a8; margin-top: 2px;">Menü fotoğrafını yükle, ürünleri tanıyalım.</div>
                        </div>
                        <div style="color: #a855f7;">${icons.chevron || '>'}</div>
                    </div>

                    <div onclick="openMenuItemModal()" class="menu-action-card" style="flex: 1; min-width: 200px; display: flex; align-items: center; gap: 16px; background: #fffbeb; padding: 16px; border-radius: 12px; border: 1px solid #fde68a; cursor: pointer; transition: all 0.2s;">
                        <div style="background: white; width: 40px; height: 40px; border-radius: 8px; display:flex; align-items:center; justify-content:center; color: #f59e0b; flex-shrink: 0;">➕</div>
                        <div style="flex:1;">
                            <div style="font-weight: 600; font-size: 15px; color: #78350f;">Elle Ürün Gir</div>
                            <div style="font-size: 12px; color: #92400e; margin-top: 2px;">Ürünlerini manuel olarak ekle, istediğin gibi düzenle.</div>
                        </div>
                        <div style="color: #f59e0b;">${icons.chevron || '>'}</div>
                    </div>
                </div>
            </div>

            <div style="margin: 16px; background: #fff; border-radius: 16px; padding: 24px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px;">
                    <div style="display: flex; align-items: center; gap: 16px;">
                        <h2 style="margin: 0; font-size: 18px; color: var(--text);">Menü Kategorilerin</h2>
                        <div style="position: relative;">
                            <input type="text" id="menuSearchInput" placeholder="Ürün ara..." oninput="debounceMenuSearch(event)" style="padding: 6px 12px 6px 32px; border-radius: 16px; border: 1px solid var(--line); font-size: 13px; width: 160px; outline: none;">
                            <span style="position: absolute; left: 10px; top: 7px; color: var(--muted); width: 14px; height: 14px;">${icons.search || '🔍'}</span>
                        </div>
                    </div>
                    <button class="outline-button" onclick="openMenuCategoryModal()" style="font-size: 13px; padding: 6px 12px;">+ Kategori Ekle</button>
                </div>
                
                <div id="menuCategoriesContainer" style="display: flex; gap: 16px; overflow-x: auto; padding-bottom: 8px; min-height: 120px;">
                    <div class="spinner"></div>
                </div>

                <div id="menuItemsContainer" style="margin-top: 24px; display: none;">
                    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; padding-bottom: 8px; border-bottom: 1px solid var(--line);">
                        <h3 id="activeCategoryTitle" style="margin: 0; font-size: 16px; color: var(--primary-dark);">Kategori Adı</h3>
                        <button onclick="toggleAllItems()" id="toggleAllItemsBtn" class="text-button" style="font-size: 13px; color: var(--primary);">Tümünü Gör →</button>
                    </div>
                    <div id="menuItemsList" style="display: flex; gap: 12px; overflow-x: auto; padding-bottom: 8px; transition: flex-wrap 0.3s;"></div>
                </div>
            </div>

            <div style="margin: 16px; margin-bottom: 40px; background: #fff; border-radius: 16px; padding: 24px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px;">
                    <h2 style="margin: 0; font-size: 16px; color: var(--text);">Son Eklenen Ürünler</h2>
                </div>
                <div id="menuRecentItemsContainer" style="display: flex; gap: 16px; overflow-x: auto; min-height: 80px;">
                    <div class="spinner"></div>
                </div>
            </div>
        </main>
        ${bottomNav('menu', 'business')}
    </div>`;

    await loadMenuCategories();
    await loadMenuRecentItems();
}

let menuSearchTimeout;
function debounceMenuSearch(e) {
    clearTimeout(menuSearchTimeout);
    const q = e.target.value.toLowerCase().trim();
    menuSearchTimeout = setTimeout(() => {
        if (!q) {
            document.getElementById('menuCategoriesContainer').style.display = 'flex';
            if(window.activeMenuCategory) {
                document.getElementById('menuItemsContainer').style.display = 'block';
            }
        } else {
            document.getElementById('menuCategoriesContainer').style.display = 'none';
            document.getElementById('menuItemsContainer').style.display = 'block';
            document.getElementById('activeCategoryTitle').innerText = 'Arama Sonuçları';
            document.getElementById('toggleAllItemsBtn').style.display = 'none';
            searchMenuLocally(q);
        }
    }, 300);
}

async function loadMenuCategories() {
    try {
        const res = await apiCall('/api/menu/categories');
        const data = await res.json();
        window.menuData.categories = data;
        renderMenuCategories();
    } catch(e) {
        showToast("Kategoriler yüklenirken hata oluştu", "error");
    }
}

function renderMenuCategories() {
    const container = document.getElementById('menuCategoriesContainer');
    if(!container) return;

    if(window.menuData.categories.length === 0) {
        container.innerHTML = `
            <div style="width: 100%; text-align: center; padding: 40px 20px;">
                <p style="margin:0; font-weight:500; color:var(--text);">Henüz kategori oluşturmadın.</p>
                <p style="margin:4px 0 16px 0; font-size:13px; color:var(--muted);">İlk kategorini oluşturarak menünü hazırlamaya başla.</p>
                <button class="primary-button" onclick="openMenuCategoryModal()">+ İlk Kategorini Oluştur</button>
            </div>
        `;
        return;
    }

    container.innerHTML = window.menuData.categories.map(c => `
        <div class="menu-category-card ${window.activeMenuCategory === c.id ? 'active' : ''}" onclick="selectMenuCategory(${c.id})" style="flex-shrink: 0; width: 240px; height: 120px; border-radius: 12px; overflow: hidden; position: relative; cursor: pointer; border: 2px solid ${window.activeMenuCategory === c.id ? 'var(--primary)' : 'transparent'}; box-sizing: border-box; transition: transform 0.2s, box-shadow 0.2s; background: #eee;">
            <img src="${c.imageUrl || '/assets/default-category.jpg'}" onerror="this.src='data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSIxMDAlIiBoZWlnaHQ9IjEwMCUiIGZpbGw9IiNlN2U1ZTQiPjxyZWN0IHdpZHRoPSIxMDAlIiBoZWlnaHQ9IjEwMCUiLz48L3N2Zz4='" style="width: 100%; height: 100%; object-fit: cover;">
            <div style="position: absolute; inset: 0; background: linear-gradient(to top, rgba(0,0,0,0.8) 0%, rgba(0,0,0,0) 60%);"></div>
            <div style="position: absolute; bottom: 12px; left: 12px; right: 12px; display: flex; justify-content: space-between; align-items: flex-end;">
                <div style="color: white; font-weight: 700; font-size: 16px; text-shadow: 0 1px 3px rgba(0,0,0,0.5);">${c.name}</div>
                <div style="color: rgba(255,255,255,0.9); font-size: 12px;">${c.itemCount} ürün ${icons.chevron || '>'}</div>
            </div>
            <button class="icon-button" onclick="event.stopPropagation(); openCategoryContextMenu(${c.id})" style="position: absolute; top: 8px; right: 8px; background: rgba(255,255,255,0.2); backdrop-filter: blur(4px); color: white; width: 28px; height: 28px;">⋮</button>
        </div>
    `).join('');

    if(!window.activeMenuCategory && window.menuData.categories.length > 0) {
        selectMenuCategory(window.menuData.categories[0].id);
    }
}

async function selectMenuCategory(id) {
    window.activeMenuCategory = id;
    renderMenuCategories();
    
    const cat = window.menuData.categories.find(c => c.id === id);
    if(cat) {
        document.getElementById('activeCategoryTitle').innerText = cat.name;
        document.getElementById('menuItemsContainer').style.display = 'block';
        document.getElementById('toggleAllItemsBtn').style.display = 'block';
        document.getElementById('menuItemsList').style.flexWrap = 'nowrap';
        document.getElementById('toggleAllItemsBtn').innerText = 'Tümünü Gör →';
        
        await loadMenuItems(id);
    }
}

async function loadMenuItems(categoryId) {
    document.getElementById('menuItemsList').innerHTML = '<div class="spinner"></div>';
    try {
        const res = await apiCall(`/api/menu/categories/${categoryId}/items`);
        const data = await res.json();
        window.menuData.items[categoryId] = data;
        renderMenuItems(categoryId);
    } catch(e) {
        document.getElementById('menuItemsList').innerHTML = '<p style="color:red; font-size:12px;">Yüklenemedi.</p>';
    }
}

function renderMenuItems(categoryId) {
    const list = document.getElementById('menuItemsList');
    if(!list) return;

    const items = window.menuData.items[categoryId] || [];
    if(items.length === 0) {
        list.innerHTML = `
            <div style="width: 100%; padding: 20px 0;">
                <p style="margin:0 0 12px 0; font-size:13px; color:var(--muted);">Bu kategoride henüz ürün yok.</p>
                <button class="outline-button" onclick="openMenuItemModal(null, ${categoryId})" style="font-size:12px; padding:6px 12px;">+ Ürün Ekle</button>
            </div>
        `;
        return;
    }

    list.innerHTML = items.map(item => createMenuItemHtml(item)).join('');
}

function searchMenuLocally(query) {
    let allItems = [];
    Object.values(window.menuData.items).forEach(arr => allItems.push(...arr));
    
    // Fallback: If not all items are loaded, we might need a global search API, but let's just search loaded for now, or just show empty if not loaded.
    const filtered = allItems.filter(i => i.name.toLowerCase().includes(query));
    document.getElementById('menuItemsList').style.flexWrap = 'wrap';
    if(filtered.length === 0) {
        document.getElementById('menuItemsList').innerHTML = '<p style="font-size:13px; color:var(--muted);">Sonuç bulunamadı.</p>';
    } else {
        document.getElementById('menuItemsList').innerHTML = filtered.map(i => createMenuItemHtml(i)).join('');
    }
}

function createMenuItemHtml(item) {
    return `
        <div class="menu-item-card" onclick="openMenuItemModal(${item.id})" style="flex-shrink: 0; display: flex; align-items: center; gap: 12px; width: 220px; background: #fff; border: 1px solid var(--line); border-radius: 12px; padding: 8px; cursor: pointer; transition: all 0.2s;">
            <div style="width: 48px; height: 48px; border-radius: 8px; overflow: hidden; background: #f3f4f6; flex-shrink: 0;">
                <img src="${item.imageUrl || '/assets/default-item.jpg'}" onerror="this.style.display='none'" style="width: 100%; height: 100%; object-fit: cover;">
            </div>
            <div style="flex: 1; min-width: 0;">
                <div style="font-weight: 600; font-size: 14px; color: var(--text); white-space: nowrap; overflow: hidden; text-overflow: ellipsis;">${item.name}</div>
                <div style="font-weight: 700; font-size: 14px; color: var(--primary); margin-top: 4px;">${item.price} ₺</div>
            </div>
        </div>
    `;
}

function toggleAllItems() {
    const list = document.getElementById('menuItemsList');
    const btn = document.getElementById('toggleAllItemsBtn');
    if (list.style.flexWrap === 'wrap') {
        list.style.flexWrap = 'nowrap';
        btn.innerText = 'Tümünü Gör →';
    } else {
        list.style.flexWrap = 'wrap';
        btn.innerText = 'Daha Az Göster';
    }
}

async function loadMenuRecentItems() {
    const container = document.getElementById('menuRecentItemsContainer');
    try {
        const res = await apiCall('/api/menu/items/recent');
        const data = await res.json();
        window.menuData.recentItems = data;
        
        if(data.length === 0) {
            container.innerHTML = '<p style="font-size:13px; color:var(--muted);">Henüz ürün eklenmedi.</p>';
            return;
        }
        
        container.innerHTML = data.map(i => createMenuItemHtml(i)).join('');
    } catch(e) {
        container.innerHTML = '<p style="color:red; font-size:12px;">Yüklenemedi.</p>';
    }
}

// Modals
window.openMenuModal = function(type) {
    let title, content;
    if(type === 'pdf') {
        title = "PDF Menü Yükle";
        content = `
            <div style="border: 2px dashed var(--line); border-radius: 12px; padding: 32px 16px; text-align: center; margin-bottom: 16px;">
                <div style="font-size:32px; margin-bottom:8px;">📄</div>
                <p style="margin:0 0 8px 0; font-size:14px; color:var(--text);">Sürükle bırak veya <b>Dosya Seç</b></p>
                <p style="margin:0; font-size:12px; color:var(--muted);">Sadece PDF (Maks 10 MB)</p>
                <input type="file" id="menuPdfFile" accept="application/pdf" style="display:none;" onchange="document.getElementById('pdfFileName').innerText = this.files[0] ? this.files[0].name : ''">
                <button type="button" class="outline-button" style="margin-top:16px;" onclick="document.getElementById('menuPdfFile').click()">Dosya Seç</button>
                <div id="pdfFileName" style="margin-top:12px; font-size:13px; font-weight:600; color:var(--primary);"></div>
            </div>
        `;
    } else if (type === 'link') {
        title = "Menü Linki Ekle";
        content = `
            <div class="form-group" style="margin-bottom:16px;">
                <label>Web Sitesi veya Menü Linki</label>
                <input type="url" id="menuLinkUrl" placeholder="https://..." class="form-input">
            </div>
        `;
    } else if (type === 'photo') {
        title = "Menü Fotoğrafı Yükle";
        content = `
            <div style="border: 2px dashed var(--line); border-radius: 12px; padding: 32px 16px; text-align: center; margin-bottom: 16px;">
                <div style="font-size:32px; margin-bottom:8px;">📸</div>
                <p style="margin:0 0 8px 0; font-size:14px; color:var(--text);">Sürükle bırak veya <b>Dosya Seç</b></p>
                <p style="margin:0; font-size:12px; color:var(--muted);">JPG, PNG, WEBP (Birden fazla seçilebilir)</p>
                <input type="file" id="menuPhotoFiles" accept="image/jpeg, image/png, image/webp" multiple style="display:none;" onchange="document.getElementById('photoFilesCount').innerText = this.files.length + ' dosya seçildi'">
                <button type="button" class="outline-button" style="margin-top:16px;" onclick="document.getElementById('menuPhotoFiles').click()">Dosya Seç</button>
                <div id="photoFilesCount" style="margin-top:12px; font-size:13px; font-weight:600; color:var(--primary);"></div>
            </div>
        `;
    }

    const modalId = `menuSourceModal_${Date.now()}`;
    const modalHtml = `
        <div id="${modalId}" class="modal-overlay" style="display:flex;">
            <div class="modal-content" style="max-width: 400px;">
                <h3 style="margin-top:0;">${title}</h3>
                ${content}
                <div style="display:flex; justify-content:flex-end; gap:8px; margin-top:24px;">
                    <button class="text-button" onclick="document.getElementById('${modalId}').remove()">İptal</button>
                    <button class="primary-button" onclick="submitMenuSource('${type}', '${modalId}')">Yükle</button>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', modalHtml);
}

window.submitMenuSource = async function(type, modalId) {
    try {
        if(type === 'pdf') {
            const file = document.getElementById('menuPdfFile').files[0];
            if(!file) return showToast('Lütfen bir PDF dosyası seçin.', 'error');
            const fd = new FormData(); fd.append('file', file);
            await apiCall('/api/menu/upload-pdf', { method: 'POST', body: fd }, false);
            showToast('Menü dosyan başarıyla yüklendi.', 'success');
        } else if (type === 'link') {
            const url = document.getElementById('menuLinkUrl').value;
            if(!url) return showToast('Lütfen link girin.', 'error');
            await apiCall('/api/menu/import-link', { method: 'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({url}) });
            showToast('Menü linkin başarıyla kaydedildi.', 'success');
        } else if (type === 'photo') {
            const files = document.getElementById('menuPhotoFiles').files;
            if(files.length === 0) return showToast('Lütfen fotoğraf seçin.', 'error');
            const fd = new FormData();
            for(let i=0; i<files.length; i++) fd.append('files', files[i]);
            await apiCall('/api/menu/upload-images', { method: 'POST', body: fd }, false);
            showToast('Menü fotoğrafların başarıyla yüklendi.', 'success');
        }
        document.getElementById(modalId).remove();
    } catch(e) {
        showToast('Bir hata oluştu.', 'error');
    }
}

window.openMenuCategoryModal = function(categoryId = null) {
    const cat = categoryId ? window.menuData.categories.find(c => c.id === categoryId) : null;
    const modalId = `categoryModal_${Date.now()}`;
    const modalHtml = `
        <div id="${modalId}" class="modal-overlay" style="display:flex;">
            <div class="modal-content" style="max-width: 400px;">
                <h3 style="margin-top:0;">${cat ? 'Kategori Düzenle' : 'Yeni Kategori Ekle'}</h3>
                <div class="form-group" style="margin-bottom:12px;">
                    <label>Kategori Adı *</label>
                    <input type="text" id="catName" class="form-input" value="${cat ? cat.name : ''}">
                </div>
                <div class="form-group" style="margin-bottom:16px;">
                    <label>Kategori Fotoğrafı (Opsiyonel)</label>
                    <input type="file" id="catImage" class="form-input" accept="image/*">
                </div>
                <div style="display:flex; justify-content:flex-end; gap:8px; margin-top:24px;">
                    <button class="text-button" onclick="document.getElementById('${modalId}').remove()">İptal</button>
                    <button class="primary-button" onclick="saveMenuCategory(${categoryId || 'null'}, '${modalId}')">Kategoriyi Kaydet</button>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', modalHtml);
}

window.saveMenuCategory = async function(id, modalId) {
    const name = document.getElementById('catName').value;
    if(!name) return showToast('Kategori adı zorunludur.', 'error');
    
    const file = document.getElementById('catImage').files[0];
    const fd = new FormData();
    fd.append('name', name);
    if(file) fd.append('image', file);

    try {
        const url = id ? `/api/menu/categories/${id}` : '/api/menu/categories';
        const method = id ? 'PUT' : 'POST';
        const res = await apiCall(url, { method, body: fd }, false);
        if(!res.ok) throw new Error();
        showToast(id ? 'Kategori güncellendi.' : 'Kategori başarıyla oluşturuldu.', 'success');
        document.getElementById(modalId).remove();
        loadMenuCategories();
    } catch(e) {
        showToast('Bir hata oluştu.', 'error');
    }
}

window.openCategoryContextMenu = function(categoryId) {
    if(confirm('Kategoriyi silmek istediğine emin misin? (İçindeki ürünlerle birlikte silinmeyebilir)')) {
        apiCall(`/api/menu/categories/${categoryId}`, { method: 'DELETE' })
        .then(res => res.json())
        .then(data => {
            if(data.message.includes('ürün bulunuyor')) {
                alert(data.message);
            } else {
                showToast(data.message, 'success');
                if(window.activeMenuCategory === categoryId) window.activeMenuCategory = null;
                loadMenuCategories();
            }
        })
        .catch(() => showToast('Bir hata oluştu.', 'error'));
    }
}

window.openMenuItemModal = function(itemId = null, prefillCategoryId = null) {
    if(window.menuData.categories.length === 0) {
        return showToast('Önce bir kategori oluşturmalısın.', 'error');
    }

    let item = null;
    if (itemId) {
        // Find item in loaded arrays
        Object.values(window.menuData.items).forEach(arr => {
            const found = arr.find(i => i.id === itemId);
            if (found) item = found;
        });
        if(!item) item = window.menuData.recentItems.find(i => i.id === itemId);
    }

    const catId = item ? item.categoryId : (prefillCategoryId || window.activeMenuCategory || window.menuData.categories[0].id);

    const catOptions = window.menuData.categories.map(c => `<option value="${c.id}" ${c.id === catId ? 'selected' : ''}>${c.name}</option>`).join('');

    const modalId = `itemModal_${Date.now()}`;
    const modalHtml = `
        <div id="${modalId}" class="modal-overlay" style="display:flex;">
            <div class="modal-content" style="max-width: 400px; width:100%;">
                <h3 style="margin-top:0;">${item ? 'Ürün Düzenle' : 'Yeni Ürün Ekle'}</h3>
                <div class="form-group" style="margin-bottom:12px;">
                    <label>Ürün Adı *</label>
                    <input type="text" id="itemName" class="form-input" value="${item ? item.name : ''}">
                </div>
                <div class="form-group" style="margin-bottom:12px;">
                    <label>Kategori *</label>
                    <select id="itemCatId" class="form-input">
                        ${catOptions}
                    </select>
                </div>
                <div class="form-group" style="margin-bottom:12px;">
                    <label>Fiyat (₺) *</label>
                    <input type="number" id="itemPrice" class="form-input" step="0.01" min="0" value="${item ? item.price : ''}">
                </div>
                <div class="form-group" style="margin-bottom:12px;">
                    <label>Ürün Fotoğrafı</label>
                    <input type="file" id="itemImage" class="form-input" accept="image/*">
                </div>
                <div class="form-group" style="margin-bottom:16px;">
                    <label>Açıklama (Opsiyonel)</label>
                    <textarea id="itemDesc" class="form-input" rows="2">${item ? (item.description || '') : ''}</textarea>
                </div>
                <div class="form-group" style="margin-bottom:16px;">
                    <label style="display:flex; align-items:center; gap:8px;">
                        <input type="checkbox" id="itemActive" ${item ? (item.isActive ? 'checked' : '') : 'checked'}> Aktif
                    </label>
                </div>
                <div style="display:flex; justify-content:space-between; margin-top:24px;">
                    ${item ? `<button class="text-button" style="color:red;" onclick="deleteMenuItem(${item.id}, '${modalId}')">Sil</button>` : '<div></div>'}
                    <div style="display:flex; gap:8px;">
                        <button class="text-button" onclick="document.getElementById('${modalId}').remove()">İptal</button>
                        <button class="primary-button" onclick="saveMenuItem(${itemId || 'null'}, '${modalId}')">${item ? 'Değişiklikleri Kaydet' : 'Ürünü Kaydet'}</button>
                    </div>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', modalHtml);
}

window.saveMenuItem = async function(id, modalId) {
    const name = document.getElementById('itemName').value;
    const catId = document.getElementById('itemCatId').value;
    const price = document.getElementById('itemPrice').value;
    const desc = document.getElementById('itemDesc').value;
    const isActive = document.getElementById('itemActive').checked;
    
    if(!name || !price) return showToast('Lütfen zorunlu alanları doldurun.', 'error');
    if(price <= 0) return showToast('Fiyat 0 veya daha az olamaz.', 'error');

    const file = document.getElementById('itemImage').files[0];
    const fd = new FormData();
    fd.append('name', name);
    fd.append('categoryId', catId);
    fd.append('price', price);
    if(desc) fd.append('description', desc);
    fd.append('isActive', isActive);
    if(file) fd.append('image', file);

    try {
        const url = id ? `/api/menu/items/${id}` : '/api/menu/items';
        const method = id ? 'PUT' : 'POST';
        const res = await apiCall(url, { method, body: fd }, false);
        if(!res.ok) {
            const err = await res.json();
            throw new Error(err.message || 'Hata');
        }
        showToast(id ? 'Ürün güncellendi.' : 'Ürün başarıyla eklendi.', 'success');
        document.getElementById(modalId).remove();
        
        // Reload category items
        if(window.activeMenuCategory == catId) {
            await loadMenuItems(catId);
        }
        loadMenuCategories(); // to update counts
        loadMenuRecentItems();
    } catch(e) {
        showToast(e.message || 'Bir hata oluştu.', 'error');
    }
}

window.deleteMenuItem = async function(id, modalId) {
    if(confirm('Bu ürünü silmek istediğine emin misin?\nBu işlem geri alınamaz.')) {
        try {
            await apiCall(`/api/menu/items/${id}`, { method: 'DELETE' });
            showToast('Ürün silindi.', 'success');
            document.getElementById(modalId).remove();
            
            if(window.activeMenuCategory) {
                await loadMenuItems(window.activeMenuCategory);
            }
            loadMenuCategories(); // to update counts
            loadMenuRecentItems();
        } catch(e) {
            showToast('Bir hata oluştu.', 'error');
        }
    }
}
