(function khoiTaoLocLichSu() {
    var filters = document.getElementById("history-filters");
    var buttons = filters.querySelectorAll("[data-history-filter]");
    var rows = document.querySelectorAll("[data-history-status]");
    var noMatches = document.getElementById("history-no-matches");
    var filterResult = document.getElementById("history-filter-result");

    function locLichSu(trangThai) {
        var soBaiHienThi = 0;

        // Giữ thứ tự bài học và đánh lại số cho các dòng đang hiển thị.
        for (var i = 0; i < rows.length; i++) {
            var row = rows[i];
            var hienThi = trangThai === "all" || row.dataset.historyStatus === trangThai;
            row.hidden = !hienThi;
            if (hienThi) {
                soBaiHienThi++;
                row.querySelector("[data-history-row-number]").textContent = soBaiHienThi;
            }
        }

        for (var i = 0; i < buttons.length; i++) {
            var button = buttons[i];
            var dangChon = button.dataset.historyFilter === trangThai;
            button.classList.toggle("active", dangChon);
            button.setAttribute("aria-pressed", String(dangChon));
        }

        noMatches.hidden = soBaiHienThi > 0;
        if (soBaiHienThi === 1) {
            filterResult.textContent = "1 lesson shown.";
        } else {
            filterResult.textContent = soBaiHienThi + " lessons shown.";
        }
    }

    for (var i = 0; i < buttons.length; i++) {
        buttons[i].addEventListener("click", function chonBoLoc() {
            locLichSu(this.dataset.historyFilter);
        });
    }

    filters.classList.remove("d-none");
    filters.classList.add("d-flex");
})();
