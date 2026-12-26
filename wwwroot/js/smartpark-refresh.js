(() => {
    const body = document.body;
    const toggle = document.querySelector('[data-toggle-sidebar]');
    const backdrop = document.querySelector('[data-close-sidebar]');

    const setSidebarOpen = isOpen => {
        body.classList.toggle('sidebar-open', isOpen);
        toggle?.setAttribute('aria-expanded', String(isOpen));
        toggle?.setAttribute('aria-label', isOpen ? 'Close navigation' : 'Open navigation');
    };

    const closeSidebar = () => {
        setSidebarOpen(false);
        toggle?.focus();
    };

    toggle?.addEventListener('click', () => {
        setSidebarOpen(!body.classList.contains('sidebar-open'));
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
