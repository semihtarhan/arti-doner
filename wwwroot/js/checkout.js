// Artı Döner — checkout masa seçimi
(function () {
    "use strict";

    var toggle = document.getElementById("wants-table");
    var panel = document.getElementById("reservation-panel");
    var tableInput = document.getElementById("table-number");
    var guestInput = document.getElementById("guest-count");
    var label = document.getElementById("selected-table-label");

    if (!toggle || !panel) {
        return;
    }

    function updateLabel() {
        var value = tableInput ? tableInput.value : "";
        if (label) {
            label.textContent = value ? "Masa " + value : "—";
        }
    }

    function clampGuest(value) {
        var min = guestInput ? parseInt(guestInput.min || "1", 10) : 1;
        var max = guestInput ? parseInt(guestInput.max || "4", 10) : 4;

        if (isNaN(value)) {
            return min;
        }

        return Math.max(min, Math.min(max, value));
    }

    toggle.addEventListener("change", function () {
        panel.hidden = !toggle.checked;

        if (!toggle.checked) {
            if (tableInput) {
                tableInput.value = "";
            }
            if (guestInput) {
                guestInput.value = guestInput.min || "1";
            }
            document.querySelectorAll(".table-spot.is-selected").forEach(function (spot) {
                spot.classList.remove("is-selected");
            });
            updateLabel();
        }
    });

    document.querySelectorAll(".table-spot").forEach(function (spot) {
        spot.addEventListener("click", function () {
            if (spot.dataset.occupied === "true" || spot.disabled) {
                return;
            }

            document.querySelectorAll(".table-spot.is-selected").forEach(function (other) {
                other.classList.remove("is-selected");
            });

            spot.classList.add("is-selected");

            if (tableInput) {
                tableInput.value = spot.dataset.table;
            }

            updateLabel();
        });
    });

    var guestTimer = null;

    document.querySelectorAll("[data-guest-step]").forEach(function (button) {
        button.addEventListener("click", function () {
            if (!guestInput) {
                return;
            }

            var current = parseInt(guestInput.value, 10);
            var next = clampGuest(current + parseInt(button.dataset.guestStep, 10));

            guestInput.value = String(next);

            // Hızlı tıklamalarda işlem yağmurunu önlemek için 500 ms bekle.
            if (guestTimer) {
                window.clearTimeout(guestTimer);
            }

            guestTimer = window.setTimeout(function () {
                guestInput.dispatchEvent(new Event("change", { bubbles: true }));
            }, 500);
        });
    });

    if (guestInput) {
        guestInput.addEventListener("change", function () {
            guestInput.value = String(clampGuest(parseInt(guestInput.value, 10)));
        });
    }

    var form = document.getElementById("checkout-form");
    if (form) {
        form.addEventListener("submit", function (event) {
            if (!toggle.checked) {
                return;
            }

            if (!tableInput || !tableInput.value) {
                event.preventDefault();
                alert("Lütfen krokiden bir masa seçin.");
                return;
            }

            if (!guestInput || !guestInput.value) {
                event.preventDefault();
                alert("Lütfen kişi sayısını seçin.");
            }
        });
    }

    updateLabel();
})();
