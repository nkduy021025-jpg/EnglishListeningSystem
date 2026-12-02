(function khoiTaoNgheThuBaiHoc() {
    const audioPlayer = document.getElementById("audioPlayer");
    const loiNgheThu = document.getElementById("loi-nghe-thu");
    const nutHuy = document.getElementById("huy-bai-hoc");
    const formHuy = document.getElementById("form-huy-bai-hoc");
    const formXacNhan = document.getElementById("form-xac-nhan-bai");
    let thoiGianKetThuc = null;
    let khungHinh = 0;
    let lanPhat = 0;

    function dungTheoDoiDoan() {
        thoiGianKetThuc = null;
        window.cancelAnimationFrame(khungHinh);
    }

    function kiemTraKetThuc() {
        if (thoiGianKetThuc !== null && !audioPlayer.seeking && audioPlayer.currentTime >= thoiGianKetThuc) {
            const mocDung = thoiGianKetThuc;
            audioPlayer.pause();
            dungTheoDoiDoan();
            audioPlayer.currentTime = mocDung;
        }
    }

    function theoDoiDoan() {
        kiemTraKetThuc();
        if (thoiGianKetThuc !== null && !audioPlayer.paused) {
            khungHinh = window.requestAnimationFrame(theoDoiDoan);
        }
    }

    function phatDoan(event) {
        const nutPhat = event.currentTarget;
        const batDau = nutPhat.dataset.start;
        const ketThuc = nutPhat.dataset.end;
        lanPhat++;
        const yeuCauPhat = lanPhat;
        loiNgheThu.textContent = "";
        dungTheoDoiDoan();

        if (!khoangThoiGianHopLe(batDau, ketThuc)) {
            audioPlayer.pause();
            loiNgheThu.textContent = "The clip must start at or after zero and end after it starts.";
            return;
        }

        const thoiGianBatDau = Number(batDau);
        if (Number.isFinite(audioPlayer.duration) && thoiGianBatDau >= audioPlayer.duration) {
            audioPlayer.pause();
            loiNgheThu.textContent = "This question starts after the audio ends.";
            return;
        }

        // SRT và bộ phát đều dùng thời gian tính theo giây.
        thoiGianKetThuc = Number(ketThuc);
        audioPlayer.currentTime = thoiGianBatDau;
        audioPlayer.play().then(function batDauTheoDoi() {
            if (yeuCauPhat === lanPhat) {
                theoDoiDoan();
            }
        }).catch(function thongBaoLoiPhat() {
            if (yeuCauPhat === lanPhat && thoiGianKetThuc !== null) {
                dungTheoDoiDoan();
                loiNgheThu.textContent = "This clip could not be played. Please try again.";
            }
        });
    }

    function suaTranscript(event) {
        const nutSua = event.currentTarget;
        const transcript = document.getElementById(nutSua.dataset.editTranscript);
        const nhanNut = nutSua.querySelector("span");

        if (transcript.readOnly) {
            transcript.readOnly = false;
            transcript.required = true;
            nhanNut.textContent = "Done";
            transcript.focus();
            return;
        }

        const noiDung = noiDungCoDauCham(transcript.value);
        transcript.setCustomValidity(loiTranscript(transcript, noiDung));
        if (transcript.reportValidity()) {
            transcript.value = noiDung;
            transcript.required = false;
            transcript.readOnly = true;
            nhanNut.textContent = "Edit";
        }
    }

    function noiDungCoDauCham(giaTri) {
        const noiDung = giaTri.trim();
        if (noiDung.length > 0 && !noiDung.endsWith(".")) {
            return noiDung + ".";
        }

        return noiDung;
    }

    function loiTranscript(truong, noiDung) {
        if (noiDung.length === 0 || noiDung.length > truong.maxLength || /[\u0000\uFFFD]/u.test(noiDung)) {
            return "Enter a valid transcript of up to " + truong.maxLength + " characters, including the final period.";
        }

        return "";
    }

    function khoangThoiGianHopLe(batDau, ketThuc) {
        const mauSoGiay = /^(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?$/;
        const giayBatDau = Number(batDau);
        const giayKetThuc = Number(ketThuc);
        return mauSoGiay.test(batDau) && mauSoGiay.test(ketThuc) && Number.isFinite(giayBatDau)
            && Number.isFinite(giayKetThuc) && giayBatDau >= 0 && giayKetThuc > giayBatDau;
    }

    function kiemTraXacNhan(event) {
        loiNgheThu.textContent = "";
        const cacCau = formXacNhan.querySelectorAll("textarea");
        for (let i = 0; i < cacCau.length; i++) {
            const transcript = cacCau[i];
            const tenNhom = "cauNghe[" + i + "]";
            const thuTu = formXacNhan.elements[tenNhom + ".ThuTuCau"].value;
            const batDau = formXacNhan.elements[tenNhom + ".ThoiGianBatDau"].value;
            const ketThuc = formXacNhan.elements[tenNhom + ".ThoiGianKetThuc"].value;
            if (!/^[0-9]+$/.test(thuTu) || Number(thuTu) !== i + 1 || !khoangThoiGianHopLe(batDau, ketThuc)) {
                event.preventDefault();
                loiNgheThu.textContent = "Invalid question order or time range. Check the subtitle file and upload it again.";
                loiNgheThu.focus();
                return;
            }

            const loi = loiTranscript(transcript, noiDungCoDauCham(transcript.value));
            if (loi.length > 0) {
                event.preventDefault();
                if (transcript.readOnly) {
                    cacNutSua[i].click();
                }
                transcript.setCustomValidity(loi);
                transcript.reportValidity();
                return;
            }
        }
    }

    function huyBanNhap(event) {
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
            return;
        }

        event.preventDefault();
        dungTheoDoiDoan();
        // Giải phóng tệp âm thanh trước khi gửi yêu cầu hủy.
        audioPlayer.pause();
        audioPlayer.removeAttribute("src");
        audioPlayer.load();
        formHuy.requestSubmit();
    }

    function xoaLoiTranscript(event) {
        event.currentTarget.setCustomValidity("");
    }

    const cacNutPhat = document.querySelectorAll("[data-play-clip]");
    for (let i = 0; i < cacNutPhat.length; i++) {
        cacNutPhat[i].addEventListener("click", phatDoan);
    }

    const cacNutSua = document.querySelectorAll("[data-edit-transcript]");
    for (let i = 0; i < cacNutSua.length; i++) {
        const nutSua = cacNutSua[i];
        nutSua.addEventListener("click", suaTranscript);
        const transcript = document.getElementById(nutSua.dataset.editTranscript);
        transcript.addEventListener("input", xoaLoiTranscript);
    }
    audioPlayer.addEventListener("timeupdate", kiemTraKetThuc);
    audioPlayer.addEventListener("pause", function dungTheoDoiKhiTamDung() {
        if (audioPlayer.paused) {
            dungTheoDoiDoan();
        }
    });
    audioPlayer.addEventListener("ended", dungTheoDoiDoan);
    audioPlayer.addEventListener("error", function thongBaoLoiTaiBanNgheThu() {
        dungTheoDoiDoan();
        loiNgheThu.textContent = "The audio preview could not be loaded.";
    });
    nutHuy.addEventListener("click", huyBanNhap);
    formXacNhan.noValidate = true;
    formXacNhan.addEventListener("submit", kiemTraXacNhan);
})();
