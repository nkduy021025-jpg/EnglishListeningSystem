(function khoiTaoModalXoaBaiHoc() {
    const modalXoa = document.getElementById("modalXoaBaiHoc");

    function dienFormXoa(event) {
        const nutXoa = event.relatedTarget;
        if (!nutXoa || !nutXoa.dataset.maBai) {
            event.preventDefault();
            return;
        }

        document.getElementById("xoa-ma-bai").value = nutXoa.dataset.maBai;
        document.getElementById("xoa-ten-bai").textContent = nutXoa.dataset.ten;
    }

    modalXoa.addEventListener("show.bs.modal", dienFormXoa);
})();
