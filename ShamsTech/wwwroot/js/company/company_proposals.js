document.addEventListener("DOMContentLoaded", () => {

    const list = document.getElementById("company-proposal-list");
    const search = document.getElementById("company-proposal-search");
    const sort = document.getElementById("company-proposal-sort");
    const clear = document.getElementById("company-proposal-clear");

    const visibleCount = document.getElementById(
        "company-proposal-visible-count"
    );

    const emptyMessage = document.getElementById(
        "company-proposal-no-results"
    );

    const statusButtons = document.querySelectorAll(
        "[data-status-filter]"
    );

    const serviceButtons = document.querySelectorAll(
        "[data-service-filter]"
    );

    let selectedStatus = "all";
    let selectedService = "all";

    // Open and close dialogs
    document.addEventListener("click", (event) => {

        const openButton = event.target.closest(
            "[data-open-dialog]"
        );

        if (openButton) {

            event.preventDefault();

            const dialog = document.getElementById(
                openButton.dataset.openDialog
            );

            if (!(dialog instanceof HTMLDialogElement)) {
                console.error("Dialog not found");
                return;
            }

            if (!dialog.open) {
                dialog.showModal();
            }

            return;
        }

        const closeButton = event.target.closest(
            "[data-close-dialog]"
        );

        if (closeButton) {

            event.preventDefault();

            const dialog = closeButton.closest("dialog");

            if (dialog && dialog.open) {
                dialog.close();
            }
        }
    });

    // Update tracking without refreshing the page
    document.addEventListener("submit", async (event) => {

        const form = event.target;

        if (!(form instanceof HTMLFormElement)) return;

        const dialog = form.closest("dialog.tracking-sidebar");

        if (!dialog || !dialog.id.startsWith("tracking-")) return;

        event.preventDefault();

        if (form.dataset.submitting === "true") return;

        form.dataset.submitting = "true";

        const submitButton = event.submitter;
        const formData = new FormData(form);

        if (submitButton?.name) {
            formData.append(
                submitButton.name,
                submitButton.value
            );
        }

        if (submitButton) {
            submitButton.disabled = true;
        }

        try {

            const response = await fetch(form.action, {
                method: "POST",
                body: formData,
                credentials: "same-origin"
            });

            if (!response.ok) {
                const errorDetails = await response.text();

                console.error("Tracking failed:", {
                    status: response.status,
                    message: errorDetails
                });

                throw new Error(
                    `Tracking failed: ${response.status} - ${errorDetails}`
                );
            }

            const html = await response.text();

            const updatedPage = new DOMParser()
                .parseFromString(html, "text/html");

            const updatedDialog = updatedPage.getElementById(
                dialog.id
            );

            // If the completed offer disappeared from active proposals,
            // refresh the page to show the updated lists.
            if (!updatedDialog) {
                window.location.reload();
                return;
            }

            // Keep the same dialog open for normal tracking updates.
            dialog.innerHTML = updatedDialog.innerHTML;

        } catch (error) {

            console.error(error);

            alert("Could not update tracking. Please try again.");

        } finally {

            form.dataset.submitting = "false";

            if (submitButton) {
                submitButton.disabled = false;
            }
        }
    });

    // Search, filters and sorting
    function applyFilters() {

        if (!list) return;

        const rows = Array.from(
            list.querySelectorAll("[data-proposal-card]")
        );

        const term = (search?.value || "")
            .trim()
            .toLowerCase();

        let count = 0;

        rows.forEach(row => {

            const matchesStatus =
                selectedStatus === "all" ||
                row.dataset.status === selectedStatus;

            const matchesService =
                selectedService === "all" ||
                row.dataset.service === selectedService;

            const matchesSearch =
                (row.dataset.search || "")
                    .toLowerCase()
                    .includes(term);

            const show =
                matchesStatus &&
                matchesService &&
                matchesSearch;

            row.hidden = !show;

            if (show) count++;
        });

        const sortValue = sort?.value || "newest";

        rows.sort((a, b) => {

            const dateA = Number(a.dataset.date || 0);
            const dateB = Number(b.dataset.date || 0);

            const priceA = Number(a.dataset.price || 0);
            const priceB = Number(b.dataset.price || 0);

            switch (sortValue) {

                case "oldest":
                    return dateA - dateB;

                case "price-high":
                    return priceB - priceA;

                case "price-low":
                    return priceA - priceB;

                default:
                    return dateB - dateA;
            }
        });

        rows.forEach(row => list.appendChild(row));

        if (visibleCount) {
            visibleCount.textContent = count;
        }

        if (emptyMessage) {
            emptyMessage.hidden = count !== 0;
        }
    }

    // Status filters
    statusButtons.forEach(button => {

        button.addEventListener("click", () => {

            selectedStatus = button.dataset.statusFilter;

            statusButtons.forEach(item =>
                item.classList.remove("active")
            );

            button.classList.add("active");

            applyFilters();
        });
    });

    // Service filters
    serviceButtons.forEach(button => {

        button.addEventListener("click", () => {

            selectedService = button.dataset.serviceFilter;

            serviceButtons.forEach(item =>
                item.classList.remove("active")
            );

            button.classList.add("active");

            applyFilters();
        });
    });

    search?.addEventListener("input", applyFilters);

    sort?.addEventListener("change", applyFilters);

    // Clear filters
    clear?.addEventListener("click", () => {

        selectedStatus = "all";
        selectedService = "all";

        if (search) search.value = "";
        if (sort) sort.value = "newest";

        statusButtons.forEach(button => {

            button.classList.toggle(
                "active",
                button.dataset.statusFilter === "all"
            );
        });

        serviceButtons.forEach(button => {

            button.classList.toggle(
                "active",
                button.dataset.serviceFilter === "all"
            );
        });

        applyFilters();
    });

    applyFilters();

});