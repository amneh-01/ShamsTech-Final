(function () {
    'use strict';
    const size = 20;
    document.querySelectorAll('.admin-main table.admin-table').forEach(function (table) {
        const body = table.tBodies[0];
        if (!body) return;
        let page = 1;
        const nav = document.createElement('nav');
        nav.className = 'admin-pagination';
        nav.setAttribute('aria-label', 'Table pagination');
        const wrap = table.closest('.admin-table-wrap') || table;
        wrap.insertAdjacentElement('afterend', nav);

        function button(label, target, disabled, current) {
            const el = document.createElement('button');
            el.type = 'button';
            el.textContent = label;
            el.disabled = disabled;
            if (current) el.setAttribute('aria-current', 'page');
            el.addEventListener('click', function () {
                page = target;
                render();
            });
            nav.appendChild(el);
        }
        function render() {
            const all = Array.from(body.rows);
            const rows = all.filter(function (row) {
                return !row.hidden && row.style.display !== 'none' &&
                    !(row.cells.length === 1 && row.cells[0].colSpan > 1);
            });
            const pages = Math.max(1, Math.ceil(rows.length / size));
            page = Math.min(page, pages);
            const visible = new Set(rows.slice((page - 1) * size, page * size));
            all.forEach(function (row) {
                row.classList.toggle('admin-page-hidden', rows.includes(row) && !visible.has(row));
            });
            nav.replaceChildren();
            nav.hidden = pages <= 1;
            if (pages <= 1) return;
            button('Previous', page - 1, page === 1, false);
            const numbers = new Set([1, pages, page - 1, page, page + 1]);
            let last = 0;
            Array.from(numbers).filter(n => n >= 1 && n <= pages).sort((a, b) => a - b).forEach(function (n) {
                if (last && n > last + 1) {
                    const gap = document.createElement('span');
                    gap.textContent = '…';
                    nav.appendChild(gap);
                }
                button(String(n), n, false, n === page);
                last = n;
            });
            button('Next', page + 1, page === pages, false);
        }
        render();
        new MutationObserver(render).observe(body, {
            childList: true, subtree: true, attributes: true, attributeFilter: ['style', 'hidden']
        });
    });
}());

