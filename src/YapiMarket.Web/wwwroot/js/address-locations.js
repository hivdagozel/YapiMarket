(() => {
    const city = document.getElementById('City');
    const district = document.getElementById('District');
    const status = document.getElementById('district-status');
    if (!city || !district) return;
    let pending;
    city.addEventListener('change', async () => {
        pending?.abort();
        district.replaceChildren(new Option('İlçe seçin', ''));
        district.disabled = true;
        status.textContent = '';
        if (!city.value) return;
        pending = new AbortController();
        const request = pending;
        status.textContent = 'İlçeler yükleniyor…';
        try {
            const response = await fetch(`${city.dataset.districtsUrl}?city=${encodeURIComponent(city.value)}`, { signal: request.signal });
            if (!response.ok) throw new Error('Request failed');
            const names = await response.json();
            if (request !== pending) return;
            for (const name of names) district.add(new Option(name, name));
            district.disabled = names.length === 0;
            status.textContent = names.length ? '' : 'Bu il için ilçe bulunamadı.';
        } catch (error) {
            if (error.name !== 'AbortError') status.textContent = 'İlçeler yüklenemedi. İli yeniden seçerek deneyin.';
        }
    });
})();
