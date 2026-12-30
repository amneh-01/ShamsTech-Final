document.addEventListener("DOMContentLoaded", function () {

    const photoInput = document.getElementById("ai-photo-input");
    const uploadBox = document.getElementById("ai-upload-box");
    const previewWrap = document.getElementById("ai-photo-preview-wrap");
    const thumbImg = document.getElementById("ai-photo-thumb-img");
    const fileName = document.getElementById("ai-photo-filename");
    const removeBtn = document.getElementById("ai-photo-remove-btn");
    const photoError = document.getElementById("ai-photo-error");

    const startAiBtn = document.getElementById("start-ai-btn");
    const aiBtnText = document.getElementById("ai-btn-text");

    const resultSection = document.getElementById("analysis-result");

    let analysisData = null;
    let previewUrl = null;
    let isAnalyzing = false;

    const defaultBtnText = "AI Diagnosis";

    // Reset previous analysis
    function resetAnalysis() {

        analysisData = null;

        resultSection.style.display = "none";

        aiBtnText.textContent = defaultBtnText;
        startAiBtn.disabled = false;

        photoError.style.display = "none";
    }

    // Show error
    function showError(message) {

        photoError.textContent = message;
        photoError.style.display = "block";
    }




    // Preview selected photo
    function showPhoto(file) {

        if (!file) return;

        resetAnalysis();

        const allowedTypes = [
            "image/jpeg",
            "image/png"
        ];

        if (!allowedTypes.includes(file.type)) {

            photoInput.value = "";

            showError("Please select a JPG or PNG image.");

            return;
        }

        if (file.size > 5 * 1024 * 1024) {

            photoInput.value = "";

            showError("Image size must not exceed 5 MB.");

            return;
        }

        if (previewUrl) {
            URL.revokeObjectURL(previewUrl);
        }

        previewUrl = URL.createObjectURL(file);

        thumbImg.src = previewUrl;
        fileName.textContent = file.name;

        previewWrap.style.display = "flex";
        uploadBox.style.display = "none";
    }

    // Select image
    photoInput.addEventListener("change", function () {

        if (isAnalyzing) return;

        if (photoInput.files.length > 0) {
            showPhoto(photoInput.files[0]);
        }
    });

    // Remove image
    removeBtn.addEventListener("click", function () {

        if (isAnalyzing) return;

        photoInput.value = "";

        if (previewUrl) {
            URL.revokeObjectURL(previewUrl);
            previewUrl = null;
        }

        thumbImg.removeAttribute("src");

        previewWrap.style.display = "none";
        uploadBox.style.display = "flex";

        resetAnalysis();
    });

    // Drag and drop
    uploadBox.addEventListener("dragover", function (e) {

        e.preventDefault();
        uploadBox.classList.add("drag-over");
    });

    uploadBox.addEventListener("dragleave", function (e) {

        e.preventDefault();
        uploadBox.classList.remove("drag-over");
    });

    uploadBox.addEventListener("drop", function (e) {

        e.preventDefault();

        uploadBox.classList.remove("drag-over");

        if (isAnalyzing) return;

        const files = e.dataTransfer.files;

        if (files.length !== 1) {

            showError("Please upload one image only.");

            return;
        }

        const dataTransfer = new DataTransfer();

        dataTransfer.items.add(files[0]);

        photoInput.files = dataTransfer.files;

        showPhoto(files[0]);
    });

    // Display AI result
    function showAnalysis(data) {

        document.getElementById("ai-brand").textContent =
            "Brand: " + (data.brand || "Unknown");

        document.getElementById("ai-model").textContent =
            "Model: " + (data.model || "Unknown");

        document.getElementById("ai-error-code").textContent =
            "Error Code: " + (data.errorCode || "Not detected");

        document.getElementById("ai-diagnosis-text").textContent =
            data.diagnosis || "No diagnosis available.";

        resultSection.style.display = "block";

        resultSection.scrollIntoView({
            behavior: "smooth",
            block: "nearest"
        });
    }

    // Main button
    startAiBtn.addEventListener("click", async function () {

        if (isAnalyzing) return;

        const file = photoInput.files[0];

        if (!file) {

            showError("Please add a photo of the inverter first.");

            return;
        }

        // Second click: Request Maintenance
        if (analysisData) {

            try {

                startAiBtn.disabled = true;

                aiBtnText.textContent = "Opening Form...";

                photoError.style.display = "none";

                const draft = {
                    analysis: [
                        "AI Inverter Diagnosis",
                        "",
                        `Brand: ${analysisData.brand || "Unknown"}`,
                        `Model: ${analysisData.model || "Unknown"}`,
                        `Error Code: ${analysisData.errorCode || "Not detected"}`,
                        "",
                        "Diagnosis:",
                        analysisData.diagnosis || "No diagnosis available."
                    ].join("\n"),

                    photo: file
                };

                if (typeof MaintenanceDraft === "undefined") {
                    throw new Error(
                        "maintenance-draft.js is not loaded."
                    );
                }

                await MaintenanceDraft.save(draft);

                window.location.href =
                    "/Customer/RequestSolar?service=maintenance&ai=true";

            } catch (error) {

                console.error(
                    "Maintenance draft save failed:",
                    error
                );

                showError(
                    error.message || "Unable to save the diagnosis. Please try again."
                );

                startAiBtn.disabled = false;

                aiBtnText.textContent = "Request Maintenance";
            }

            return;
        }

        // First click: AI Diagnosis
        const token = document.querySelector(
            'input[name="__RequestVerificationToken"]'
        );

        if (!token) {

            showError("Security token is missing.");

            return;
        }

        const formData = new FormData();

        formData.append("inverterPhoto", file);

        formData.append(
            "__RequestVerificationToken",
            token.value
        );

        try {

            isAnalyzing = true;

            startAiBtn.disabled = true;
            removeBtn.disabled = true;

            aiBtnText.textContent = "Analyzing Image...";

            photoError.style.display = "none";
            resultSection.style.display = "none";

            const response = await fetch("/Customer/AIDiagnosis", {

                method: "POST",
                body: formData
            });

            if (!response.ok) {
                throw new Error("AI diagnosis request failed.");
            }

            const data = await response.json();

            if (!data.success) {

                showError(
                    data.message || "Unable to analyze this image."
                );

                aiBtnText.textContent = defaultBtnText;

                return;
            }

            analysisData = data;

            showAnalysis(data);

            // Same button changes its action
            aiBtnText.textContent = "Request Maintenance";

        } catch (error) {

            console.error("AI diagnosis failed:", error);

            analysisData = null;

            showError(
                "An error occurred during analysis. Please try again."
            );

            aiBtnText.textContent = defaultBtnText;

        } finally {

            isAnalyzing = false;

            startAiBtn.disabled = false;
            removeBtn.disabled = false;
        }
    });
});