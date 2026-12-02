(function khoiTaoKiemTraBieuMau() {
    function loiTep(truong) {
        const tep = truong.files[0];
        if (tep === undefined) {
            return "";
        }

        const duoi = truong.accept.toLowerCase();
        const gioiHan = Number(truong.dataset.maxBytes);
        if (!tep.name.toLowerCase().endsWith(duoi) || tep.size <= 0 || tep.size > gioiHan) {
            return truong.dataset.fileError;
        }

        return "";
    }

    function loiTruong(truong) {
        let giaTri = truong.value;
        if (truong.hasAttribute("data-trim-value")) {
            giaTri = giaTri.trim();
        }

        if (truong.required && giaTri.trim().length === 0) {
            return "Complete this field.";
        }
        if (giaTri.includes("\u0000") || giaTri.includes("\uFFFD")) {
            return "Remove the invalid character from this field.";
        }
        if (truong.validity.badInput) {
            return "Enter a valid value.";
        }
        if (giaTri.length > 0 && Number.isInteger(truong.minLength) && giaTri.length < truong.minLength) {
            return "Enter at least " + truong.minLength + " characters.";
        }
        if (Number.isInteger(truong.maxLength) && truong.maxLength >= 0 && giaTri.length > truong.maxLength) {
            return "Enter no more than " + truong.maxLength + " characters.";
        }
        if (truong.dataset.emailPattern !== undefined && giaTri.length > 0) {
            if (truong.hasAttribute("data-username-or-email") && !giaTri.includes("@")) {
                const mauTen = new RegExp("^(?:" + truong.dataset.usernamePattern + ")$", "u");
                if (giaTri.length > 50 || !mauTen.test(giaTri)) {
                    return "Enter a valid username or email address.";
                }
                return "";
            }
            const mauEmail = new RegExp("^(?:" + truong.dataset.emailPattern + ")$", "u");
            if (!mauEmail.test(giaTri) || truong.validity.typeMismatch) {
                return "Enter a valid email address.";
            }
        }
        if (truong.pattern && giaTri.length > 0) {
            const mau = new RegExp("^(?:" + truong.pattern + ")$", "u");
            if (!mau.test(giaTri)) {
                return truong.title;
            }
        }
        if (truong.dataset.matchField !== undefined) {
            const matKhau = document.getElementById(truong.dataset.matchField);
            if (giaTri !== matKhau.value) {
                return "Your passwords don't match.";
            }
        }
        if (truong.type === "file") {
            return loiTep(truong);
        }

        return "";
    }

    function kiemTraKhiGui(event) {
        const form = event.currentTarget;
        for (const truong of form.elements) {
            if (truong.willValidate && truong.type !== "submit" && truong.type !== "button") {
                truong.setCustomValidity(loiTruong(truong));
            }
        }

        if (!form.reportValidity()) {
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    }

    function xoaLoiKhiNhap(event) {
        if (event.target.willValidate) {
            event.target.setCustomValidity("");
        }
    }

    const cacForm = document.querySelectorAll("form[data-check-input]");
    for (const form of cacForm) {
        // Khi có JS, báo lỗi tiếng Anh và kiểm tra cả giá trị được điền sẵn.
        form.noValidate = true;
        form.addEventListener("submit", kiemTraKhiGui, true);
        form.addEventListener("input", xoaLoiKhiNhap);
        form.addEventListener("change", xoaLoiKhiNhap);
    }
})();
