(() => {
    const filter = document.querySelector('[data-catalog-filters]');
    if (filter) {
        const viewport = window.matchMedia('(max-width: 760px)');
        const adapt = () => { filter.open = !viewport.matches; };
        adapt(); viewport.addEventListener('change', adapt);
    }
    document.querySelectorAll('[data-submit-on-change]').forEach(select => select.addEventListener('change', () => select.form?.requestSubmit()));
    document.querySelectorAll('[data-quantity-change]').forEach(button => button.addEventListener('click', () => {
        const input = button.closest('form').querySelector('input[name="quantity"]');
        const minimum = Number(input.min) || 0.001;
        const maximum = Number(input.max);
        const amount = Number(input.value);
        if (!Number.isFinite(amount) || maximum < minimum) return;
        const increment = input.step === '1' ? 1 : Math.min(1, maximum);
        const next = Math.min(maximum, Math.max(minimum, amount + Number(button.dataset.quantityChange) * increment));
        input.value = String(Math.round(next * 1000) / 1000);
        input.dispatchEvent(new Event('change', { bubbles: true }));
    }));
    document.querySelectorAll('[data-gallery-src]').forEach(button => button.addEventListener('click', () => {
        document.querySelector('#main-product-image').src = button.dataset.gallerySrc;
        document.querySelectorAll('[data-gallery-src]').forEach(item => { item.classList.toggle('selected', item === button); item.setAttribute('aria-pressed', String(item === button)); });
    }));
    const menus = [...document.querySelectorAll('.mobile-menu, .account-menu')];
    document.addEventListener('click', event => menus.forEach(menu => { if (!menu.contains(event.target)) menu.open = false; }));
    document.addEventListener('keydown', event => { if (event.key === 'Escape') menus.forEach(menu => { if (menu.open) { menu.open = false; menu.querySelector('summary').focus(); } }); });
})();
