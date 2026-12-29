(() => {
    const body = document.body;
    const toggle = document.querySelector('[data-toggle-sidebar]');
    const backdrop = document.querySelector('[data-close-sidebar]');
    const nav = document.querySelector('.sidebar-nav');
    const sidebarScrollKey = 'smartpark-sidebar-scroll';
    const sidebarCollapseKey = 'smartpark-sidebar-collapsed';

    const isMobile = () => window.matchMedia('(max-width: 760px)').matches;

    const setSidebarOpen = isOpen => {
        body.classList.toggle('sidebar-open', isOpen);
        toggle?.setAttribute('aria-expanded', String(isOpen));
        toggle?.setAttribute('aria-label', isOpen ? 'Close navigation' : 'Open navigation');
    };

    const closeSidebar = () => {
        if (isMobile()) {
            setSidebarOpen(false);
            toggle?.focus();
        }
    };

    toggle?.addEventListener('click', () => {
        if (isMobile()) {
            setSidebarOpen(!body.classList.contains('sidebar-open'));
        } else {
            const collapsed = body.classList.toggle('sidebar-collapsed');
            localStorage.setItem(sidebarCollapseKey, String(collapsed));
            toggle?.setAttribute('aria-expanded', String(!collapsed));
            toggle?.setAttribute(
                'aria-label',
                collapsed ? 'Open navigation' : 'Close navigation'
            );
        }
    });

    backdrop?.addEventListener('click', closeSidebar);
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') closeSidebar();
    });

    document.querySelectorAll('.sidebar-link').forEach(link => {
        link.addEventListener('click', () => {
            if (nav) sessionStorage.setItem(sidebarScrollKey, String(nav.scrollTop));
            if (isMobile()) closeSidebar();
        });
    });

    if (nav) {
        nav.addEventListener('scroll', () => {
            sessionStorage.setItem(sidebarScrollKey, String(nav.scrollTop));
        }, { passive: true });

        const savedScroll = Number(sessionStorage.getItem(sidebarScrollKey) || 0);
        requestAnimationFrame(() => {
            nav.scrollTop = Number.isFinite(savedScroll) ? savedScroll : 0;
        });
    }

    if (!isMobile() && localStorage.getItem(sidebarCollapseKey) === 'true') {
        body.classList.add('sidebar-collapsed');
        toggle?.setAttribute('aria-expanded', 'false');
        toggle?.setAttribute('aria-label', 'Open navigation');
    } else if (!isMobile()) {
        body.classList.remove('sidebar-collapsed');
        toggle?.setAttribute('aria-expanded', 'true');
        toggle?.setAttribute('aria-label', 'Close navigation');
    }

    window.addEventListener('resize', () => {
        if (!isMobile()) setSidebarOpen(false);
    });

    document.querySelectorAll('.sidebar-section').forEach(section => {
        const summary = section.querySelector(':scope > summary');
        if (!summary) return;
        const key = `smartpark-native-section:${summary.textContent.trim().toLowerCase()}`;
        const activeLink = section.querySelector('.sidebar-link.active');
        if (!activeLink) {
            const saved = sessionStorage.getItem(key);
            if (saved === 'closed') section.open = false;
            if (saved === 'open') section.open = true;
        }
        section.addEventListener('toggle', () => {
            sessionStorage.setItem(key, section.open ? 'open' : 'closed');
        });
    });

    document.querySelectorAll('table[data-client-pagination]').forEach(table => {
        const pageSize = Math.max(5, Number(table.dataset.pageSize || 10));
        const tbody = table.querySelector('tbody');
        if (!tbody) return;
        const rows = Array.from(tbody.querySelectorAll('tr'));
        const holder = document.createElement('nav');
        holder.className = 'pagination-bar client-pagination';
        holder.setAttribute('aria-label', 'Table pagination');
        table.insertAdjacentElement('afterend', holder);

        let page = 1;
        const totalPages = () => Math.max(1, Math.ceil(rows.length / pageSize));
        const render = () => {
            const pages = totalPages();
            page = Math.min(page, pages);
            rows.forEach((row, index) => {
                row.hidden = index < (page - 1) * pageSize || index >= page * pageSize;
            });
            holder.innerHTML = `<span>Page ${page} of ${pages} · ${rows.length} record(s)</span>
                <div>
                    <button type="button" data-page="${page - 1}" ${page === 1 ? 'disabled' : ''}>Previous</button>
                    ${Array.from({ length: pages }, (_, index) => index + 1)
                        .filter(number => number >= page - 2 && number <= page + 2)
                        .map(number => `<button type="button" data-page="${number}" class="${number === page ? 'active' : ''}">${number}</button>`)
                        .join('')}
                    <button type="button" data-page="${page + 1}" ${page === pages ? 'disabled' : ''}>Next</button>
                </div>`;
        };
        holder.addEventListener('click', event => {
            const button = event.target.closest('[data-page]');
            if (!button || button.disabled) return;
            page = Number(button.dataset.page);
            render();
        });
        render();
    });
})();
