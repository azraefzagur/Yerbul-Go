import re

appjs_path = r"c:\Users\Azra\YerBulGo\Yerbul.Web\wwwroot\js\app.js"
with open(appjs_path, "r", encoding="utf-8") as f:
    content = f.read()

# Replace fetchAndRenderSavedCampaigns
old_func = '''window.fetchAndRenderSavedCampaigns = async function(page = 1) {
    const container = document.getElementById('profile-saved-campaigns');
    console.log("profile container found:", !!container);
    if(!container) return;
    
    container.innerHTML = <div class="spinner"></div><p style="margin-top:8px;">Yükleniyor...</p>;
    try {
        const res = await fetch('/api/auth/me/favorites/campaigns', { cache: 'no-store', credentials: 'same-origin' });
        if(!res.ok) throw new Error("API hatası");
        const data = await res.json();
        
        window.savedCampaigns = new Set(data.map(c => Number(c.id)));
        console.log("fetchAndRenderSavedCampaigns loaded", data.length);
        
        if (data.length === 0) {
            container.innerHTML = <div style="background: #fff; padding: 24px; border-radius: 12px; border: 1px solid var(--line); text-align: center; color: var(--muted); font-size: 14px;">Henüz kaydedilmiş kampanya yok.</div>;
            return;
        }
        
        const limit = 3;
        const totalPages = Math.ceil(data.length / limit);
        const start = (page - 1) * limit;
        const pageData = data.slice(start, start + limit);
        
        let html = <div style="display:flex; flex-direction:column; gap:16px;">;
        html += pageData.map(c => renderCampaignCard(c)).join("");
        html += </div>;
        
        if (totalPages > 1) {
            html += <div style="display: flex; justify-content: center; gap: 8px; margin-top: 24px;">;
            for (let i = 1; i <= totalPages; i++) {
                const isActive = (i === page);
                html += <button onclick="window.fetchAndRenderSavedCampaigns()" 
style="width: 32px; height: 32px; border-radius: 16px; border: 1px solid ; background: ; color: ; font-weight: 600; cursor: pointer; transition: all 0.2s; "></button>;
            }
            html += </div>;
        }
        
        html += <script>
            document.querySelectorAll('#profile-saved-campaigns .save-campaign-btn').forEach(btn => {
                const old = btn.onclick;
                btn.onclick = null;
                btn.addEventListener('click', (e) => {
                    e.stopPropagation();
                    e.preventDefault();
                    window.removeSavedCampaignFromProfile(btn.dataset.saveCampaignId, );
                });
            });
        </script>;
        
        container.innerHTML = html;
        
        document.querySelectorAll('#profile-saved-campaigns [data-campaign-id]').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.campaignId;
                const campaign = data.find(c => c.id == id);
                if (campaign) showCampaignDetail(campaign);
            });
        });
        
    } catch(e) {
        container.innerHTML = <div style="color:var(--red);">Bir hata oluştu</div>;
    }
};

window.removeSavedCampaignFromProfile = async function(id, page) {
    try {
        const res = await fetch(/api/auth/me/favorites/campaigns/, { method: 'DELETE', credentials: 'same-origin' });
        if(res.ok) {
            window.savedCampaigns.delete(Number(id));
            window.fetchAndRenderSavedCampaigns(page);
        }
    } catch(e) { console.error(e); }
};'''

new_func = '''window.fetchAndRenderSavedCampaigns = async function() {
    const container = document.getElementById('profile-saved-campaigns');
    console.log("profile container found:", !!container);
    if(!container) return;
    
    container.innerHTML = <div class="spinner"></div><p style="margin-top:8px;">Yükleniyor...</p>;
    try {
        const res = await fetch('/api/auth/me/favorites/campaigns', { cache: 'no-store', credentials: 'same-origin' });
        if(!res.ok) throw new Error("API hatası");
        const data = await res.json();
        
        window.savedCampaigns = new Set(data.map(c => Number(c.id)));
        console.log("fetchAndRenderSavedCampaigns loaded", data.length);
        
        if (data.length === 0) {
            container.innerHTML = <div style="background: #fff; padding: 24px; border-radius: 12px; border: 1px solid var(--line); text-align: center; color: var(--muted); font-size: 14px;">Henüz kaydedilmiş kampanya yok.</div>;
            return;
        }
        
        let html = 
        <style>
            .saved-campaigns-track {
                display: flex;
                gap: 16px;
                overflow-x: auto;
                scroll-snap-type: x mandatory;
                padding-bottom: 8px;
                scrollbar-width: none;
                -webkit-overflow-scrolling: touch;
            }
            .saved-campaigns-track::-webkit-scrollbar {
                display: none;
            }
            .saved-campaign-card {
                flex: 0 0 calc(85% - 8px);
                scroll-snap-align: start;
            }
            @media (min-width: 768px) {
                .saved-campaign-card {
                    flex: 0 0 calc(50% - 8px);
                }
            }
        </style>
        <div style="position: relative;">
            <div class="saved-campaigns-track" id="saved-campaigns-track">
        ;
        
        html += data.map(c => <div class="saved-campaign-card"></div>).join("");
        html += 
            </div>
            <!-- Navigation Buttons -->
            <button onclick="document.getElementById('saved-campaigns-track').scrollBy({left: -300, behavior: 'smooth'})" style="position: absolute; left: -16px; top: 50%; transform: translateY(-50%); width: 36px; height: 36px; border-radius: 50%; background: #fff; border: 1px solid var(--line); box-shadow: 0 4px 12px rgba(0,0,0,0.1); display: grid; place-items: center; cursor: pointer; z-index: 10;">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M15 18l-6-6 6-6"/></svg>
            </button>
            <button onclick="document.getElementById('saved-campaigns-track').scrollBy({left: 300, behavior: 'smooth'})" style="position: absolute; right: -16px; top: 50%; transform: translateY(-50%); width: 36px; height: 36px; border-radius: 50%; background: #fff; border: 1px solid var(--line); box-shadow: 0 4px 12px rgba(0,0,0,0.1); display: grid; place-items: center; cursor: pointer; z-index: 10;">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M9 18l6-6-6-6"/></svg>
            </button>
        </div>;
        
        html += <script>
            document.querySelectorAll('#profile-saved-campaigns .save-campaign-btn').forEach(btn => {
                const old = btn.onclick;
                btn.onclick = null;
                btn.addEventListener('click', (e) => {
                    e.stopPropagation();
                    e.preventDefault();
                    window.removeSavedCampaignFromProfile(btn.dataset.saveCampaignId);
                });
            });
        </script>;
        
        container.innerHTML = html;
        
        document.querySelectorAll('#profile-saved-campaigns [data-campaign-id]').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.campaignId;
                const campaign = data.find(c => c.id == id);
                if (campaign) showCampaignDetail(campaign);
            });
        });
        
    } catch(e) {
        container.innerHTML = <div style="color:var(--red);">Bir hata oluştu</div>;
    }
};

window.removeSavedCampaignFromProfile = async function(id) {
    try {
        const res = await fetch(/api/auth/me/favorites/campaigns/, { method: 'DELETE', credentials: 'same-origin' });
        if(res.ok) {
            window.savedCampaigns.delete(Number(id));
            window.fetchAndRenderSavedCampaigns();
        }
    } catch(e) { console.error(e); }
};'''

if old_func in content:
    content = content.replace(old_func, new_func)
    with open(appjs_path, "w", encoding="utf-8") as f:
        f.write(content)
    print("Success")
else:
    print("Old function not found, attempting regex...")
    
