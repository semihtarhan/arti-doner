// Artı Döner — checkout masa seçimi
(function () {
    "use strict";

    var toggle = document.getElementById("wants-table");
    var panel = document.getElementById("reservation-panel");
    var tableInput = document.getElementById("table-number");
    var guestSelect = document.getElementById("guest-count");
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

    toggle.addEventListener("change", function () {
        panel.hidden = !toggle.checked;

        if (!toggle.checked) {
            if (tableInput) {
                tableInput.value = "";
            }
            if (guestSelect) {
                guestSelect.value = "";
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

    var form = document.getElementById("checkout-form");
    if (form) {
        form.addEventListener("submit", function (event) {
            if (toggle.checked) {
                if (!tableInput || !tableInput.value) {
                    event.preventDefault();
                    alert("Lütfen krokiden bir masa seçin.");
                    return;
                }
                if (!guestSelect || !guestSelect.value) {
                    event.preventDefault();
                    alert("Lütfen kişi sayısını seçin.");
                }
            }
        });
    }

    updateLabel();
})();
