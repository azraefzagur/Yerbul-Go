const fs = require('fs');

const path = 'c:/Users/Azra/YerBulGo/Yerbul.Web/wwwroot/js/app.js';
let content = fs.readFileSync(path, 'utf8');

const targetStr = `        if (active === 'profile-info') {
            const user = window.profileCache.profileData || {};
            content.innerHTML = \`
                <h1 style="margin-bottom: 24px; color: #0789ad; font-size: 26px; font-weight: 700;">Profil Bilgilerim</h1>
                <div style="background: #fff; border: 1px solid var(--line); border-radius: 14px; padding: 24px;">
                    <div style="margin-bottom: 20px;">
                        <label style="display: block; font-size: 13px; font-weight: 600; color: var(--muted); margin-bottom: 6px;">Ad / Kullanıcı Adı</label>
                        <div style="font-size: 15px; font-weight: 500; color: var(--text);">${user.fullName || '-'}</div>
                    </div>
                    <div style="margin-bottom: 20px;">
                        <label style="display: block; font-size: 13px; font-weight: 600; color: var(--muted); margin-bottom: 6px;">E-posta</label>
                        <div style="font-size: 15px; font-weight: 500; color: var(--text);">${user.email || '-'}</div>
                    </div>
                    <div>
                        <label style="display: block; font-size: 13px; font-weight: 600; color: var(--muted); margin-bottom: 6px;">Hesap Türü</label>
                        <div style="font-size: 15px; font-weight: 500; color: var(--text);">${user.accountType === 'business' ? 'Kurumsal Hesap' : 'Bireysel Hesap'}</div>
                    </div>
                </div>
            \`;
        }`;

const replacementStr = `        if (active === 'profile-info') {
            const user = window.profileCache.profileData || {};
            const defAvatar = user.avatarKey ? '/assets/avatars/' + user.avatarKey + '.png' : '/assets/avatars/avatar-1.png';
            window.selectedAvatarForProfile = user.avatarKey || 'avatar-1';
            
            content.innerHTML = \`
                <h1 style="margin-bottom: 24px; color: #0789ad; font-size: 26px; font-weight: 700;">Profil Bilgilerim</h1>
                
                <div class="profile-card">
                    <h2 class="profile-card-title">Profil Fotoğrafı</h2>
                    <div class="avatar-selection-area">
                        <img id="profile-preview-avatar" src="\${defAvatar}" class="avatar-large-preview">
                        <div class="avatar-grid">
                            \${[1,2,3,4,5,6,7,8].map(i => \`<img src="/assets/avatars/avatar-\${i}.png" class="avatar-option \${window.selectedAvatarForProfile === 'avatar-'+i ? 'selected' : ''}" data-avatar="avatar-\${i}" onclick="window.selectProfileAvatar(this)">\`).join('')}
                        </div>
                    </div>
                </div>

                <div class="profile-card">
                    <h2 class="profile-card-title">Hesap Bilgileri</h2>
                    <div class="profile-form-grid">
                        <div class="form-group">
                            <label>Ad / Kullanıcı Adı</label>
                            <input type="text" id="pi-fullname" value="\${user.fullName || ''}" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>E-posta</label>
                            <input type="email" id="pi-email" value="\${user.email || ''}" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>Telefon</label>
                            <input type="text" id="pi-phone" value="\${user.phone || ''}" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>İl</label>
                            <input type="text" id="pi-city" value="\${user.city || ''}" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>İlçe</label>
                            <input type="text" id="pi-district" value="\${user.district || ''}" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>Hesap Türü</label>
                            <input type="text" value="\${user.accountType === 'business' ? 'Kurumsal Hesap' : 'Bireysel Hesap'}" class="profile-input" readonly style="background:#f5f8fa; color:#777; cursor: not-allowed;">
                        </div>
                        \${user.accountType === 'business' ? \`
                            <div class="form-group"><label>Şirket Türü</label><input type="text" id="pi-businesstype" value="\${user.businessType || ''}" class="profile-input"></div>
                            <div class="form-group"><label>Vergi Dairesi İl</label><input type="text" id="pi-taxcity" value="\${user.taxCity || ''}" class="profile-input"></div>
                            <div class="form-group"><label>Vergi Dairesi</label><input type="text" id="pi-taxoffice" value="\${user.taxOffice || ''}" class="profile-input"></div>
                            <div class="form-group"><label>Vergi No</label><input type="text" id="pi-taxnumber" value="\${user.taxNumber || ''}" class="profile-input"></div>
                            <div class="form-group"><label>TC Kimlik No</label><input type="text" id="pi-tckimlik" value="\${user.tcKimlikNo || ''}" class="profile-input"></div>
                        \` : ''}
                    </div>
                    <div class="profile-actions" style="margin-top: 24px; display: flex; gap: 12px; flex-wrap: wrap;">
                        <button class="primary-button" onclick="window.saveProfileInfo()">Kişisel Bilgileri Kaydet</button>
                        <button class="outline-button" onclick="window.saveProfileEmail()">E-postayı Değiştir</button>
                    </div>
                </div>

                <div class="profile-card">
                    <h2 class="profile-card-title">Şifre Değiştir</h2>
                    <div class="profile-form-grid">
                        <div class="form-group">
                            <label>Mevcut Şifre</label>
                            <input type="password" id="pi-current-pw" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>Yeni Şifre</label>
                            <input type="password" id="pi-new-pw" class="profile-input">
                        </div>
                        <div class="form-group">
                            <label>Yeni Şifre Tekrar</label>
                            <input type="password" id="pi-confirm-pw" class="profile-input">
                        </div>
                    </div>
                    <div class="profile-actions" style="margin-top: 24px;">
                        <button class="primary-button" onclick="window.saveProfilePassword()">Şifreyi Değiştir</button>
                    </div>
                </div>
            \`;
        }`;

if (content.includes(targetStr)) {
    content = content.replace(targetStr, replacementStr);
    
    // Add logic functions at the end of renderProfile if not already there
    const logicFunctions = \`
    window.selectProfileAvatar = function(el) {
        document.querySelectorAll('.avatar-option').forEach(img => img.classList.remove('selected'));
        el.classList.add('selected');
        const key = el.getAttribute('data-avatar');
        window.selectedAvatarForProfile = key;
        document.getElementById('profile-preview-avatar').src = '/assets/avatars/' + key + '.png';
    };

    window.saveProfileInfo = async function() {
        const payload = {
            fullName: document.getElementById('pi-fullname').value,
            phone: document.getElementById('pi-phone').value,
            city: document.getElementById('pi-city').value,
            district: document.getElementById('pi-district').value,
            avatarKey: window.selectedAvatarForProfile
        };
        const btn = document.querySelector('button[onclick="window.saveProfileInfo()"]');
        const originalText = btn.innerText;
        btn.innerText = "Kaydediliyor...";
        btn.disabled = true;

        if (window.profileCache.profileData?.accountType === 'business') {
            payload.businessType = document.getElementById('pi-businesstype').value;
            payload.taxCity = document.getElementById('pi-taxcity').value;
            payload.taxOffice = document.getElementById('pi-taxoffice').value;
            payload.taxNumber = document.getElementById('pi-taxnumber').value;
            payload.tcKimlikNo = document.getElementById('pi-tckimlik').value;
        }

        try {
            const res = await fetch("/api/auth/me/profile", {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });
            if (res.ok) {
                showToast("Profil bilgileriniz güncellendi.");
                // Update Cache and re-render sidebar
                window.profileCache.profileData = { ...window.profileCache.profileData, ...payload };
                renderProfileSidebar();
            } else {
                const err = await res.json();
                showToast(err.message || "Hata oluştu.");
            }
        } catch (e) {
            console.error(e);
            showToast("Bağlantı hatası.");
        } finally {
            btn.innerText = originalText;
            btn.disabled = false;
        }
    };

    window.saveProfileEmail = async function() {
        const email = document.getElementById('pi-email').value;
        if(!email || !email.includes('@')) {
            showToast("Geçerli bir e-posta girin.");
            return;
        }
        
        const btn = document.querySelector('button[onclick="window.saveProfileEmail()"]');
        const originalText = btn.innerText;
        btn.innerText = "Bekleyin...";
        btn.disabled = true;

        try {
            const res = await fetch("/api/auth/me/email", {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ newEmail: email })
            });
            if (res.ok) {
                showToast("E-posta adresiniz güncellendi.");
                window.profileCache.profileData.email = email;
            } else {
                const err = await res.json();
                showToast(err.message || "E-posta güncellenemedi.");
            }
        } catch (e) {
            console.error(e);
            showToast("Bağlantı hatası.");
        } finally {
            btn.innerText = originalText;
            btn.disabled = false;
        }
    };

    window.saveProfilePassword = async function() {
        const cur = document.getElementById('pi-current-pw').value;
        const newPw = document.getElementById('pi-new-pw').value;
        const confPw = document.getElementById('pi-confirm-pw').value;

        if(!cur || !newPw || !confPw) {
            showToast("Lütfen tüm şifre alanlarını doldurun.");
            return;
        }
        if (newPw !== confPw) {
            showToast("Yeni şifreler eşleşmiyor.");
            return;
        }

        const btn = document.querySelector('button[onclick="window.saveProfilePassword()"]');
        const originalText = btn.innerText;
        btn.innerText = "Bekleyin...";
        btn.disabled = true;

        try {
            const res = await fetch("/api/auth/me/password", {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ currentPassword: cur, newPassword: newPw, confirmPassword: confPw })
            });
            if (res.ok) {
                showToast("Şifreniz başarıyla değiştirildi.");
                document.getElementById('pi-current-pw').value = '';
                document.getElementById('pi-new-pw').value = '';
                document.getElementById('pi-confirm-pw').value = '';
            } else {
                const err = await res.json();
                showToast(err.message || "Şifre güncellenemedi.");
            }
        } catch (e) {
            console.error(e);
            showToast("Bağlantı hatası.");
        } finally {
            btn.innerText = originalText;
            btn.disabled = false;
        }
    };
    \`;

    if (!content.includes('window.saveProfilePassword = async function')) {
        content = content.replace('window.renderProfileContent = function() {', logicFunctions + '\\n\\n    window.renderProfileContent = function() {');
    }
    
    fs.writeFileSync(path, content, 'utf8');
    console.log("Success app.js replacement");
} else {
    console.error("Target string not found in app.js");
}
