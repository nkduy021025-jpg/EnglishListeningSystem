(function khoiTaoDanhGiaBaiHoc() {
    const form = document.getElementById("lesson-rating-form");
    const rating = form.elements.soSao;
    const picker = document.getElementById("rating-stars");
    const stars = picker.querySelectorAll("button");
    const error = document.getElementById("rating-selection-error");

    // Khi rời chuột, hiển thị lại số sao đã chọn.
    function paintStars(score) {
        for (let i = 0; i < stars.length; i++) {
            const star = stars[i];
            const filled = Number(star.dataset.rating) <= score;
            const icon = star.querySelector("i");
            icon.classList.toggle("bi-star-fill", filled);
            icon.classList.toggle("bi-star", !filled);
        }
    }

    function xemTruocSoSao(event) {
        paintStars(Number(event.currentTarget.dataset.rating));
    }

    function chonSoSao(event) {
        const star = event.currentTarget;
        rating.value = star.dataset.rating;
        for (let i = 0; i < stars.length; i++) {
            const button = stars[i];
            button.setAttribute("aria-pressed", String(button === star));
        }
        paintStars(Number(rating.value));
        error.hidden = true;
    }

    function hienSoSaoDaChon() {
        paintStars(Number(rating.value));
    }

    function kiemTraDanhGia(event) {
        if (!/^[1-5]$/.test(rating.value)) {
            event.preventDefault();
            error.hidden = false;
            stars[0].focus();
        }
    }

    for (let i = 0; i < stars.length; i++) {
        const star = stars[i];
        star.addEventListener("mouseenter", xemTruocSoSao);
        star.addEventListener("click", chonSoSao);
    }
    picker.addEventListener("mouseleave", hienSoSaoDaChon);
    form.addEventListener("submit", kiemTraDanhGia);
})();
