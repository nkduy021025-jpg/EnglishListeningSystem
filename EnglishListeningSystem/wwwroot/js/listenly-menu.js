(function khoiTaoFocusMenu() {
    var nutMenuTheoModal = new WeakMap();

    function ganNutMenuChoModal(event) {
        var nutMo = event.relatedTarget;
        if (nutMo === null || typeof nutMo === "undefined") {
            return;
        }

        var menu = nutMo.closest(".listenly-hamburger-menu");
        var nutMenu;
        if (menu) {
            nutMenu = document.getElementById(menu.getAttribute("aria-labelledby"));
        } else {
            var modalTruoc = nutMo.closest(".modal");
            nutMenu = nutMenuTheoModal.get(modalTruoc);
        }

        if (!nutMenu) {
            return;
        }

        var modal = event.target;
        nutMenuTheoModal.set(modal, nutMenu);
        function traFocusVeMenu() {
            nutMenuTheoModal.delete(modal);
            // Giữ vị trí focus khi chuyển từ Login sang Register.
            if (!document.querySelector(".modal.show")) {
                nutMenu.focus();
            }
        }
        modal.addEventListener("hidden.bs.modal", traFocusVeMenu, { once: true });
    }

    document.addEventListener("show.bs.modal", ganNutMenuChoModal);
})();
