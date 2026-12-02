(function khoiTaoLuyenNghe() {
    var panel = document.getElementById("dictation");
    if (!panel) {
        return;
    }

    var form = document.getElementById("dictation-form");
    var sentences = JSON.parse(panel.dataset.sentences);
    var dsDaHoanThanh = JSON.parse(panel.dataset.completed);
    var tongSoCau = sentences.length;
    var index = Number(panel.dataset.sentencePosition) - 1;
    var previous = document.getElementById("previous-sentence");
    var btnNext = document.getElementById("next-sentence");
    var nextHint = document.getElementById("next-sentence-hint");
    var position = document.getElementById("sentence-position");
    var completionBadge = document.getElementById("sentence-completed");
    var progress = document.getElementById("lesson-progress");
    var answer = document.getElementById("transcriptInput");
    var check = document.getElementById("check-transcript");
    var result = document.getElementById("transcript-result");
    var feedback = document.getElementById("dictation-feedback");
    var words = document.getElementById("transcript-words");
    var reveal = document.getElementById("show-transcript");
    var transcript = document.getElementById("current-transcript");
    var fullTranscriptTabItem = document.getElementById("transcript-tab-item");
    var fullTranscriptTab = document.getElementById("transcript-tab");
    var fullTranscriptPanel = document.getElementById("transcript");
    var fullTranscriptList = document.getElementById("full-transcript-list");
    var ratingPosition = document.getElementById("rating-sentence-position");
    var audioPlayer = document.getElementById("audioPlayer");
    var play = document.getElementById("play-sentence");
    var replay = document.getElementById("replay-sentence");
    var rate = document.getElementById("playback-rate");
    var audioMessage = document.getElementById("audio-message");
    var frame = 0;
    var ctrlAlone = false;
    var pending = false;
    var transcriptRequest = null;

    function capNhatTrangThaiNutNext() {
        var cauDaHoanThanh = dsDaHoanThanh.includes(sentences[index].Id);
        completionBadge.hidden = !cauDaHoanThanh;
        btnNext.disabled = !cauDaHoanThanh || pending || index === tongSoCau - 1;
        nextHint.hidden = cauDaHoanThanh;
        if (cauDaHoanThanh) {
            btnNext.removeAttribute("aria-describedby");
        } else {
            btnNext.setAttribute("aria-describedby", nextHint.id);
        }
    }

    function capNhatTrangThaiFullTranscript() {
        var baiDaHoanThanh = dsDaHoanThanh.length >= tongSoCau && tongSoCau > 0;
        var daMo = baiDaHoanThanh && fullTranscriptList.children.length === tongSoCau;
        fullTranscriptTabItem.classList.toggle("d-none", !daMo);
        fullTranscriptTab.disabled = !daMo;
        fullTranscriptPanel.classList.toggle("d-none", !daMo);
    }

    function hienThiToanVan(toanVan) {
        if (Object.keys(toanVan).length !== tongSoCau) {
            return;
        }
        var danhSach = document.createDocumentFragment();
        var dsMaCau = [];
        for (var i = 0; i < tongSoCau; i++) {
            var maCau = sentences[i].Id;
            if (typeof toanVan[maCau] !== "string") {
                return;
            }
            var item = document.createElement("li");
            item.textContent = toanVan[maCau];
            danhSach.appendChild(item);
            dsMaCau.push(maCau);
        }

        // Toàn văn từ máy chủ cũng xác nhận các câu đã làm đúng ở tab khác.
        dsDaHoanThanh = dsMaCau;
        fullTranscriptList.replaceChildren(danhSach);
    }

    function updateNavigation() {
        position.textContent = "Sentence " + (index + 1) + " / " + tongSoCau;
        previous.disabled = pending || index === 0;
        capNhatTrangThaiNutNext();
    }

    function nextSentence() {
        if (!dsDaHoanThanh.includes(sentences[index].Id)) {
            return;
        }
        if (!pending && index < tongSoCau - 1) {
            showSentence(index + 1);
        }
    }

    function hideTranscript() {
        if (transcriptRequest) {
            transcriptRequest.abort();
            transcriptRequest = null;
            reveal.disabled = false;
        }
        reveal.textContent = "Show Transcript";
        reveal.setAttribute("aria-expanded", "false");
        transcript.hidden = true;
    }

    function showSentence(newIndex) {
        if (audioPlayer) {
            audioPlayer.pause();
            audioMessage.hidden = true;
        }
        index = newIndex;
        form.elements.maCau.value = sentences[index].Id;
        // Giữ vị trí câu khi gửi phần đánh giá bài học.
        ratingPosition.value = index + 1;
        answer.value = "";
        result.hidden = true;
        hideTranscript();
        updateNavigation();
        answer.focus();
    }

    async function toggleTranscript() {
        if (!transcript.hidden) {
            hideTranscript();
            return;
        }
        if (transcriptRequest) {
            return;
        }

        var url = new URL(reveal.dataset.url, window.location.href);
        url.searchParams.set("maCau", sentences[index].Id);
        var request = new AbortController();
        transcriptRequest = request;
        reveal.disabled = true;
        try {
            var response = await fetch(url, { signal: request.signal });
            if (!response.ok || response.redirected) {
                throw new Error();
            }
            var data = await response.json();
            if (transcriptRequest !== request) {
                return;
            }
            transcript.textContent = data.text;
            transcript.hidden = false;
            reveal.textContent = "Hide Transcript";
            reveal.setAttribute("aria-expanded", "true");
        } catch (error) {
            if (transcriptRequest === request) {
                paintResult("The transcript could not be loaded. Please try again.", false, []);
            }
        } finally {
            if (transcriptRequest === request) {
                transcriptRequest = null;
                reveal.disabled = false;
            }
        }
    }

    function showAudioError(message) {
        audioMessage.textContent = message;
        audioMessage.hidden = false;
    }

    function stopAtEnd() {
        // Dừng ở mốc cuối phụ đề, kể cả khi người học đổi tốc độ.
        var endTime = sentences[index].End;
        if (!audioPlayer.paused && !audioPlayer.seeking && audioPlayer.currentTime >= endTime) {
            audioPlayer.pause();
            audioPlayer.currentTime = endTime;
        }
    }

    function watchPlayback() {
        stopAtEnd();
        if (!audioPlayer.paused) {
            frame = requestAnimationFrame(watchPlayback);
        }
    }

    function showPlayState() {
        var playing = !audioPlayer.paused;
        var nhanNutPhat = play.querySelector("span");
        if (playing) {
            nhanNutPhat.textContent = "Pause";
        } else {
            nhanNutPhat.textContent = "Play";
        }
        play.querySelector("i").classList.toggle("bi-pause-fill", playing);
        play.querySelector("i").classList.toggle("bi-play-fill", !playing);
        cancelAnimationFrame(frame);
        if (playing) {
            frame = requestAnimationFrame(watchPlayback);
        }
    }

    async function playFromStart() {
        var sentence = sentences[index];
        audioMessage.hidden = true;
        if (!Number.isFinite(sentence.Start) || !Number.isFinite(sentence.End) || sentence.Start < 0
            || sentence.Start >= sentence.End || sentence.Start >= audioPlayer.duration) {
            showAudioError("The audio segment for this sentence is unavailable.");
            return;
        }

        try {
            audioPlayer.currentTime = sentence.Start;
            await audioPlayer.play();
        } catch (error) {
            if (error.name !== "AbortError") {
                showAudioError("The audio could not be played. Please try again.");
            }
        }
    }

    function togglePlayback() {
        if (audioPlayer.paused) {
            playFromStart();
        } else {
            audioPlayer.pause();
        }
    }

    function handleShortcutStart(event) {
        if (event.key === "Control") {
            if (!event.repeat && !event.altKey && !event.shiftKey && !event.metaKey) {
                ctrlAlone = true;
            }
        } else {
            ctrlAlone = false;
        }
    }

    function handleShortcutEnd(event) {
        if (event.key === "Control" && ctrlAlone && panel.classList.contains("active")) {
            ctrlAlone = false;
            playFromStart();
        }
    }

    function paintResult(message, isCorrect, comparison) {
        feedback.textContent = message;
        feedback.classList.toggle("text-warning", isCorrect);
        words.replaceChildren();

        for (var i = 0; i < comparison.length; i++) {
            var word = comparison[i];
            var item = document.createElement("li");
            item.classList.add("transcript-word");
            if (word.status === "correct") {
                item.classList.add("transcript-word-correct");
                item.textContent = "✓ " + word.expected;
            } else {
                item.classList.add("transcript-word-error");
                if (word.status === "missing") {
                    item.textContent = "Missing: " + word.expected;
                } else if (word.status === "extra") {
                    item.textContent = "Extra: " + word.actual;
                } else {
                    item.textContent = word.actual + " → " + word.expected;
                }
            }
            words.appendChild(item);
        }
        words.hidden = comparison.length === 0;
        result.hidden = false;
    }

    async function checkTranscript(event) {
        event.preventDefault();
        if (pending) {
            return;
        }
        var maCauGui = form.elements.maCau.value;
        if (!/^[0-9]+$/.test(maCauGui) || Number(maCauGui) < 1 || Number(maCauGui) > 2147483647) {
            paintResult("This sentence has an invalid identifier. Reload the lesson and try again.", false, []);
            return;
        }
        if (answer.value.trim().length === 0) {
            paintResult("Enter what you hear before checking your answer.", false, []);
            answer.focus();
            return;
        }
        if (answer.value.length > answer.maxLength || /[\u0000\uFFFD]/u.test(answer.value)) {
            paintResult("Enter a valid transcript of up to " + answer.maxLength + " characters.", false, []);
            answer.focus();
            return;
        }

        var body = new URLSearchParams(new FormData(form));
        pending = true;
        check.disabled = true;
        updateNavigation();

        // Gửi nguyên văn để máy chủ chuẩn hóa dấu câu và trả kết quả chấm.
        try {
            var response = await fetch(form.action, { method: "POST", body: body });
            if (response.redirected || response.status === 401 || response.status === 403) {
                paintResult("Your session has ended. Log in again to check your answer.", false, []);
                return;
            }
            var data = {};
            var loaiNoiDung = response.headers.get("content-type");
            if (loaiNoiDung !== null && loaiNoiDung.includes("application/json")) {
                data = await response.json();
            }
            if (!response.ok) {
                var thongBaoLoi = data.message;
                if (!thongBaoLoi) {
                    thongBaoLoi = "Your answer could not be checked. Please reload the lesson and try again.";
                }
                paintResult(thongBaoLoi, false, []);
                return;
            }

            var maCau = sentences[index].Id;
            if ((data.isCorrect === true || data.sentenceCompleted === true) && !dsDaHoanThanh.includes(maCau)) {
                dsDaHoanThanh.push(maCau);
            }
            if (data.fullTranscript) {
                hienThiToanVan(data.fullTranscript);
            }
            capNhatTrangThaiFullTranscript();
            var percent = data.progress.toLocaleString("en", { maximumFractionDigits: 2 });
            progress.textContent = data.completedCount + " / " + tongSoCau + " sentences completed (" + percent + "%)";
            var message = "Some words need another listen.";
            if (data.isCorrect === true) {
                if (data.pointsAwarded > 0) {
                    message = "Correct! +1 point";
                } else {
                    message = "Correct!";
                }
            }
            paintResult(message, data.isCorrect, data.words);
        } catch (error) {
            paintResult("Your answer could not be checked. Please try again.", false, []);
        } finally {
            pending = false;
            check.disabled = false;
            updateNavigation();
        }
    }

    capNhatTrangThaiFullTranscript();
    if (!form) {
        return;
    }

    if (audioPlayer) {
        play.addEventListener("click", togglePlayback);
        replay.addEventListener("click", playFromStart);
        rate.addEventListener("change", function doiTocDoPhat() {
            audioPlayer.playbackRate = Number(rate.value);
        });
        audioPlayer.addEventListener("play", showPlayState);
        audioPlayer.addEventListener("pause", showPlayState);
        audioPlayer.addEventListener("ended", showPlayState);
        audioPlayer.addEventListener("timeupdate", stopAtEnd);
        audioPlayer.addEventListener("error", function thongBaoLoiTaiAudio() {
            showAudioError("The audio could not be loaded. Please reload the lesson and try again.");
        });
        document.getElementById("dictation-tab").addEventListener("hide.bs.tab", function dungPhatKhiDoiTab() {
            audioPlayer.pause();
        });
        document.addEventListener("keydown", handleShortcutStart);
        document.addEventListener("keyup", handleShortcutEnd);
        window.addEventListener("blur", function boTrangThaiPhimTat() {
            ctrlAlone = false;
        });
    }

    previous.addEventListener("click", function veCauTruoc() {
        if (!pending && index > 0) {
            showSentence(index - 1);
        }
    });
    btnNext.addEventListener("click", nextSentence);
    reveal.addEventListener("click", toggleTranscript);
    form.noValidate = true;
    form.addEventListener("submit", checkTranscript);
    updateNavigation();
})();
