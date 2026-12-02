(function khoiTaoQuanLyChuDe() {
    var modalSuaTopic = document.getElementById("modalEditTopic");
    var modalXoaTopic = document.getElementById("modalDeleteTopic");
    var oTenChuDe = document.getElementById("editTenDM");

    function moModal(modal, nutMo, mucNhanFocus) {
        // Trả focus về nút đã mở modal khi người dùng đóng hộp thoại.
        modal.addEventListener("shown.bs.modal", function datFocusTrongModal() {
            mucNhanFocus.focus();
        }, { once: true });
        modal.addEventListener("hidden.bs.modal", function traFocusVeNutMo() {
            nutMo.focus();
        }, { once: true });

        bootstrap.Modal.getOrCreateInstance(modal).show(nutMo);
    }

    function moModalSuaTopic(maDM, tenDM, moTa, nutMo) {
        document.getElementById("editMaDM").value = maDM;
        oTenChuDe.value = tenDM;
        document.getElementById("editMoTa").value = moTa || "";
        moModal(modalSuaTopic, nutMo, oTenChuDe);
    }

    function moModalXoaTopic(maDM, tenDM, nutMo) {
        document.getElementById("deleteMaDM").value = maDM;
        document.getElementById("deleteTenDM").textContent = tenDM;
        moModal(modalXoaTopic, nutMo, modalXoaTopic.querySelector('[data-bs-dismiss="modal"]'));
    }

    var cacNutSua = document.querySelectorAll("[data-sua-topic]");
    for (var i = 0; i < cacNutSua.length; i++) {
        cacNutSua[i].addEventListener("click", function chonChuDeCanSua() {
            moModalSuaTopic(this.dataset.maDm, this.dataset.tenDm, this.dataset.moTa, this);
        });
    }

    var cacNutXoa = document.querySelectorAll("[data-xoa-topic]");
    for (var i = 0; i < cacNutXoa.length; i++) {
        cacNutXoa[i].addEventListener("click", function chonChuDeCanXoa() {
            moModalXoaTopic(this.dataset.maDm, this.dataset.tenDm, this);
        });
    }
})();
