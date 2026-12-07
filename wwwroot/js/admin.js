// Artı Döner — esnaf paneli yeni sipariş bildirimi
(function () {
    "use strict";

    var toggle = document.getElementById("notify-toggle");
    var audio = document.getElementById("notify-sound");
    var pill = document.getElementById("notify-pill");

    if (!audio) {
        return;
    }

    var storageKey = "artidoner.admin.sound";
    var baselineId = null;
    var pollUrl = "/Admin/Notifications";
    var timer = null;

    function soundEnabled() {
        return window.localStorage.getItem(storageKey) !== "off";
    }

    function updateToggle() {
        if (!toggle) {
            return;
        }

        var enabled = soundEnabled();
        toggle.textContent = enabled ? "🔔 Bildirim sesi açık" : "🔕 Bildirim sesi kapalı";
        toggle.classList.toggle("is-on", enabled);
        toggle.setAttribute("aria-pressed", enabled ? "true" : "false");
    }

    function playSound() {
        audio.currentTime = 0;
        var promise = audio.play();

        if (promise && typeof promise.catch === "function") {
            promise.catch(function () {
                // Tarayıcı otomatik oynatmayı engelledi; kullanıcı bir kez tıklayınca çalışır.
            });
        }
    }

    function showBanner(code) {
        var banner = document.getElementById("new-order-banner");

        if (!banner) {
            banner = document.createElement("div");
            banner.id = "new-order-banner";
            banner.className = "new-order-banner";
            document.body.appendChild(banner);
        }

        banner.innerHTML = "";

        var text = document.createElement("span");
        text.textContent = code
            ? "🔔 Yeni sipariş geldi: " + code
            : "🔔 Yeni sipariş geldi";
        banner.appendChild(text);

        var link = document.createElement("a");
        link.href = "/Admin/Orders?status=Received";
        link.textContent = "Siparişleri gör";
        banner.appendChild(link);

        var close = document.createElement("button");
        close.type = "button";
        close.textContent = "×";
        close.setAttribute("aria-label", "Kapat");
        close.addEventListener("click", function () {
            banner.remove();
        });
        banner.appendChild(close);

        window.setTimeout(function () {
            if (banner.parentNode) {
                banner.remove();
            }
        }, 15000);
    }

    function poll() {
        if (document.hidden) {
            return;
        }

        fetch(pollUrl, { headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (response) {
                return response.ok ? response.json() : Promise.reject(response);
            })
            .then(function (data) {
                if (pill) {
                    pill.textContent = String(data.count);
                    pill.hidden = data.count === 0;
                }

                if (baselineId === null) {
                    baselineId = data.latestOrderId;
                    return;
                }

                if (data.latestOrderId > baselineId) {
                    baselineId = data.latestOrderId;

                    if (soundEnabled()) {
                        playSound();
                    }

                    showBanner(data.latestCode);
                } else if (data.latestOrderId < baselineId) {
                    baselineId = data.latestOrderId;
                }
            })
            .catch(function () {
                // Sessizce yoksay, sonraki turda tekrar denenir.
            });
    }

    if (toggle) {
        updateToggle();

        toggle.addEventListener("click", function () {
            var next = soundEnabled() ? "off" : "on";
            window.localStorage.setItem(storageKey, next);
            updateToggle();

            if (next === "on") {
                playSound();
            }
        });
    }

    poll();
    timer = window.setInterval(poll, 15000);

    document.addEventListener("visibilitychange", function () {
        if (!document.hidden) {
            poll();
        }
    });
})();
