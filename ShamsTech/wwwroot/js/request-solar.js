
document.addEventListener("DOMContentLoaded", function () {

    // ==========================================
    // 1. SYSTEM TYPE SELECTION
    // ==========================================

    const systemButtons = document.querySelectorAll(
        "#service-panel-solar .sys-type-btn"
    );

    const systemTypeInput = document.getElementById("selected-system-type");

    function selectSystemType(button) {
        if (!button || !systemTypeInput) return;

        systemButtons.forEach(btn => btn.classList.remove("active"));

        button.classList.add("active");

        systemTypeInput.value = button.dataset.type;

        const grid = button.closest(".sys-type-grid");

        if (grid) {
            grid.classList.remove("validation-error");
        }
    }

    if (systemButtons.length && systemTypeInput) {

        systemButtons.forEach(button => {
            button.addEventListener("click", function (event) {
                event.preventDefault();
                selectSystemType(this);
            });
        });

        const initialButton =
            Array.from(systemButtons).find(
                button => button.dataset.type === systemTypeInput.value
            ) || systemButtons[0];

        selectSystemType(initialButton);
    }


    // ==========================================
    // 2. SERVICE SELECTION
    // ==========================================

    const serviceSelector = document.getElementById("service-selector");
    const serviceTypeInput = document.getElementById("ServiceType");

    const servicePanels = {
        solar: document.getElementById("service-panel-solar"),
        maintenance: document.getElementById("service-panel-maintenance"),
        cleaning: document.getElementById("service-panel-cleaning"),
        other: document.getElementById("service-panel-other"),
        used_parts: document.getElementById("service-panel-used_parts")
    };

    function showService(service) {

        Object.values(servicePanels).forEach(panel => {
            if (panel) panel.style.display = "none";
        });

        if (servicePanels[service]) {
            servicePanels[service].style.display = "";
        }

        if (serviceTypeInput) {
            serviceTypeInput.value = service;
        }
    }

    if (serviceSelector) {

        serviceSelector.addEventListener("change", function () {
            showService(this.value);
        });

        showService(serviceSelector.value);
    }


    // ==========================================
    // 3. IMAGE PREVIEW
    // ==========================================

    function setupImagePreview(inputId, previewId, uploadBoxId, addButtonId) {

        const input = document.getElementById(inputId);
        const preview = document.getElementById(previewId);
        const uploadBox = document.getElementById(uploadBoxId);
        const addButton = document.getElementById(addButtonId);

        if (!input || !preview || !uploadBox || !addButton) {
            console.warn("Missing image elements:", inputId);
            return;
        }

        let selectedFiles = [];
        let objectUrls = [];

        function updateInputFiles() {

            const transfer = new DataTransfer();

            selectedFiles.forEach(file => {
                transfer.items.add(file);
            });

            input.files = transfer.files;
        }

        function renderPreview() {

            objectUrls.forEach(url => URL.revokeObjectURL(url));
            objectUrls = [];

            preview.innerHTML = "";

            const hasFiles = selectedFiles.length > 0;

            uploadBox.style.display = hasFiles ? "none" : "";

            preview.style.display = hasFiles ? "flex" : "none";

            addButton.style.display = hasFiles ? "flex" : "none";
            addButton.textContent = "+";
            addButton.setAttribute("aria-label", "Add another image");

            selectedFiles.forEach((file, index) => {

                const item = document.createElement("div");
                item.className = "request-image-preview-item";

                if (file.type.startsWith("image/")) {

                    const image = document.createElement("img");
                    const imageUrl = URL.createObjectURL(file);

                    objectUrls.push(imageUrl);

                    image.src = imageUrl;
                    image.alt = file.name;

                    item.appendChild(image);

                } else {

                    const fileName = document.createElement("span");
                    fileName.textContent = file.name;

                    item.appendChild(fileName);
                }

                const removeButton = document.createElement("button");

                removeButton.type = "button";
                removeButton.className = "request-image-remove";
                removeButton.textContent = "×";
                removeButton.setAttribute("aria-label", "Remove file");

                removeButton.addEventListener("click", function (event) {

                    event.preventDefault();

                    selectedFiles.splice(index, 1);

                    updateInputFiles();
                    renderPreview();
                });

                item.appendChild(removeButton);
                preview.appendChild(item);
            });
        }

        // One change listener only
        input.addEventListener("change", function () {

            const newlySelected = Array.from(input.files);

            newlySelected.forEach(file => {

                const exists = selectedFiles.some(existing =>
                    existing.name === file.name &&
                    existing.size === file.size &&
                    existing.lastModified === file.lastModified
                );

                if (!exists) {
                    selectedFiles.push(file);
                }
            });

            updateInputFiles();
            renderPreview();
        });

        // Plus button opens the same file input
        addButton.addEventListener("click", function (event) {

            event.preventDefault();
            event.stopPropagation();

            input.click();
        });

        renderPreview();
    }

    setupImagePreview(
        "maint-photo-input",
        "maintenance-photos-preview-grid",
        "maint-upload-box",
        "maintenance-add-more-btn"
    );

    setupImagePreview(
        "sanad-bill-input",
        "sanad-photos-preview-grid",
        "sanad-upload-box",
        "sanad-add-more-btn"
    );


    // ==========================================
    // 4. RESTORE AI DIAGNOSIS
    // ==========================================

    async function restoreAIDiagnosis() {

        const params = new URLSearchParams(window.location.search);

        if (
            params.get("ai") !== "true" ||
            params.get("service") !== "maintenance"
        ) {
            return;
        }

        if (typeof MaintenanceDraft === "undefined") {
            console.error("MaintenanceDraft is not loaded.");
            return;
        }

        try {

            const draft = await MaintenanceDraft.take();

            if (!draft) return;

            // Select maintenance service
            if (serviceSelector) {

                serviceSelector.value = "maintenance";

                serviceSelector.dispatchEvent(
                    new Event("change", { bubbles: true })
                );

            } else {

                showService("maintenance");
            }

            // Restore AI diagnosis text
            const problemInput = document.getElementById("maint-problem");

            if (problemInput && draft.analysis) {

                problemInput.value = draft.analysis;

                problemInput.dispatchEvent(
                    new Event("input", { bubbles: true })
                );
            }

            // Restore original AI photo
            const photoInput = document.getElementById("maint-photo-input");

            if (photoInput && draft.photo) {

                let photoFile = draft.photo;

                if (
                    !(photoFile instanceof File) &&
                    typeof draft.photo === "string"
                ) {

                    const response = await fetch(draft.photo);

                    if (!response.ok) {
                        throw new Error("Unable to retrieve AI diagnosis photo.");
                    }

                    const blob = await response.blob();

                    photoFile = new File(
                        [blob],
                        draft.fileName || "ai-diagnosis-image.jpg",
                        { type: blob.type || "image/jpeg" }
                    );
                }

                if (photoFile instanceof File) {

                    const transfer = new DataTransfer();

                    transfer.items.add(photoFile);

                    photoInput.files = transfer.files;

                    photoInput.dispatchEvent(
                        new Event("change", { bubbles: true })
                    );
                }
            }

        } catch (error) {

            console.error("AI diagnosis restoration error:", error);
        }
    }

    restoreAIDiagnosis();

});
