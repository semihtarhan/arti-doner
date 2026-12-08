// Artı Döner — KVKK metnini sonuna kadar okumadan onay verilemez
(function () {
    "use strict";

    var form = document.getElementById("kvkk-form");
    var reader = document.getElementById("kvkk-reader");
    var endMarker = document.getElementById("kvkk-end");
    var accept = document.getElementById("kvkk-accept");
    var submit = document.getElementById("kvkk-submit");
    var hidden = document.getElementById("kvkk-read-to-end");
    var progress = document.getElementById("kvkk-progress");

    if (!form || !reader || !accept || !submit || !hidden) {
        return;
    }

    var alreadyRead = form.dataset.alreadyRead === "true";
    var reachedEnd = alreadyRead;

    function updateProgress() {
        var scrollable = reader.scrollHeight - reader.clientHeight;
        var percent = scrollable <= 0
            ? 100
            : Math.min(100, Math.round((reader.scrollTop / scrollable) * 100));

        if (progress) {
            progress.textContent = reachedEnd ? "Metin okundu ✓" : "Okunuyor… %" + percent;
            progress.classList.toggle("is-done", reachedEnd);
        }
    }

    function markRead() {
        if (reachedEnd) {
            return;
        }

        reachedEnd = true;
        hidden.value = "1";
        accept.disabled = false;
        updateProgress();

        if (accept) {
            accept.focus({ preventScroll: true });
        }
    }

    function checkPosition() {
        // İçerik kutudan kısaysa (büyük ekran) doğrudan okunmuş sayılır.
        var atEnd = reader.scrollTop + reader.clientHeight >= reader.scrollHeight - 8;

        if (atEnd || alreadyRead) {
            markRead();
        } else {
            updateProgress();
        }
    }

    reader.addEventListener("scroll", checkPosition, { passive: true });
    window.addEventListener("resize", checkPosition);

    if ("IntersectionObserver" in window && endMarker) {
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    markRead();
                }
            });
        }, { root: reader, threshold: 0.9 });

        observer.observe(endMarker);
    }

    function syncSubmit() {
        submit.disabled = !(accept.checked && reachedEnd);
    }

    accept.addEventListener("change", syncSubmit);

    form.addEventListener("submit", function (event) {
        if (!reachedEnd) {
            event.preventDefault();
            checkPosition();
            return;
        }

        if (!accept.checked) {
            event.preventDefault();
            accept.focus();
        }
    });

    syncSubmit();
    updateProgress();
    checkPosition();
})();
