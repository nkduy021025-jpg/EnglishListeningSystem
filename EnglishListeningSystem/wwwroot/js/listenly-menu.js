(function () {
    var nutMenuTheoModal = new WeakMap();

    document.addEventListener("show.bs.modal", function (event) {
        var nutMo = event.relatedTarget;
        var menu = nutMo?.closest(".listenly-hamburger-menu");
        var nutMenu = menu
            ? document.getElementById(menu.getAttribute("aria-labelledby"))
            : nutMenuTheoModal.get(nutMo?.closest(".modal"));

        if (!nutMenu) {
            return;
        }

        var modal = event.target;
        nutMenuTheoModal.set(modal, nutMenu);
        modal.addEventListener("hidden.bs.modal", function () {
            nutMenuTheoModal.delete(modal);
            // Giữ vị trí focus khi chuyển từ Login sang Register.
            if (!document.querySelector(".modal.show")) {
                nutMenu.focus();
            }
        }, { once: true });
    });
})();
