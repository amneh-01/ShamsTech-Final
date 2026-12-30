document.addEventListener("DOMContentLoaded", function () {
    const tabs = {
        Customer: document.getElementById("tab-client"),
        EnergyCompany: document.getElementById("tab-company"),
        Supplier: document.getElementById("tab-supply")
    };
    const wraps = {
        Customer: document.getElementById("client-signup-wrap"),
        EnergyCompany: document.getElementById("company-signup-wrap"),
        Supplier: document.getElementById("supply-signup-wrap")
    };
    function showRole(role) {
        Object.keys(wraps).forEach(function (key) {
            if (wraps[key]) wraps[key].style.display = key === role ? "block" : "none";
            if (tabs[key]) tabs[key].classList.toggle("active", key === role);
        });
    }
    const roleMap = { company: "EnergyCompany", supply: "Supplier", client: "Customer" };
    const selectedRole = document.body.dataset.selectedRole;
    const queryRole = new URLSearchParams(window.location.search).get("role");
    showRole(roleMap[queryRole] || selectedRole || "Customer");
    Object.keys(tabs).forEach(function (role) {
        if (tabs[role]) tabs[role].addEventListener("click", function () { showRole(role); });
    });
    function bindLicensePicker(inputId, uploadId, selectedId, nameId, removeId) {
        const input = document.getElementById(inputId);
        const uploadBox = document.getElementById(uploadId);
        const selectedFile = document.getElementById(selectedId);
        const fileName = document.getElementById(nameId);
        const removeButton = document.getElementById(removeId);

        if (!input || !uploadBox || !selectedFile || !fileName || !removeButton) return;

        input.addEventListener("change", function () {
            if (!input.files || input.files.length === 0) return;
            fileName.textContent = input.files[0].name;
            fileName.title = input.files[0].name;
            uploadBox.hidden = true;
            selectedFile.hidden = false;
        });

        removeButton.addEventListener("click", function () {
            input.value = "";
            selectedFile.hidden = true;
            uploadBox.hidden = false;
            input.dispatchEvent(new Event("change", { bubbles: true }));
        });
    }

    bindLicensePicker("company-license", "company-license-upload", "company-license-selected", "company-license-name", "company-license-remove");
    bindLicensePicker("supply-license", "supply-license-upload", "supply-license-selected", "supply-license-name", "supply-license-remove");
});
