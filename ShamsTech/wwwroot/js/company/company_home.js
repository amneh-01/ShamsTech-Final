/* Small presentation helpers only. Dashboard values are rendered from the database by MVC. */
document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-scroll-target]').forEach(link => {
        link.addEventListener('click', event => {
            const target = document.querySelector(link.getAttribute('data-scroll-target'));
            if (!target) return;
            event.preventDefault();
            target.scrollIntoView({ behavior: 'smooth', block: 'start' });
        });
    });
});