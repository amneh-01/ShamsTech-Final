document.addEventListener('DOMContentLoaded', () => {
    // Marketplace tabs: customer requests and active institutional tender links.
    const requestPanel = document.getElementById('company-requests-panel');
    const tenderPanel = document.getElementById('company-tenders-panel');
    const requestFilterBox = document.getElementById('company-requests-filter-box');
    const requestSummary = document.getElementById('company-requests-summary');
    document.querySelectorAll('[data-market-tab]').forEach(button => button.addEventListener('click', () => {
        const showRequests = button.dataset.marketTab === 'requests';
        document.querySelectorAll('[data-market-tab]').forEach(x => {
            const active = x === button;
            x.classList.toggle('active', active);
            x.setAttribute('aria-selected', String(active));
        });
        if (requestPanel) requestPanel.hidden = !showRequests;
        if (tenderPanel) tenderPanel.hidden = showRequests;
        if (requestFilterBox) requestFilterBox.hidden = !showRequests;
        if (requestSummary) requestSummary.hidden = !showRequests;
    }));
    // Project tender filters
    const tenderSearch = document.getElementById('company-tender-search');
    const tenderClosing = document.getElementById('company-tender-closing');
    const tenderCategories = [...document.querySelectorAll('[data-tender-category]')];
    const tenderCards = [...document.querySelectorAll('[data-tender-card]')];
    const tenderCount = document.getElementById('company-tender-count');
    const tenderEmpty = document.getElementById('company-tender-no-results');
    let tenderCategory = 'all';
    const filterTenders = () => {
        const query = (tenderSearch?.value || '').trim().toLowerCase();
        const closing = tenderClosing?.value || 'all';
        const now = new Date();
        const today = Date.UTC(now.getFullYear(), now.getMonth(), now.getDate());
        let visible = 0;
        tenderCards.forEach(card => {
            const matchesText = !query || (card.dataset.search || '').includes(query);
            const matchesType = tenderCategory === 'all' || card.dataset.tenderType === tenderCategory;
            const date = card.dataset.closing || '';
            let matchesDate = closing === 'all';
            if (closing === 'none') matchesDate = !date;
            else if (closing !== 'all' && date) {
                const [year, month, day] = date.split('-').map(Number);
                const days = (Date.UTC(year, month - 1, day) - today) / 86400000;
                matchesDate = days >= 0 && days <= Number(closing);
            }
            const show = matchesText && matchesType && matchesDate;
            card.hidden = !show;
            if (show) visible++;
        });
        if (tenderCount) tenderCount.textContent = String(visible);
        if (tenderEmpty) tenderEmpty.hidden = tenderCards.length === 0 || visible !== 0;
    };
    tenderCategories.forEach(button => button.addEventListener('click', () => {
        tenderCategory = button.dataset.tenderCategory || 'all';
        tenderCategories.forEach(item => item.classList.toggle('active', item === button));
        filterTenders();
    }));
    tenderSearch?.addEventListener('input', filterTenders);
    tenderClosing?.addEventListener('change', filterTenders);
    // Open Requests filters
    const requestCards = [...document.querySelectorAll('[data-request-card]')];
    const requestSearch = document.getElementById('company-request-search');
    const requestCity = document.getElementById('company-request-governorate');
    const requestCount = document.getElementById('company-request-count');
    const requestEmpty = document.getElementById('company-request-no-results');
    let requestCategory = 'all';
    const filterRequests = () => {
        const query = (requestSearch?.value || '').trim().toLowerCase();
        const city = (requestCity?.value || '').toLowerCase();
        let visible = 0;
        requestCards.forEach(card => {
            const category = card.dataset.category || '';
            const matchCategory = requestCategory === 'all' || category === requestCategory;
            const matchCity = !city || card.dataset.governorate === city;
            const matchText = !query || (card.dataset.search || '').includes(query);
            const show = matchCategory && matchCity && matchText;
            card.hidden = !show;
            if (show) visible++;
        });
        if (requestCount) requestCount.textContent = String(visible);
        if (requestEmpty) requestEmpty.hidden = visible !== 0;
    };
    document.querySelectorAll('[data-request-category]').forEach(button => button.addEventListener('click', () => {
        requestCategory = button.dataset.requestCategory || 'all';
        document.querySelectorAll('[data-request-category]').forEach(x => x.classList.toggle('active', x === button));
        filterRequests();
    }));
    requestSearch?.addEventListener('input', filterRequests);
    requestCity?.addEventListener('change', filterRequests);

    // Proposals: status, service, search and sorting
    const proposalList = document.getElementById('company-proposal-list');
    const proposalCards = [...document.querySelectorAll('[data-proposal-card]')];
    const proposalSearch = document.getElementById('company-proposal-search');
    const proposalSort = document.getElementById('company-proposal-sort');
    const visibleCount = document.getElementById('company-proposal-visible-count');
    const proposalEmpty = document.getElementById('company-proposal-no-results');
    let statusFilter = 'all';
    let serviceFilter = 'all';
    const filterProposals = () => {
        const query = (proposalSearch?.value || '').trim().toLowerCase();
        const visible = proposalCards.filter(card => {
            const matchStatus = statusFilter === 'all' || card.dataset.status === statusFilter;
            const matchService = serviceFilter === 'all' || card.dataset.service === serviceFilter;
            const matchText = !query || (card.dataset.search || '').includes(query);
            return matchStatus && matchService && matchText;
        });
        const sort = proposalSort?.value || 'newest';
        visible.sort((a,b) => {
            if (sort === 'oldest') return Number(a.dataset.date) - Number(b.dataset.date);
            if (sort === 'price-high') return Number(b.dataset.price) - Number(a.dataset.price);
            if (sort === 'price-low') return Number(a.dataset.price) - Number(b.dataset.price);
            return Number(b.dataset.date) - Number(a.dataset.date);
        });
        proposalCards.forEach(card => card.hidden = !visible.includes(card));
        visible.forEach(card => proposalList?.appendChild(card));
        if (visibleCount) visibleCount.textContent = String(visible.length);
        if (proposalEmpty) proposalEmpty.hidden = visible.length !== 0;
    };
    document.querySelectorAll('[data-status-filter]').forEach(button => button.addEventListener('click', () => {
        statusFilter = button.dataset.statusFilter || 'all';
        document.querySelectorAll('[data-status-filter]').forEach(x => x.classList.toggle('active', x === button));
        filterProposals();
    }));
    document.querySelectorAll('[data-service-filter]').forEach(button => button.addEventListener('click', () => {
        serviceFilter = button.dataset.serviceFilter || 'all';
        document.querySelectorAll('[data-service-filter]').forEach(x => x.classList.toggle('active', x === button));
        filterProposals();
    }));
    proposalSearch?.addEventListener('input', filterProposals);
    proposalSort?.addEventListener('change', filterProposals);
    document.getElementById('company-proposal-clear')?.addEventListener('click', () => {
        statusFilter = 'all'; serviceFilter = 'all';
        if (proposalSearch) proposalSearch.value = '';
        if (proposalSort) proposalSort.value = 'newest';
        document.querySelectorAll('[data-status-filter]').forEach(x => x.classList.toggle('active', x.dataset.statusFilter === 'all'));
        document.querySelectorAll('[data-service-filter]').forEach(x => x.classList.toggle('active', x.dataset.serviceFilter === 'all'));
        filterProposals();
    });

    // Used market search over currently published database listings.
    const usedSearch = document.getElementById('used-market-search');
    const usedCards = [...document.querySelectorAll('[data-used-listing]')];
    const usedCount = document.getElementById('used-market-count');
    const usedEmpty = document.getElementById('used-market-no-results');
    usedSearch?.addEventListener('input', () => {
        const query = usedSearch.value.trim().toLowerCase();
        let count = 0;
        usedCards.forEach(card => {
            const show = !query || (card.dataset.search || '').includes(query);
            card.hidden = !show;
            if (show) count++;
        });
        if (usedCount) usedCount.textContent = String(count);
        if (usedEmpty) usedEmpty.hidden = count !== 0;
    });

    // Company Jobs form panel
    const jobPanel = document.getElementById('company-job-form-panel');
    const jobToggle = document.getElementById('toggle-company-job-form');
    const jobCancel = document.getElementById('cancel-company-job-form');
    const jobForm = document.getElementById('company-job-form');
    const setJobPanel = open => {
        if (!jobPanel || !jobToggle) return;
        jobPanel.hidden = !open;
        jobToggle.setAttribute('aria-expanded', String(open));
        jobToggle.textContent = open ? '− Close job form' : '＋ Add job opportunity';
        if (open) jobPanel.scrollIntoView({ behavior: 'smooth', block: 'start' });
    };
    jobToggle?.addEventListener('click', () => setJobPanel(jobPanel.hidden));
    jobCancel?.addEventListener('click', () => { jobForm?.reset(); setJobPanel(false); });
});
