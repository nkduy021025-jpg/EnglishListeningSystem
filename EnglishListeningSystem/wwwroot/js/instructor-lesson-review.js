(function () {
    const audioPlayer = document.getElementById("audioPlayer");
    const loiNgheThu = document.getElementById("loi-nghe-thu");
    const nutHuy = document.getElementById("huy-bai-hoc");
    const formHuy = document.getElementById("form-huy-bai-hoc");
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
        const thoiGianBatDau = Number(nutPhat.dataset.start);
        const yeuCauPhat = ++lanPhat;
        loiNgheThu.textContent = "";
        dungTheoDoiDoan();

        if (Number.isFinite(audioPlayer.duration) && thoiGianBatDau >= audioPlayer.duration) {
            audioPlayer.pause();
            loiNgheThu.textContent = "This question starts after the audio ends.";
            return;
        }

        // SRT và bộ phát đều dùng thời gian tính theo giây.
        thoiGianKetThuc = Number(nutPhat.dataset.end);
        audioPlayer.currentTime = thoiGianBatDau;
        audioPlayer.play().then(function () {
            if (yeuCauPhat === lanPhat) {
                theoDoiDoan();
            }
        }).catch(function () {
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

        // Giữ dấu chấm cuối câu khi giảng viên hoàn tất chỉnh sửa.
        const noiDung = transcript.value.trim();
        transcript.value = noiDung;
        if (noiDung && !noiDung.endsWith(".")) {
            if (noiDung.length >= transcript.maxLength) {
                transcript.setCustomValidity("Leave room for the final period.");
            } else {
                transcript.value += ".";
            }
        }

        if (transcript.reportValidity()) {
            transcript.readOnly = true;
            nhanNut.textContent = "Edit";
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

    document.querySelectorAll("[data-play-clip]").forEach(function (nutPhat) {
        nutPhat.addEventListener("click", phatDoan);
    });
    document.querySelectorAll("[data-edit-transcript]").forEach(function (nutSua) {
        nutSua.addEventListener("click", suaTranscript);
        const transcript = document.getElementById(nutSua.dataset.editTranscript);
        transcript.addEventListener("input", function () {
            transcript.setCustomValidity("");
        });
    });
    audioPlayer.addEventListener("timeupdate", kiemTraKetThuc);
    audioPlayer.addEventListener("pause", function () {
        if (audioPlayer.paused) {
            dungTheoDoiDoan();
        }
    });
    audioPlayer.addEventListener("ended", dungTheoDoiDoan);
    audioPlayer.addEventListener("error", function () {
        dungTheoDoiDoan();
        loiNgheThu.textContent = "The audio preview could not be loaded.";
    });
    nutHuy.addEventListener("click", huyBanNhap);
})();
