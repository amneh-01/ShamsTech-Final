
document.addEventListener("DOMContentLoaded", function () {

    // =====================================
    // 1. Add Item Modal
    // =====================================

    const openButton = document.getElementById("open-add-item-modal");
    const closeButton = document.getElementById("close-add-item-modal");
    const modal = document.getElementById("add-item-modal");

    if (openButton && modal) {
        openButton.addEventListener("click", function () {
            modal.style.display = "flex";
            modal.setAttribute("aria-hidden", "false");
        });
    }

    function closeAddModal() {
        if (!modal) return;

        modal.style.display = "none";
        modal.setAttribute("aria-hidden", "true");
    }

    closeButton?.addEventListener("click", closeAddModal);

    modal?.addEventListener("click", function (event) {
        if (event.target === modal) closeAddModal();
    });


    // =====================================
    // 2. Edit Modal - Load Product Data
    // =====================================

    const editModal = document.getElementById("edit-listing-modal");
    const editForm = document.getElementById("edit-listing-form");

    const closeEditButton = document.getElementById("close-edit-modal");
    const cancelEditButton = document.getElementById("cancel-edit-modal");

    const currentPhotosContainer = document.getElementById("edit-current-photos");
    const newPhotosContainer = document.getElementById("edit-new-photos-preview");
    const editPhotoInput = document.getElementById("edit-photo-input");
    const removedImagesContainer = document.getElementById("edit-removed-images");
    const editPhotosError = document.getElementById("edit-photos-error");

    let removedImageIds = new Set();
    let newSelectedFiles = [];
    let editPreviewUrls = [];

    const allowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    const maxFileSize = 5 * 1024 * 1024;
    const maxImages = 5;

    function getCurrentImages() {

        const listingId = document.getElementById("edit-id").value;

        const card = document.querySelector(
            `.featured-deal-card[data-listing-id="${listingId}"]`
        );

        if (!card) return [];

        try {
            const images = JSON.parse(card.dataset.images || "[]");

            return images.map(image => ({
                id: Number(image.Id ?? image.id),
                imagePath: image.ImagePath ?? image.imagePath
            }));

        } catch (error) {
            console.error("Could not read listing images:", error);
            return [];
        }
    }

    function getRemainingOldImages() {
        return getCurrentImages().filter(
            image => !removedImageIds.has(Number(image.id))
        );
    }

    function getTotalImagesCount() {
        return getRemainingOldImages().length + newSelectedFiles.length;
    }

    function renderRemovedImageIds() {
        if (!removedImagesContainer) return;

        removedImagesContainer.innerHTML = "";

        removedImageIds.forEach(function (id) {
            const hidden = document.createElement("input");

            hidden.type = "hidden";
            hidden.name = "RemovedImageIds";
            hidden.value = id;

            removedImagesContainer.appendChild(hidden);
        });
    }

    function renderCurrentPhotos() {
        if (!currentPhotosContainer) return;

        currentPhotosContainer.innerHTML = "";

        getRemainingOldImages().forEach(function (image) {

            const item = document.createElement("div");
            item.className = "preview-item";

            const img = document.createElement("img");
            img.src = image.imagePath;
            img.alt = "Current product image";

            const removeButton = document.createElement("button");
            removeButton.type = "button";
            removeButton.className = "remove-preview-btn";
            removeButton.textContent = "×";

            removeButton.addEventListener("click", function () {
                removedImageIds.add(Number(image.id));

                renderCurrentPhotos();
                renderRemovedImageIds();
                validateEditPhotos();
            });

            item.appendChild(img);
            item.appendChild(removeButton);

            currentPhotosContainer.appendChild(item);
        });
    }

    function updateEditFileInput() {
        if (!editPhotoInput) return;

        const transfer = new DataTransfer();

        newSelectedFiles.forEach(function (file) {
            transfer.items.add(file);
        });

        editPhotoInput.files = transfer.files;
    }

    function renderNewPhotos() {
        if (!newPhotosContainer) return;

        editPreviewUrls.forEach(url => URL.revokeObjectURL(url));
        editPreviewUrls = [];

        newPhotosContainer.innerHTML = "";

        newSelectedFiles.forEach(function (file, index) {

            const item = document.createElement("div");
            item.className = "preview-item";

            const img = document.createElement("img");
            const url = URL.createObjectURL(file);

            editPreviewUrls.push(url);
            img.src = url;

            const removeButton = document.createElement("button");
            removeButton.type = "button";
            removeButton.className = "remove-preview-btn";
            removeButton.textContent = "×";

            removeButton.addEventListener("click", function () {
                newSelectedFiles.splice(index, 1);

                updateEditFileInput();
                renderNewPhotos();
                validateEditPhotos();
            });

            item.appendChild(img);
            item.appendChild(removeButton);

            newPhotosContainer.appendChild(item);
        });
    }

    function validateEditPhotos() {
        if (!editPhotosError) return true;

        let message = "";

        if (getTotalImagesCount() < 1) {
            message = "Your listing must have at least one photo.";
        } else if (getTotalImagesCount() > maxImages) {
            message = "You can upload a maximum of 5 images.";
        }

        editPhotosError.textContent = message;

        return message === "";
    }

    function resetEditPhotos() {
        removedImageIds.clear();
        newSelectedFiles = [];

        if (editPhotoInput) editPhotoInput.value = "";

        editPreviewUrls.forEach(url => URL.revokeObjectURL(url));
        editPreviewUrls = [];

        if (newPhotosContainer) newPhotosContainer.innerHTML = "";
        if (removedImagesContainer) removedImagesContainer.innerHTML = "";
        if (editPhotosError) editPhotosError.textContent = "";
    }

    function closeEditModal() {
        if (!editModal) return;

        editModal.style.display = "none";
        editModal.setAttribute("aria-hidden", "true");

        resetEditPhotos();
        editForm?.reset();
    }

    document.querySelectorAll(".btn-item-edit[data-id]").forEach(function (button) {

        button.addEventListener("click", function () {

            const card = button.closest(".featured-deal-card");

            if (!card || !editModal || !editForm) return;

            resetEditPhotos();

            document.getElementById("edit-id").value = card.dataset.listingId || "";
            document.getElementById("edit-name").value = card.dataset.name || "";
            document.getElementById("edit-governorate").value = card.dataset.governorate || "";
            document.getElementById("edit-phone").value = card.dataset.phone || "";
            document.getElementById("edit-price").value = card.dataset.price || "";
            document.getElementById("edit-condition").value = card.dataset.condition || "";
            document.getElementById("edit-usage").value = card.dataset.usage || "";
            document.getElementById("edit-description").value = card.dataset.description || "";
            document.getElementById("edit-warranty").value = card.dataset.warranty || "false";

            renderCurrentPhotos();

            editModal.style.display = "flex";
            editModal.setAttribute("aria-hidden", "false");
        });
    });

    closeEditButton?.addEventListener("click", closeEditModal);
    cancelEditButton?.addEventListener("click", closeEditModal);

    editModal?.addEventListener("click", function (event) {
        if (event.target === editModal) closeEditModal();
    });


    // =====================================
    // 3. Edit New Photos
    // =====================================

    if (editPhotoInput) {

        editPhotoInput.addEventListener("change", function () {

            const chosenFiles = Array.from(editPhotoInput.files || []);

            for (const file of chosenFiles) {

                const extension = "." + file.name.split(".").pop().toLowerCase();

                if (!allowedExtensions.includes(extension)) {
                    editPhotosError.textContent =
                        "Only JPG, JPEG, PNG and WEBP images are allowed.";
                    continue;
                }

                if (file.size > maxFileSize) {
                    editPhotosError.textContent =
                        "Each image must be smaller than 5 MB.";
                    continue;
                }

                if (getTotalImagesCount() >= maxImages) {
                    editPhotosError.textContent =
                        "You can upload a maximum of 5 images.";
                    break;
                }

                newSelectedFiles.push(file);
            }

            updateEditFileInput();
            renderNewPhotos();
            validateEditPhotos();
        });
    }


    // =====================================
    // 4. Edit Form Validation
    // =====================================

    function setEditError(fieldId, message) {
        const field = document.getElementById(fieldId);

        if (!field) return false;

        field.style.border = message ? "1px solid red" : "";

        let error = field.parentElement.querySelector(
            `[data-edit-error="${fieldId}"]`
        );

        if (!error) {
            error = document.createElement("span");
            error.className = "text-danger";
            error.dataset.editError = fieldId;
            field.parentElement.appendChild(error);
        }

        error.textContent = message;

        return !message;
    }

    function validateEditForm() {

        let valid = true;

        const name = document.getElementById("edit-name").value.trim();
        const governorate = document.getElementById("edit-governorate").value;
        const phone = document.getElementById("edit-phone").value.trim();
        const price = Number(document.getElementById("edit-price").value);
        const usage = document.getElementById("edit-usage").value;
        const condition = document.getElementById("edit-condition").value;

        if (!setEditError("edit-name", name ? "" : "Equipment name is required."))
            valid = false;

        if (!setEditError("edit-governorate", governorate ? "" : "Please select a governorate."))
            valid = false;

        const jordanPhone = /^(07[789]\d{7}|\+9627[789]\d{7}|009627[789]\d{7})$/;

        if (!setEditError(
            "edit-phone",
            jordanPhone.test(phone) ? "" : "Enter a valid Jordanian mobile number."
        )) valid = false;

        if (!setEditError(
            "edit-price",
            Number.isFinite(price) && price > 0 && price <= 1000000
                ? ""
                : "Price must be greater than zero."
        )) valid = false;

        if (!setEditError("edit-usage", usage ? "" : "Please select usage period."))
            valid = false;

        if (!setEditError(
            "edit-condition",
            ["1", "2", "3"].includes(condition) ? "" : "Please select a condition."
        )) valid = false;

        if (!validateEditPhotos()) valid = false;

        return valid;
    }

    editForm?.addEventListener("submit", function (event) {

        if (!validateEditForm()) {
            event.preventDefault();
            event.stopPropagation();
            return;
        }

        updateEditFileInput();
        renderRemovedImageIds();
    });


    // =====================================
    // 5. Add Item Photos
    // =====================================

    const input = document.getElementById("sell-photo-input");
    const previewGrid = document.getElementById("sell-photos-preview-grid");
    const addMoreBtn = document.getElementById("sell-add-more-btn");
    const uploadLabel = document.getElementById("sell-upload-btn-label");
    const photosError = document.getElementById("photos-error");
    const uploadBox = document.getElementById("sell-upload-box");

    let selectedFiles = [];
    let previewUrls = [];

    function updateInput() {
        if (!input) return;

        const dataTransfer = new DataTransfer();

        selectedFiles.forEach(file => dataTransfer.items.add(file));

        input.files = dataTransfer.files;
    }

    function renderPreviews() {
        if (!previewGrid || !addMoreBtn || !uploadLabel) return;

        previewUrls.forEach(url => URL.revokeObjectURL(url));
        previewUrls = [];

        previewGrid.innerHTML = "";

        selectedFiles.forEach(function (file, index) {

            const item = document.createElement("div");
            item.className = "preview-item";

            const img = document.createElement("img");
            const imageUrl = URL.createObjectURL(file);

            previewUrls.push(imageUrl);
            img.src = imageUrl;

            const removeBtn = document.createElement("button");
            removeBtn.type = "button";
            removeBtn.className = "remove-preview-btn";
            removeBtn.textContent = "×";

            removeBtn.addEventListener("click", function () {
                selectedFiles.splice(index, 1);
                updateInput();
                renderPreviews();
            });

            item.appendChild(img);
            item.appendChild(removeBtn);
            previewGrid.appendChild(item);
        });

        addMoreBtn.style.display = selectedFiles.length > 0 ? "block" : "none";
        uploadLabel.style.display = selectedFiles.length > 0 ? "none" : "flex";
    }

    if (input && previewGrid && addMoreBtn && uploadLabel) {

        input.addEventListener("change", function () {

            const newFiles = Array.from(input.files || []);

            selectedFiles = selectedFiles.concat(newFiles);

            updateInput();
            renderPreviews();

            input.value = "";
        });

        addMoreBtn.addEventListener("click", function () {
            input.click();
        });
    }


    // =====================================
    // 6. Add Item Form Validation
    // =====================================

    const sellForm = document.getElementById("sell-direct-form");

    if (sellForm) {

        sellForm.setAttribute("novalidate", "novalidate");

        function validateField(field) {

            const errorElement = sellForm.querySelector(
                `[data-valmsg-for="${field.name}"]`
            );

            let valid = true;
            let errorMessage = "";
            const value = field.value.trim();

            const requiredMessage = field.getAttribute("data-val-required");

            if (requiredMessage && value === "") {
                valid = false;
                errorMessage = requiredMessage;
            }

            const regexPattern = field.getAttribute("data-val-regex-pattern");

            if (valid && value !== "" && regexPattern) {
                const regex = new RegExp(regexPattern);

                if (!regex.test(value)) {
                    valid = false;
                    errorMessage =
                        field.getAttribute("data-val-regex") ||
                        "Please enter a valid value.";
                }
            }

            const min = field.getAttribute("data-val-range-min");
            const max = field.getAttribute("data-val-range-max");

            if (valid && value !== "" && min !== null && max !== null) {
                const numberValue = Number(value);

                if (
                    isNaN(numberValue) ||
                    numberValue < Number(min) ||
                    numberValue > Number(max)
                ) {
                    valid = false;
                    errorMessage =
                        field.getAttribute("data-val-range") ||
                        "Please enter a valid value.";
                }
            }

            if (valid && value !== "" && field.getAttribute("data-val-number")) {
                if (isNaN(Number(value))) {
                    valid = false;
                    errorMessage = field.getAttribute("data-val-number");
                }
            }

            if (errorElement) {
                errorElement.textContent = valid ? "" : errorMessage;
            }

            field.style.border = valid ? "" : "1px solid red";

            return valid;
        }

        const fields = sellForm.querySelectorAll(
            "input[data-val='true'], select[data-val='true'], textarea[data-val='true']"
        );

        fields.forEach(function (field) {

            if (field.type === "file") return;

            field.addEventListener("input", () => validateField(field));
            field.addEventListener("change", () => validateField(field));
        });

        sellForm.addEventListener("submit", function (event) {

            let isValid = true;

            fields.forEach(function (field) {
                if (field.type !== "file" && !validateField(field)) {
                    isValid = false;
                }
            });

            if (selectedFiles.length === 0) {
                isValid = false;

                if (photosError) {
                    photosError.textContent = "Please upload at least one photo.";
                }

                if (uploadBox) {
                    uploadBox.style.border = "1px solid red";
                }
            } else {
                updateInput();
            }

            if (!isValid) {
                event.preventDefault();
                event.stopPropagation();
            }
        });
    }

});


document.addEventListener("DOMContentLoaded", function () {

    const modal = document.getElementById("listing-confirm-modal");

    if (!modal) return;

    const title = document.getElementById("listing-confirm-title");
    const message = document.getElementById("listing-confirm-message");
    const icon = document.getElementById("listing-confirm-icon");

    const confirmBtn = document.getElementById("listing-confirm-submit");
    const cancelBtn = document.getElementById("listing-confirm-cancel");
    const closeBtn = document.getElementById("listing-confirm-close");

    let pendingForm = null;

    const approvedForms = new WeakSet();

    document.querySelectorAll("form[data-listing-confirm]")
        .forEach(function (form) {

            form.addEventListener("submit", function (event) {

                if (approvedForms.has(form)) {
                    approvedForms.delete(form);
                    return;
                }

                event.preventDefault();

                pendingForm = form;

                const action = form.dataset.listingConfirm;
                const isDelete = action === "delete";

                modal.classList.toggle("is-delete", isDelete);

                if (isDelete) {

                    title.textContent = "Delete Listing?";

                    message.textContent =
                        "Are you sure you want to delete this listing? It will be removed from your active listings.";

                    icon.innerHTML = '<i class="bi bi-trash3"></i>';

                    confirmBtn.textContent = "Delete Listing";

                } else {

                    title.textContent = "Mark as Sold?";

                    message.textContent =
                        "Are you sure this equipment has been sold? It will be moved to your sales history.";

                    icon.innerHTML = '<i class="bi bi-check2-circle"></i>';

                    confirmBtn.textContent = "Confirm Sold";
                }

                modal.showModal();
                cancelBtn.focus();
            });
        });

    confirmBtn.addEventListener("click", function () {

        if (!pendingForm) return;

        const form = pendingForm;

        pendingForm = null;

        modal.close();

        approvedForms.add(form);

        form.requestSubmit();
    });

    cancelBtn.addEventListener("click", function () {
        modal.close();
    });

    closeBtn.addEventListener("click", function () {
        modal.close();
    });

    modal.addEventListener("close", function () {
        pendingForm = null;
    });

    modal.addEventListener("click", function (event) {

        if (event.target !== modal) return;

        const rect = modal.getBoundingClientRect();

        const outside =
            event.clientX < rect.left ||
            event.clientX > rect.right ||
            event.clientY < rect.top ||
            event.clientY > rect.bottom;

        if (outside) {
            modal.close();
        }
    });

});

document.addEventListener("DOMContentLoaded", function () {

    const toast = document.getElementById("equipment-toast");

    if (!toast) return;

    let isClosing = false;

    function closeToast() {

        if (isClosing) return;

        isClosing = true;

        toast.classList.add("is-hiding");

        setTimeout(function () {
            toast.remove();
        }, 350);
    }

    const timer = setTimeout(closeToast, 3000);

    toast.querySelector(".equipment-toast-close")
        ?.addEventListener("click", function () {

            clearTimeout(timer);
            closeToast();
        });

});

document.addEventListener("DOMContentLoaded", function () {

    const toast = document.getElementById("payment-toast");

    if (!toast) return;

    let isClosing = false;

    function closePaymentToast() {
        if (isClosing) return;

        isClosing = true;
        toast.classList.add("is-hiding");

        setTimeout(function () {
            toast.remove();
        }, 350);
    }

    const timer = setTimeout(closePaymentToast, 3000);

    toast.querySelector(".payment-toast-close")
        ?.addEventListener("click", function () {
            clearTimeout(timer);
            closePaymentToast();
        });
});