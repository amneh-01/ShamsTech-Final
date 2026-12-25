document.addEventListener("DOMContentLoaded", function () {
    const sidebar = document.getElementById("customer-sidebar");
    const toggle = document.getElementById("cs-mobile-toggle");
    const close = document.getElementById("cs-close");
    const overlay = document.getElementById("cs-overlay");

    if (!sidebar || !toggle || !overlay) return;

    function setSidebar(open) {
        sidebar.classList.toggle("is-open", open);
        overlay.classList.toggle("is-open", open);
        toggle.setAttribute("aria-expanded", String(open));
    }

    toggle.addEventListener("click", function () {
        setSidebar(!sidebar.classList.contains("is-open"));
    });

    close?.addEventListener("click", function () {
        setSidebar(false);
        toggle.focus();
    });

    overlay.addEventListener("click", function () {
        setSidebar(false);
        toggle.focus();
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && sidebar.classList.contains("is-open")) {
            setSidebar(false);
            toggle.focus();
        }
    });

    window.matchMedia("(min-width: 992px)")
        .addEventListener("change", function (event) {
            if (event.matches) setSidebar(false);
        });
});


