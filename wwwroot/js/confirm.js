// Artı Döner — özel onay penceresi
// Kullanım: <form data-confirm="Mesaj" data-confirm-title="Başlık"> veya
//           <button data-confirm="Mesaj"> ...
(function () {
    "use strict";

    var overlay = document.getElementById("confirm-overlay");
    if (!overlay) {
        return;
    }

    var titleEl = document.getElementById("confirm-title");
    var messageEl = document.getElementById("confirm-message");
    var iconEl = document.getElementById("confirm-icon");
    var okButton = document.getElementById("confirm-ok");
    var cancelButton = document.getElementById("confirm-cancel");

    var pendingElement = null;
    var pendingForm = null;
    var lastFocus = null;
    var bypass = false;

    function open(element, form, message, title, tone, okLabel) {
        pendingElement = element;
        pendingForm = form;
        lastFocus = document.activeElement;

        var effectiveTone = tone || "danger";

        titleEl.textContent = title || "Emin misiniz?";
        messageEl.textContent = message || "Bu işlem geri alınamaz.";
        iconEl.textContent = effectiveTone === "danger" ? "!" : "?";
        iconEl.className = "confirm-icon confirm-icon-" + effectiveTone;
        okButton.textContent = okLabel || "Onayla";
        okButton.className = "btn-mini " + (effectiveTone === "danger" ? "btn-mini-danger" : "btn-mini-primary");

        overlay.hidden = false;
        document.body.classList.add("confirm-open");
        okButton.focus();
    }

    function close() {
        overlay.hidden = true;
        document.body.classList.remove("confirm-open");
        pendingElement = null;
        pendingForm = null;

        if (lastFocus && typeof lastFocus.focus === "function") {
            lastFocus.focus();
        }
    }

    function confirmPending() {
        var form = pendingForm;
        var element = pendingElement;

        close();

        if (form) {
            bypass = true;
            if (form.requestSubmit) {
                form.requestSubmit();
            } else {
                form.submit();
            }
            bypass = false;
            return;
        }

        if (element && element.tagName === "A" && element.href) {
            window.location.href = element.href;
        }
    }

    okButton.addEventListener("click", confirmPending);
    cancelButton.addEventListener("click", close);

    overlay.addEventListener("click", function (event) {
        if (event.target === overlay) {
            close();
        }
    });

    document.addEventListener("keydown", function (event) {
        if (overlay.hidden) {
            return;
        }

        if (event.key === "Escape") {
            close();
        } else if (event.key === "Enter") {
            event.preventDefault();
            confirmPending();
        }
    });

    // Formlar
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (bypass) {
                return;
            }

            event.preventDefault();
            open(form, form, form.dataset.confirm, form.dataset.confirmTitle,
                form.dataset.confirmTone, form.dataset.confirmOk);
        });
    });

    // Bağlantılar ve düğmeler
    document.querySelectorAll("a[data-confirm], button[data-confirm]").forEach(function (element) {
        element.addEventListener("click", function (event) {
            if (element.tagName === "BUTTON" && element.type === "submit" && element.form) {
                // Form üzerinden yönetilir.
                return;
            }

            event.preventDefault();
            open(element, null, element.dataset.confirm, element.dataset.confirmTitle,
                element.dataset.confirmTone, element.dataset.confirmOk);
        });
    });

})();
