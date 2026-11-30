(function () {
    function ganDuLieuModal(modal, tenKhoa, nutChuyenModal) {
        modal.addEventListener("show.bs.modal", function (event) {
            var nutMoModal = event.relatedTarget;
            if (!nutMoModal || !nutMoModal.dataset || !nutMoModal.dataset[tenKhoa]) {
                event.preventDefault();
                return;
            }

            // Giữ mã tài khoản hoặc mã yêu cầu khi mở đúng hộp thoại.
            var taiKhoan = nutMoModal.dataset;
            var cacOMa = modal.querySelectorAll('input[name="id"]');
            for (var i = 0; i < cacOMa.length; i++) {
                cacOMa[i].value = taiKhoan[tenKhoa];
            }

            var cacMucThongTin = modal.querySelectorAll("[data-thong-tin]");
            for (var j = 0; j < cacMucThongTin.length; j++) {
                var muc = cacMucThongTin[j];
                muc.textContent = taiKhoan[muc.dataset.thongTin] || "";
            }

            if (nutChuyenModal) {
                nutChuyenModal.dataset.yeuCauId = taiKhoan.yeuCauId;
                nutChuyenModal.dataset.hoTen = taiKhoan.hoTen;
            }
        });
    }

    ganDuLieuModal(document.getElementById("modalKhoaTaiKhoan"), "maTk");
    ganDuLieuModal(document.getElementById("modalChiTietGiangVien"), "yeuCauId",
        document.getElementById("nutKhongDuyetGiangVien"));
    ganDuLieuModal(document.getElementById("modalXacNhanHuyYeuCau"), "yeuCauId");

    var boLocVaiTro = document.getElementById("accountRoleFilter");
    boLocVaiTro.addEventListener("change", function () {
        boLocVaiTro.form.requestSubmit();
    });

    var modalXoaTaiKhoan = document.getElementById("modalDeleteAccount");
    var nutMoModalXoa = null;

    function moModalXoaTaiKhoan(maTK, tenDangNhap, vaiTro) {
        document.getElementById("deleteMaTK").value = maTK;
        document.getElementById("deleteAccountName").textContent = tenDangNhap;
        document.getElementById("deleteAccountRole").textContent = vaiTro;
        bootstrap.Modal.getOrCreateInstance(modalXoaTaiKhoan).show();
    }

    var cacNutXoa = document.querySelectorAll("[data-xoa-tai-khoan]");
    for (var i = 0; i < cacNutXoa.length; i++) {
        cacNutXoa[i].addEventListener("click", function () {
            nutMoModalXoa = this;
            moModalXoaTaiKhoan(this.dataset.maTk, this.dataset.tenDangNhap, this.dataset.vaiTro);
        });
    }

    // Đặt focus vào Cancel và trả về đúng nút mở khi đóng hộp thoại.
    modalXoaTaiKhoan.addEventListener("shown.bs.modal", function () {
        modalXoaTaiKhoan.querySelector('[data-bs-dismiss="modal"]').focus();
    });
    modalXoaTaiKhoan.addEventListener("hidden.bs.modal", function () {
        if (nutMoModalXoa) {
            nutMoModalXoa.focus();
        }
    });
})();
