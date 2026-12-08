(() => {
    const preference = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (preference.matches || !Element.prototype.animate) return;
    const running = new Set();
    document.body.dataset.motion = 'ready';
    const play = (element, frames, options) => {
        const animation = element.animate(frames, options);
        running.add(animation);
        animation.finished.then(() => running.delete(animation)).catch(() => running.delete(animation));
    };
    const easing = 'cubic-bezier(.22,1,.36,1)';
    document.querySelectorAll('.hero-copy > *').forEach((element, index) => {
        play(element, [{ opacity: 0, transform: 'translateY(22px)' }, { opacity: 1, transform: 'translateY(0)' }],
            { duration: 850, delay: 80 + index * 110, easing, fill: 'backwards' });
    });
    document.querySelectorAll('.detail-info > h1, .catalog-toolbar, .insulation-intro > div:first-child').forEach(element => {
        play(element, [{ opacity: 0, transform: 'translateY(14px)' }, { opacity: 1, transform: 'translateY(0)' }],
            { duration: 750, easing });
    });
    const progress = document.createElement('div');
    progress.className = 'reading-progress';
    progress.setAttribute('aria-hidden', 'true');
    document.body.append(progress);
    let scheduled = false;
    const updateProgress = () => {
        const distance = document.documentElement.scrollHeight - innerHeight;
        progress.style.transform = `scaleX(${distance > 0 ? Math.min(1, Math.max(0, scrollY / distance)) : 0})`;
        scheduled = false;
    };
    const scheduleProgress = () => { if (!scheduled) { scheduled = true; requestAnimationFrame(updateProgress); } };
    window.addEventListener('scroll', scheduleProgress, { passive: true });
    window.addEventListener('resize', scheduleProgress);
    updateProgress();
    let observer;
    if ('IntersectionObserver' in window) {
        observer = new IntersectionObserver(entries => {
            entries.forEach((entry, index) => {
                if (!entry.isIntersecting) return;
                observer.unobserve(entry.target);
                if (preference.matches) return;
                play(entry.target, [{ opacity: 0, transform: 'translateY(24px)' }, { opacity: 1, transform: 'translateY(0)' }],
                    { duration: 780, delay: Math.min(index * 70, 210), easing, fill: 'backwards' });
            });
        }, { threshold: 0.06 });
        document.querySelectorAll('.product-card, .category-tile, .insulation-banner, .insulation-line, .section-heading').forEach(element => observer.observe(element));
    }
    const total = document.querySelector('[data-cost-total]');
    if (total) play(total, [{ opacity: .55, transform: 'translateY(5px)' }, { opacity: 1, transform: 'translateY(0)' }],
        { duration: 650, easing: 'ease-out' });
    const gallery = document.querySelector('#main-product-image');
    if (gallery) gallery.addEventListener('load', () => {
        if (!preference.matches) play(gallery, [{ opacity: .35 }, { opacity: 1 }], { duration: 400, easing });
    });
    document.querySelectorAll('.success-message, .cart-error').forEach(element => {
        play(element, [{ opacity: 0, transform: 'translateY(-8px)' }, { opacity: 1, transform: 'translateY(0)' }],
            { duration: 500, easing });
    });
    preference.addEventListener('change', () => {
        if (!preference.matches) return;
        observer?.disconnect();
        running.forEach(animation => animation.cancel());
        progress.remove();
        window.removeEventListener('scroll', scheduleProgress);
        window.removeEventListener('resize', scheduleProgress);
    });
})();
