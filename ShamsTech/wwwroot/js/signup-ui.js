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
    const companyLicense = document.getElementById("company-license");
    const supplyLicense = document.getElementById("supply-license");
    const companyLabel = document.getElementById("license-label-text");
    if (companyLicense && companyLabel) companyLicense.addEventListener("change", function () {
        if (companyLicense.files.length > 0) companyLabel.textContent = "Selected: " + companyLicense.files[0].name;
    });
    if (supplyLicense) supplyLicense.addEventListener("change", function () {
        const label = document.getElementById("supply-license-label-text");
        if (label && supplyLicense.files.length > 0) label.textContent = "Selected: " + supplyLicense.files[0].name;
    });
});
