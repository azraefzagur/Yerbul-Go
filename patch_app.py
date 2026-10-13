import re

appjs_path = r"c:\Users\Azra\YerBulGo\Yerbul.Web\wwwroot\js\app.js"
with open(appjs_path, "r", encoding="utf-8") as f:
    content = f.read()

# 1. Update DOMContentLoaded
old_dom = 'document.addEventListener("DOMContentLoaded", route);'
new_dom = '''window.savedCampaigns = new Set();

async function loadSavedCampaigns() {
    if (!isAuthenticated()) return;
    try {
        const res = await fetch('/api/auth/me/favorites/campaigns', { cache: 'no-store', credentials: 'same-origin' });
        if (res.ok) {
            const data = await res.json();
            window.savedCampaigns = new Set(data.map(c => Number(c.id)));
            console.log("Loaded saved campaigns:", data.length);
        }
    } catch(e) { console.error(e); }
}

document.addEventListener("DOMContentLoaded", async () => {
    await loadSavedCampaigns();
    route();

    document.addEventListener("click", (e) => {
        const saveBtn = e.target.closest('.save-campaign-btn');
        if (saveBtn) {
            e.stopPropagation(); e.preventDefault();
            const cid = parseInt(saveBtn.dataset.saveCampaignId);
            if (!isNaN(cid)) window.toggleSaveCampaign(cid, saveBtn);
        }
    });
});
'''
content = content.replace(old_dom, new_dom)

# 2. Add saveBtnHtml to renderCampaignCard
old_render = '''    const badgeBg = isExpired ? 'var(--muted)' : 'var(--orange)';
    
    return `'''

new_render = '''    const badgeBg = isExpired ? 'var(--muted)' : 'var(--orange)';
    
    window.savedCampaigns = window.savedCampaigns || new Set();
    const isSaved = window.savedCampaigns.has(Number(campaign.id));
    const saveBtnHtml = isExpired ? '' : `
        <button class="save-campaign-btn ${isSaved ? 'saved' : ''}" 
                data-save-campaign-id="${campaign.id}"
                style="display: flex; align-items: center; gap: 6px; padding: 8px 12px; border: 1px solid var(--line); border-radius: 8px; background: ${isSaved ? '#fdf2f8' : '#fff'}; color: ${isSaved ? '#db2777' : 'var(--text)'}; font-size: 13px; font-weight: 600; cursor: pointer; transition: all 0.2s; position: relative; z-index: 2;">
            <svg style="width:16px; height:16px; pointer-events:none;" fill="${isSaved ? 'currentColor' : 'none'}" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4.318 6.318a4.5 4.5 0 000 6.364L12 20.364l7.682-7.682a4.5 4.5 0 00-6.364-6.364L12 7.636l-1.318-1.318a4.5 4.5 0 00-6.364 0z"></path>
            </svg>
            <span class="save-text" style="pointer-events:none;">${isSaved ? 'Kaydedildi' : 'Kaydet'}</span>
        </button>
    `;
    
    return `'''
content = content.replace(old_render, new_render)

# 3. Add to footer of campaign card
old_footer = '''                <button class="primary-button" data-campaign-id="${campaign.id}" style="padding: 8px 16px; font-size: 14px;" ${isExpired ? 'disabled' : ''}>Detayları Gör</button>
            </div>'''
new_footer = '''                <div style="display: flex; gap: 8px;">
                    ${saveBtnHtml}
                    <button class="primary-button" data-campaign-id="${campaign.id}" style="padding: 8px 16px; font-size: 14px;" ${isExpired ? 'disabled' : ''}>Detayları Gör</button>
                </div>
            </div>'''
content = content.replace(old_footer, new_footer)

# 4. Add window.toggleSaveCampaign and heartExplosion below DOMContentLoaded
old_dom_rep = '});\n\n\n\n\n\n// ==========================================\n// CATEGORIES MODULE'
new_dom_rep = '''});

window.toggleSaveCampaign = async function(campaignId, btnEl) {
    if (!isAuthenticated()) return window.location.href = "/auth";
    const isSaved = window.savedCampaigns.has(Number(campaignId));
    try {
        let res;
        if (isSaved) {
            res = await fetch(`/api/auth/me/favorites/campaigns/${campaignId}`, { method: 'DELETE', credentials: 'same-origin' });
        } else {
            res = await fetch(`/api/auth/me/favorites/campaigns`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ campaignId: campaignId }),
                credentials: 'same-origin'
            });
        }
        
        if (res.ok) {
            if (isSaved) {
                window.savedCampaigns.delete(Number(campaignId));
                btnEl.classList.remove("saved");
                btnEl.style.background = "#fff";
                btnEl.style.color = "var(--text)";
                btnEl.querySelector("svg").setAttribute("fill", "none");
                btnEl.querySelector(".save-text").innerText = "Kaydet";
            } else {
                window.savedCampaigns.add(Number(campaignId));
                btnEl.classList.add("saved");
                btnEl.style.background = "#fdf2f8";
                btnEl.style.color = "#db2777";
                btnEl.querySelector("svg").setAttribute("fill", "currentColor");
                btnEl.querySelector(".save-text").innerText = "Kaydedildi";
                heartExplosion(btnEl);
            }
        }
    } catch (e) { console.error(e); }
};

window.heartExplosion = function(btnEl) {
    const rect = btnEl.getBoundingClientRect();
    const btnX = rect.left + window.scrollX + rect.width / 2;
    const btnY = rect.top + window.scrollY + rect.height / 2;
    
    for (let i = 0; i < 5; i++) {
        const heart = document.createElement("div");
        heart.innerHTML = "💖";
        heart.className = "floating-heart";
        heart.style.left = btnX + "px";
        heart.style.top = btnY + "px";
        
        const tx = (Math.random() - 0.5) * 60;
        const ty = -30 - Math.random() * 40;
        
        heart.style.setProperty('--tx', tx + 'px');
        heart.style.setProperty('--ty', ty + 'px');
        
        document.body.appendChild(heart);
        setTimeout(() => heart.remove(), 1000);
    }
};

// ==========================================
// CATEGORIES MODULE'''
content = content.replace(old_dom_rep, new_dom_rep)

# 5. Inject profile-saved-campaigns into renderProfile
old_prof = '''                <h1 style="margin-bottom: 16px; font-size: 20px; color: var(--primary-dark);">Tercihlerim</h1>'''
new_prof = '''                <h1 style="margin-bottom: 16px; font-size: 20px; color: var(--primary-dark);">Kaydedilen Kampanyalar</h1>
                <div id="profile-saved-campaigns" style="margin-bottom: 40px;"></div>

                <h1 style="margin-bottom: 16px; font-size: 20px; color: var(--primary-dark);">Tercihlerim</h1>'''
content = content.replace(old_prof, new_prof)

# 6. Call fetchAndRenderSavedCampaigns in renderProfile
old_prof_call = '''    </div>`;
    bindGlobalActions();
    
    bindPillGroups();'''
new_prof_call = '''    </div>`;
    bindGlobalActions();
    
    if (typeof window.fetchAndRenderSavedCampaigns === 'function') {
        window.fetchAndRenderSavedCampaigns(1);
    }
    
    bindPillGroups();'''
content = content.replace(old_prof_call, new_prof_call)

# 7. Add await loadSavedCampaigns in fetchAndRenderCampaigns
old_fetch_camp = '''        const campaigns = await res.json();
        currentCampaigns = campaigns;

        if (campaigns.length === 0) {'''
new_fetch_camp = '''        const campaigns = await res.json();
        currentCampaigns = campaigns;
        
        await loadSavedCampaigns();

        if (campaigns.length === 0) {'''
content = content.replace(old_fetch_camp, new_fetch_camp)

# 8. Append window.fetchAndRenderSavedCampaigns at end of file
new_end = '''

// --- FAVORITE CAMPAIGNS IN PROFILE ---

window.fetchAndRenderSavedCampaigns = async function(page = 1) {
    const container = document.getElementById('profile-saved-campaigns');
    if(!container) return;
    
    container.innerHTML = `<div class="spinner"></div><p style="margin-top:8px;">Yükleniyor...</p>`;
    try {
        const res = await fetch('/api/auth/me/favorites/campaigns', { cache: 'no-store', credentials: 'same-origin' });
        if(!res.ok) throw new Error("API hatası");
        const data = await res.json();
        
        window.savedCampaigns = new Set(data.map(c => Number(c.id)));
        console.log("fetchAndRenderSavedCampaigns loaded", data.length);
        
        if (data.length === 0) {
            container.innerHTML = `<div style="background: #fff; padding: 24px; border-radius: 12px; border: 1px solid var(--line); text-align: center; color: var(--muted); font-size: 14px;">Henüz kaydedilmiş kampanya yok.</div>`;
            return;
        }
        
        const limit = 3;
        const totalPages = Math.ceil(data.length / limit);
        const start = (page - 1) * limit;
        const pageData = data.slice(start, start + limit);
        
        let html = `<div style="display:flex; flex-direction:column; gap:16px;">`;
        html += pageData.map(c => renderCampaignCard(c)).join("");
        html += `</div>`;
        
        if (totalPages > 1) {
            html += `<div style="display: flex; justify-content: center; gap: 8px; margin-top: 24px;">`;
            for (let i = 1; i <= totalPages; i++) {
                const isActive = (i === page);
                html += `<button onclick="window.fetchAndRenderSavedCampaigns(${i})" 
style="width: 32px; height: 32px; border-radius: 16px; border: 1px solid ${isActive ? 'var(--blue)' : 'var(--line)'}; background: ${isActive ? 'var(--blue)' : '#fff'}; color: ${isActive ? '#fff' : 'var(--text)'}; font-weight: 600; cursor: pointer; transition: all 0.2s; ${isActive ? 'box-shadow: 0 2px 4px rgba(59,130,246,0.2);' : ''}">${i}</button>`;
            }
            html += `</div>`;
        }
        
        html += `<script>
            document.querySelectorAll('#profile-saved-campaigns .save-campaign-btn').forEach(btn => {
                const old = btn.onclick;
                btn.onclick = null;
                btn.addEventListener('click', (e) => {
                    e.stopPropagation();
                    e.preventDefault();
                    window.removeSavedCampaignFromProfile(btn.dataset.saveCampaignId, ${page});
                });
            });
        </script>`;
        
        container.innerHTML = html;
        
        document.querySelectorAll('#profile-saved-campaigns [data-campaign-id]').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.campaignId;
                const campaign = data.find(c => c.id == id);
                if (campaign) showCampaignDetail(campaign);
            });
        });
        
    } catch(e) {
        container.innerHTML = `<div style="color:var(--red);">Bir hata oluştu</div>`;
    }
};

window.removeSavedCampaignFromProfile = async function(id, page) {
    try {
        const res = await fetch(`/api/auth/me/favorites/campaigns/${id}`, { method: 'DELETE', credentials: 'same-origin' });
        if(res.ok) {
            window.savedCampaigns.delete(Number(id));
            window.fetchAndRenderSavedCampaigns(page);
        }
    } catch(e) { console.error(e); }
};
'''
content += new_end

with open(appjs_path, "w", encoding="utf-8") as f:
    f.write(content)
print("Finished patching app.js successfully.")
