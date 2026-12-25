document.addEventListener("DOMContentLoaded", function () {

    // Product Gallery
    const mainImage = document.getElementById("mainProductImage");
    const thumbnails = document.querySelectorAll(".equipment-thumb");

    thumbnails.forEach(button => {
        button.addEventListener("click", function () {
            if (mainImage && this.dataset.image) {
                mainImage.src = this.dataset.image;
            }

            thumbnails.forEach(btn => {
                btn.classList.remove("active");
            });

            this.classList.add("active");
        });
    });

    // Seller Modal
    const modal = document.getElementById("sellerModal");
    const openBtn = document.getElementById("openSellerModal");
    const closeBtn = document.getElementById("closeSellerModal");

    if (!(modal instanceof HTMLDialogElement)) return;

    openBtn?.addEventListener("click", function () {
        if (!modal.open) {
            modal.showModal();
        }
    });

    closeBtn?.addEventListener("click", function () {
        modal.close();
    });

    // Close when clicking outside the popup
    modal.addEventListener("click", function (event) {
        if (event.target === modal) {
            const rect = modal.getBoundingClientRect();

            if (
                event.clientX < rect.left ||
                event.clientX > rect.right ||
                event.clientY < rect.top ||
                event.clientY > rect.bottom
            ) {
                modal.close();
            }
        }
    });

});