(() => {
    const body = document.body;
    const toggle = document.querySelector('[data-toggle-sidebar]');
    const backdrop = document.querySelector('[data-close-sidebar]');

    const closeSidebar = () => {
        body.classList.remove('sidebar-open');
        toggle?.setAttribute('aria-expanded', 'false');
    };

    toggle?.addEventListener('click', () => {
        const isOpen = body.classList.toggle('sidebar-open');
        toggle.setAttribute('aria-expanded', String(isOpen));
    });

    backdrop?.addEventListener('click', closeSidebar);
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') closeSidebar();
    });

    document.querySelectorAll('.sidebar-link').forEach(link => {
        link.addEventListener('click', () => {
            if (window.matchMedia('(max-width: 820px)').matches) closeSidebar();
        });
    });
})();
