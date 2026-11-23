document.getElementById('admin-theme-toggle')?.addEventListener('click', () => {
    const next = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    localStorage.setItem('yerbul_theme', next);
    document.documentElement.setAttribute('data-theme', next);
    document.documentElement.style.colorScheme = next;
});

document.getElementById('admin-logout')?.addEventListener('click', async () => {
    const response = await fetch('/api/auth/logout', {
        method: 'POST', credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' }
    });
    if (response.ok) {
        localStorage.removeItem('yerbul:isAuthenticated');
        window.location.assign('/auth');
    } else {
        window.alert('Çıkış işlemi tamamlanamadı. Lütfen tekrar deneyin.');
    }
});
