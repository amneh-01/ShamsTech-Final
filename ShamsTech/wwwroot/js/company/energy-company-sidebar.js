document.addEventListener("DOMContentLoaded", function () {

    const sidebar = document.getElementById("ecSidebar");
    const toggle = document.getElementById("ecMobileToggle");
    const overlay = document.getElementById("ecSidebarOverlay");

    if (!sidebar || !toggle || !overlay) return;

    function setSidebarOpen(open) {
        sidebar.classList.toggle("is-open", open);
        overlay.classList.toggle("is-open", open);

        toggle.setAttribute("aria-expanded", String(open));
    }

    toggle.addEventListener("click", function () {
        setSidebarOpen(
            !sidebar.classList.contains("is-open")
        );
    });

    overlay.addEventListener("click", function () {
        setSidebarOpen(false);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            setSidebarOpen(false);
        }
    });

    window.addEventListener("resize", function () {
        if (window.innerWidth > 768) {
            setSidebarOpen(false);
        }
    });
});