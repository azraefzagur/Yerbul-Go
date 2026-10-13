const fs = require('fs');
const file = 'c:/Users/Azra/YerBulGo/Yerbul.Web/wwwroot/js/app.js';
let content = fs.readFileSync(file, 'utf8');

const replacement1 = \
async function renderBusinessProfile() {
    window.activeBusinessProfileSection = window.activeBusinessProfileSection || 'bp-sec-info';
    
    app.innerHTML = \\\<div class="app-shell">
        \
        <main class="content-page" style="padding-bottom: 100px; background: #E8EDF3; min-height: 100vh;">
            <div class="content-wrap" style="max-width: 1320px; width: calc(100% - 48px); margin: 28px auto; display: flex; gap: 32px; align-items: flex-start;">
                
                <!-- Sidebar -->
                <div class="profile-sidebar" id="bp-sidebar" style="width: 260px; flex-shrink: 0; position: sticky; top: 100px;">
                    <div class="profile-card" style="padding: 24px 20px; text-align: center; margin-bottom: 16px;">
                        <div id="bp-sidebar-logo-container" style="width: 80px; height: 80px; background: var(--soft); color: var(--blue); border-radius: 16px; display: flex; align-items: center; justify-content: center; font-size: 32px; margin: 0 auto 16px auto;">
                            \
                        </div>
                        <h3 id="bp-sidebar-name" style="margin: 0 0 4px 0; font-size: 18px; color: var(--text);">Yükleniyor...</h3>
                        <span style="font-size: 13px; color: var(--primary); font-weight: 500;">Ýþletme Hesabý</span>
                    </div>
                    <nav class="profile-menu">
                        <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-info" onclick="bpToggleSection('bp-sec-info')">Ýþletme Bilgileri</a>
                        <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-address" onclick="bpToggleSection('bp-sec-address')">Adres & Konum</a>
                        <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-auth" onclick="bpToggleSection('bp-sec-auth')">Yetkili / Hesap Bilgileri</a>
                        
                        <div class="profile-menu-group" id="bp-settings-group">
                            <a href="javascript:void(0)" class="profile-menu-item" onclick="bpToggleSettingsGroup()">
                                Ýþletme Ayarlarý
                                <svg class="profile-menu-chevron" id="bp-settings-chevron" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" style="width:16px; height:16px; margin-left:auto; transition: transform 0.2s;"><path d="M6 9l6 6 6-6"/></svg>
                            </a>
                            <div class="profile-submenu" id="bp-settings-submenu" style="display: none; padding-left: 16px;">
                                <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-tax" onclick="bpToggleSection('bp-sec-tax')">Vergi Bilgileri</a>
                                <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-logo" onclick="bpToggleSection('bp-sec-logo')">Ýþletme Logosu</a>
                                <a href="javascript:void(0)" class="profile-menu-item" id="bp-menu-hours" onclick="bpToggleSection('bp-sec-hours')">Çalýþma Saatleri</a>
                            </div>
                        </div>
                    </nav>
                </div>
                
                <!-- Right Content Area -->
                <div style="flex: 1; min-width: 0;" id="bp-main-content">
                    <div id="bp-loading" style="text-align:center; padding: 40px; color: var(--muted);">Yükleniyor...</div>
                    
                    <div id="bp-content" style="display: none;">
                        
                        <!-- Ýþletme Bilgileri -->
                        <div id="bp-sec-info" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Ýþletme Bilgileri</h2>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Ýþletme Adý / Ticari Unvan</label>
                                <input type="text" id="bp-name" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Kategori</label>
                                <select id="bp-category" class="input-field" style="width:100%;"><option value="">Yükleniyor...</option></select>
                            </div>
                            <div class="field" style="margin-bottom:0;">
                                <label>Ýþletme Telefonu</label>
                                <input type="tel" id="bp-phone" class="input-field" style="width:100%;" />
                            </div>
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                        <!-- Adres & Konum -->
                        <div id="bp-sec-address" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Adres & Konum</h2>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Ýl</label>
                                <select id="bp-city" class="input-field" style="width:100%;" onchange="bpLoadDistricts()"></select>
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Ýlçe</label>
                                <select id="bp-district" class="input-field" style="width:100%;" onchange="bpLoadNeighborhoods()"></select>
                            </div>
                            <div class="field" style="margin-bottom:12px; position:relative;">
                                <label>Mahalle</label>
                                <input type="text" id="bp-neighborhood-search" class="input-field" style="width:100%;" placeholder="Ara veya seç..." autocomplete="off" onfocus="document.getElementById('bp-neighborhood-dropdown').style.display='block'" oninput="bpFilterNeighborhoods(this.value)" />
                                <input type="hidden" id="bp-neighborhood-id" />
                                <div id="bp-neighborhood-dropdown" style="display:none; position:absolute; top:100%; left:0; right:0; max-height:200px; overflow-y:auto; background:#fff; border:1px solid #ddd; border-radius: 8px; z-index:100; box-shadow: 0 4px 12px rgba(0,0,0,0.1);"></div>
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Açýk Adres</label>
                                <textarea id="bp-address" class="input-field" style="width:100%; min-height: 60px; resize: vertical;"></textarea>
                            </div>
                            <div style="margin-bottom: 8px; display:flex; justify-content:space-between; align-items:center;">
                                <label style="font-weight:600; font-size:13px;">Haritada Doðrula</label>
                                <button class="outline-button" onclick="bpUseMyLocation()" style="padding: 4px 12px; font-size: 12px;">\ Konumumu Kullan</button>
                            </div>
                            <div id="bp-map" style="width:100%; height: 200px; border-radius: 8px; border: 1px solid #DCE3EA; background: #eee;"></div>
                            <input type="hidden" id="bp-lat" />
                            <input type="hidden" id="bp-lng" />
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                        <!-- Yetkili / Hesap Bilgileri -->
                        <div id="bp-sec-auth" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Yetkili / Hesap Bilgileri</h2>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Yetkili Kiþi Ad Soyad</label>
                                <input type="text" id="bp-fullname" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Yetkili Telefonu</label>
                                <input type="tel" id="bp-profile-phone" class="input-field" style="width:100%;" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>TC Kimlik No</label>
                                <input type="text" id="bp-tc" class="input-field" style="width:100%;" placeholder="Maskelenmiþ gösterilir" />
                            </div>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Ýþletme Türü</label>
                                <select id="bp-bustype" class="input-field" style="width:100%;">
                                    <option value="">Seçiniz</option>
                                    <option value="sole">Þahýs Þirketi</option>
                                    <option value="corp">Limited veya Anonim Þirketi</option>
                                </select>
                            </div>
                            <hr style="border:0; border-top: 1px solid #E8EDF3; margin: 16px 0;" />
                            <div class="field" style="margin-bottom:12px;">
                                <label>E-posta (Hesap)</label>
                                <div style="display:flex; gap: 8px;">
                                    <input type="email" id="bp-email" class="input-field" style="flex:1;" readonly />
                                    <button class="outline-button" onclick="bpEditEmail()" style="padding: 0 12px; font-size: 13px;">Deðiþtir</button>
                                </div>
                            </div>
                            <button class="outline-button" onclick="bpEditPassword()" style="width:100%; font-size: 13px;">Þifre Deðiþtir</button>
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                        <!-- Vergi Bilgileri -->
                        <div id="bp-sec-tax" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Vergi Bilgileri</h2>
                            <div class="field" style="margin-bottom:12px;">
                                <label>Vergi Dairesi Ýli</label>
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
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                        <!-- Ýþletme Logosu -->
                        <div id="bp-sec-logo" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Ýþletme Logosu</h2>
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
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                        <!-- Çalýþma Saatleri -->
                        <div id="bp-sec-hours" class="profile-card" style="display: none;">
                            <h2 style="font-size: 20px; font-weight: 600; margin-bottom: 24px; color: var(--text);">Çalýþma Saatleri</h2>
                            <div style="display:flex; gap:16px;">
                                <div class="field" style="flex:1;">
                                    <label>Açýlýþ</label>
                                    <input type="time" id="bp-open" class="input-field" style="width:100%;" />
                                </div>
                                <div class="field" style="flex:1;">
                                    <label>Kapanýþ</label>
                                    <input type="time" id="bp-close" class="input-field" style="width:100%;" />
                                </div>
                            </div>
                            <div style="text-align: right; margin-top: 24px;">
                                <button class="primary-button" onclick="bpSaveAll(this)">Deðiþiklikleri Kaydet</button>
                            </div>
                        </div>
                        
                    </div>
                </div>
                
            </div>
        </main>
        \
    </div>\\\;
    
    await bpLoadInitialData();
}

let bpMap = null;
let bpMarker = null;
let bpNeighborhoodsCache = [];
let bpLogoChanged = false;

function bpToggleSection(sectionId) {
    window.activeBusinessProfileSection = sectionId;
    
    // Hide all sections
    ['bp-sec-info', 'bp-sec-address', 'bp-sec-auth', 'bp-sec-tax', 'bp-sec-logo', 'bp-sec-hours'].forEach(id => {
        const sec = document.getElementById(id);
        if(sec) sec.style.display = 'none';
        
        // Remove active class from menu items
        const menuId = id.replace('sec', 'menu');
        const menuEl = document.getElementById(menuId);
        if(menuEl) menuEl.classList.remove('active');
    });
    
    // Show active section
    const activeSec = document.getElementById(sectionId);
    if(activeSec) activeSec.style.display = 'block';
    
    const activeMenu = document.getElementById(sectionId.replace('sec', 'menu'));
    if(activeMenu) activeMenu.classList.add('active');
    
    // Handle settings submenu expansion
    const isSub = ['bp-sec-tax', 'bp-sec-logo', 'bp-sec-hours'].includes(sectionId);
    const submenu = document.getElementById('bp-settings-submenu');
    const chevron = document.getElementById('bp-settings-chevron');
    
    if (isSub && submenu && chevron) {
        submenu.style.display = 'block';
        chevron.style.transform = 'rotate(180deg)';
    }
    
    if (sectionId === 'bp-sec-address') {
        requestAnimationFrame(() => {
            if (window._bpMapInitialized && bpMap) {
                bpMap.resize();
            } else if (!window._bpMapInitialized) {
                bpInitMap(window._bpInitLat, window._bpInitLng);
            }
        });
    }
}

function bpToggleSettingsGroup() {
    const submenu = document.getElementById('bp-settings-submenu');
    const chevron = document.getElementById('bp-settings-chevron');
    if (!submenu || !chevron) return;
    
    if (submenu.style.display === 'none') {
        submenu.style.display = 'block';
        chevron.style.transform = 'rotate(180deg)';
    } else {
        submenu.style.display = 'none';
        chevron.style.transform = 'rotate(0deg)';
    }
}\;

const regex1 = /async function renderBusinessProfile\(\)[\s\S]*?function bpHandleLogoSelect/m;
content = content.replace(regex1, replacement1 + '\nfunction bpHandleLogoSelect');

fs.writeFileSync(file, content, 'utf8');
