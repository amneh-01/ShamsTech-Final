document.addEventListener("DOMContentLoaded", function () {

    // =====================================
    // 1. FORGOT PASSWORD MODAL
    // =====================================

    const modal = document.getElementById("forgot-password-modal");

    const forgotButtons = document.querySelectorAll("[data-open-forgot]");

    const closeButton = document.getElementById("forgot-modal-close");
    const cancelButton = document.getElementById("forgot-cancel-btn");
    const doneButton = document.getElementById("forgot-done-btn");

    const formStep = document.getElementById("forgot-form-step");
    const successStep = document.getElementById("forgot-success-step");

    const forgotForm = document.getElementById("forgot-password-form");
    const emailInput = document.getElementById("forgot-email-input");

    const sentEmailDisplay = document.getElementById(
        "forgot-sent-email-display"
    );

    const sendButton = document.getElementById("forgot-ok-btn");

    if (!modal || !forgotForm || !emailInput ||
        !formStep || !successStep || !sendButton) {
        return;
    }

    function openModal() {
        modal.classList.add("open");
        modal.setAttribute("aria-hidden", "false");

        formStep.style.display = "block";
        successStep.style.display = "none";

        forgotForm.reset();
        emailInput.focus();
    }

    function closeModal() {
        modal.classList.remove("open");
        modal.setAttribute("aria-hidden", "true");
    }

    forgotButtons.forEach(function (button) {
        button.addEventListener("click", function (event) {
            event.preventDefault();
            openModal();
        });
    });

    if (closeButton) {
        closeButton.addEventListener("click", closeModal);
    }

    if (cancelButton) {
        cancelButton.addEventListener("click", closeModal);
    }

    if (doneButton) {
        doneButton.addEventListener("click", closeModal);
    }

    modal.addEventListener("click", function (event) {
        if (event.target === modal) {
            closeModal();
        }
    });

    // =====================================
    // 2. SEND RESET PASSWORD EMAIL
    // =====================================

    forgotForm.addEventListener("submit", async function (event) {

        event.preventDefault();

        const email = emailInput.value.trim();

        if (email === "" || !emailInput.validity.valid) {
            emailInput.focus();
            return;
        }

        sendButton.disabled = true;

        try {

            const response = await fetch(forgotForm.action, {
                method: "POST",
                body: new FormData(forgotForm)
            });

            const result = await response.json();

            if (!response.ok || !result.success) {
                alert(result.message ||
                    "Something went wrong. Please try again.");
                return;
            }

            if (sentEmailDisplay) {
                sentEmailDisplay.textContent = email;
            }

            formStep.style.display = "none";
            successStep.style.display = "block";

        }
        catch (error) {

            console.error("Forgot Password Error:", error);

            alert("Something went wrong. Please try again.");

        }
        finally {

            sendButton.disabled = false;

        }

    });

});

// Show / hide login password
document.addEventListener("DOMContentLoaded", function () {
    const passwordInput = document.getElementById("login-pass");
    const toggleButton = document.getElementById("toggle-login-password");

    if (!passwordInput || !toggleButton) return;

    const icon = toggleButton.querySelector("use");

    toggleButton.addEventListener("click", function () {
        const isHidden = passwordInput.type === "password";

        passwordInput.type = isHidden ? "text" : "password";

        icon.setAttribute(
            "href",
            isHidden ? "#i-eye-off" : "#i-eye"
        );

        toggleButton.setAttribute(
            "aria-label",
            isHidden ? "Hide password" : "Show password"
        );

        toggleButton.setAttribute(
            "aria-pressed",
            String(isHidden)
        );
    });
});