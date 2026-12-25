// Simple client-side validation using plain JavaScript 
// Server-side validation in the ViewModels and AccountController remains required.

document.addEventListener("DOMContentLoaded", function () {
    const forms = document.querySelectorAll("form.auth-form");

    forms.forEach(function (form) {
        // We show messages under fields ourselves instead of browser popups.
        form.setAttribute("novalidate", "novalidate");

        const inputs = form.querySelectorAll("input:not([type='hidden']), select, textarea");

        form.addEventListener("submit", function (event) {
            let formIsValid = true;

            inputs.forEach(function (input) {
                if (input.disabled) {
                    return;
                }

                const errorMessage = validateInput(input, form);
                showError(input, errorMessage);

                if (errorMessage !== "") {
                    formIsValid = false;
                }
            });

            if (!formIsValid) {
                event.preventDefault();

                const firstInvalidInput = form.querySelector(".input-validation-error");
                if (firstInvalidInput) {
                    firstInvalidInput.focus();
                }
            }
        });

        inputs.forEach(function (input) {
            input.addEventListener("input", function () {
                showError(input, validateInput(input, form));
            });

            input.addEventListener("change", function () {
                showError(input, validateInput(input, form));
            });
             
            input.addEventListener("blur", function () {
                showError(input, validateInput(input, form));
            });
        });
    });

    function validateInput(input, form) {
        const value = input.type === "file" ? "" : input.value.trim();
        const fieldName = input.name;
        const isCompanyForm = form.querySelector("input[name='Role'][value='EnergyCompany'], input[name='Role'][value='Supplier']") !== null;

        const isRequired = input.required || (input.type === "file" && isCompanyForm);

        if (isRequired && input.type !== "file" && value === "") {
            return "This field is required.";
        }

        if (isRequired && input.type === "file" && input.files.length === 0) {
            return "Please select the required file.";
        }

        if (fieldName === "Governorate" && value === "") {
            return "Please select your governorate.";
        }

        if (value === "" && input.type !== "file") {
            return "";
        }

        if (fieldName === "Email") {
            const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
            if (!emailPattern.test(value)) {
                return "Please enter a valid email address.";
            }
        }

        if (fieldName === "PhoneNumber") {
            const digits = value.replace(/\D/g, "");
            const isJordanianMobile = /^07[789]\d{7}$/.test(digits) || /^9627[789]\d{7}$/.test(digits);

            if (!isJordanianMobile) {
                return "Enter a valid Jordanian mobile number, e.g. 0791234567 or +962791234567.";
            }
        }

        if (fieldName === "FullName" || fieldName === "CompanyName") {
            if (value.length < 2) {
                return "Please enter at least 2 characters.";
            }

            if (fieldName === "FullName" && value.length > 100) {
                return "Name cannot exceed 100 characters.";
            }

            if (fieldName === "CompanyName" && value.length > 150) {
                return "Company name cannot exceed 150 characters.";
            }
        }

        if (fieldName === "RegistrationNumber" && value.length > 50) {
            return "Registration number cannot exceed 50 characters.";
        }

        const isRegisterForm = form.id.includes("signup");

        if (fieldName === "Password" && isRegisterForm) {
            if (value.length < 8) {
                return "Password must be at least 8 characters.";
            }

            if (!/[A-Za-z]/.test(value) || !/[^A-Za-z0-9\s]/.test(value)) {
                return "Password must contain at least one letter and one symbol.";
            }
        }

        if (fieldName === "ConfirmPassword" && isRegisterForm) {
            const passwordInput = form.querySelector("input[name='Password']");
            if (passwordInput && value !== passwordInput.value) {
                return "Passwords do not match.";
            }
        }

        if (input.type === "file" && input.files.length > 0) {
            const file = input.files[0];
            const allowedExtensions = ["pdf", "jpg", "jpeg", "png"];
            const extension = file.name.split(".").pop().toLowerCase();
            const maximumSize = 5 * 1024 * 1024;

            if (!allowedExtensions.includes(extension)) {
                return "Only PDF, JPG and PNG files are allowed.";
            }

            if (file.size === 0 || file.size > maximumSize) {
                return "The file must be 5 MB or smaller.";
            }
        }

        return "";
    }

    function showError(input, message) {
        const form = input.closest("form");
        const fieldError = form.querySelector("[data-valmsg-for='" + input.name + "']");

        if (fieldError) {
            fieldError.textContent = message;
        }

        if (message !== "") {
            input.classList.add("input-validation-error");
            input.setAttribute("aria-invalid", "true");
        } else {
            input.classList.remove("input-validation-error");
            input.removeAttribute("aria-invalid");
        }
    }
});
