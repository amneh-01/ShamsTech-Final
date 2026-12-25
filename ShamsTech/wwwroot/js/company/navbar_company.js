/* Shared EnergyCompany navbar interactions for the MVC-rendered original menu. */
document.addEventListener('DOMContentLoaded', () => {
    const account = document.getElementById('company-account-wrap');
    const accountButton = document.getElementById('company-account-button');
    const menuButton = document.getElementById('company-menu-button');
    const mobileMenu = document.getElementById('company-mobile-menu');

    const closeAccount = () => {
        if (!account || !accountButton) return;
        account.classList.remove('open');
        accountButton.setAttribute('aria-expanded', 'false');
    };
    const closeMobile = () => {
        if (!menuButton || !mobileMenu) return;
        mobileMenu.classList.remove('open');
        menuButton.classList.remove('open');
        menuButton.setAttribute('aria-expanded', 'false');
        menuButton.setAttribute('aria-label', 'Open navigation');
    };

    if (account && accountButton) {
        accountButton.addEventListener('click', event => {
            event.stopPropagation();
            const open = !account.classList.contains('open');
            account.classList.toggle('open', open);
            accountButton.setAttribute('aria-expanded', String(open));
        });
        account.addEventListener('click', event => event.stopPropagation());
        account.querySelectorAll('a, button[type="submit"]').forEach(item => item.addEventListener('click', closeAccount));
    }

    if (menuButton && mobileMenu) {
        menuButton.addEventListener('click', () => {
            const open = !mobileMenu.classList.contains('open');
            mobileMenu.classList.toggle('open', open);
            menuButton.classList.toggle('open', open);
            menuButton.setAttribute('aria-expanded', String(open));
            menuButton.setAttribute('aria-label', open ? 'Close navigation' : 'Open navigation');
        });
        mobileMenu.querySelectorAll('a, button[type="submit"]').forEach(item => item.addEventListener('click', closeMobile));
    }

    document.addEventListener('click', () => { closeAccount(); });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') { closeAccount(); closeMobile(); }
    });
    window.addEventListener('resize', () => {
        if (window.innerWidth > 1050) closeMobile();
    });
});
