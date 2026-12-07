// Artı Döner — sepet etkileşimleri
(function () {
    "use strict";

    function getToastStack() {
        var stack = document.getElementById("ad-toast-stack");

        if (!stack) {
            stack = document.createElement("div");
            stack.className = "ad-toast-stack";
            stack.id = "ad-toast-stack";
            stack.setAttribute("aria-live", "polite");
            document.body.appendChild(stack);
        }

        return stack;
    }

    function showToast(message, options) {
        var toastStack = getToastStack();

        options = options || {};

        var toast = document.createElement("div");
        toast.className = "ad-toast " + (options.tone ? "ad-toast-" + options.tone : "ad-toast-success");
        toast.setAttribute("role", "status");

        var text = document.createElement("span");
        text.className = "ad-toast-text";
        text.textContent = message;
        toast.appendChild(text);

        if (options.linkHref) {
            var link = document.createElement("a");
            link.className = "ad-toast-link";
            link.href = options.linkHref;
            link.textContent = options.linkText || "Sepetim";
            toast.appendChild(link);
        }

        var close = document.createElement("button");
        close.type = "button";
        close.className = "ad-toast-close";
        close.setAttribute("aria-label", "Kapat");
        close.textContent = "×";
        close.addEventListener("click", function () {
            removeToast(toast);
        });
        toast.appendChild(close);

        toastStack.appendChild(toast);

        // Küçük bir gecikmeyle görünür yap; geçiş animasyonu çalışır.
        window.setTimeout(function () {
            toast.classList.add("is-visible");
        }, 20);

        window.setTimeout(function () {
            removeToast(toast);
        }, options.duration || 6000);
    }

    function removeToast(toast) {
        if (!toast || toast.classList.contains("is-leaving")) {
            return;
        }

        toast.classList.add("is-leaving");

        window.setTimeout(function () {
            toast.remove();
        }, 220);
    }

    function setCartBadge(count) {
        var cartLink = document.querySelector(".cart-link");
        if (!cartLink) {
            return;
        }

        var badge = cartLink.querySelector(".cart-badge");

        if (count > 0) {
            if (!badge) {
                badge = document.createElement("span");
                badge.className = "cart-badge";
                cartLink.appendChild(badge);
            }
            badge.textContent = String(count);
        } else if (badge) {
            badge.remove();
        }
    }

    // Ürün ekleme formlarını AJAX ile gönder: sayfa yenilenmez, sağ altta bildirim çıkar.
    document.querySelectorAll("form.add-form").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (!window.fetch) {
                return;
            }

            event.preventDefault();

            var button = form.querySelector("button[type=submit]");
            if (button) {
                button.disabled = true;
            }

            fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "X-Requested-With": "XMLHttpRequest"
                }
            })
                .then(function (response) {
                    return response.ok ? response.json() : Promise.reject(response);
                })
                .then(function (data) {
                    if (!data.ok) {
                        showToast(data.message || "Ürün sepete eklenemedi.", { tone: "danger" });
                        return;
                    }

                    setCartBadge(data.cartCount);
                    showToast(data.message, {
                        tone: "success",
                        linkHref: "/Order/Cart",
                        linkText: "Sepetim"
                    });
                })
                .catch(function () {
                    showToast("Bağlantı kurulamadı. Lütfen tekrar deneyin.", { tone: "danger" });
                })
                .finally(function () {
                    if (button) {
                        button.disabled = false;
                    }
                });
        });
    });

    // Sepette adet değişince hesapla. Hızlı tıklamalarda istek yağmurunu önlemek
    // için 500 ms beklenir, son değer gönderilir.
    document.querySelectorAll("[data-cart-qty]").forEach(function (input) {
        var timer = null;

        input.addEventListener("change", function () {
            var lineId = input.dataset.lineId;
            var value = parseInt(input.value, 10);

            // Adet en az 1; ürün kaldırmak için "Çıkar" kullanılır.
            if (isNaN(value) || value < 1) {
                value = 1;
                input.value = "1";
            }

            var line = input.closest("[data-cart-line]");

            if (timer) {
                window.clearTimeout(timer);
            }

            timer = window.setTimeout(function () {
                sendQuantity(lineId, value, line);
            }, 500);
        });
    });

    function sendQuantity(lineId, value, line) {
            fetch("/Order/UpdateQuantity", {
                method: "POST",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Content-Type": "application/x-www-form-urlencoded"
                },
                body: new URLSearchParams({
                    lineId: lineId,
                    quantity: String(value),
                    __RequestVerificationToken: document.querySelector('input[name="__RequestVerificationToken"]')?.value || ""
                })
            })
                .then(function (response) {
                    return response.ok ? response.json() : Promise.reject(response);
                })
                .then(function (data) {
                    if (!data.ok) {
                        return;
                    }

                    if (data.removed) {
                        if (line) {
                            line.remove();
                        }
                    } else {
                        if (line) {
                            var subtotal = line.querySelector("[data-line-total]");
                            if (subtotal) {
                                subtotal.textContent = formatPrice(data.lineTotal);
                            }
                        }
                    }

                    var totalEls = document.querySelectorAll("[data-cart-total]");
                    totalEls.forEach(function (el) {
                        el.textContent = formatPrice(data.total);
                    });

                    var countEls = document.querySelectorAll("[data-cart-count]");
                    countEls.forEach(function (el) {
                        el.textContent = String(data.count);
                    });

                    setCartBadge(data.count);
                })
                .catch(function () {
                    showToast("Adet güncellenemedi.", { tone: "danger" });
                });
    }

    function formatPrice(value) {
        return new Intl.NumberFormat("tr-TR", {
            minimumFractionDigits: 0,
            maximumFractionDigits: 2
        }).format(value) + " ₺";
    }

    window.artidonerToast = showToast;
})();


// Artı Döner — menü kategori sekmeleri
(function () {
    "use strict";

    var tabs = Array.prototype.slice.call(document.querySelectorAll(".menu-tab[data-category]"));
    var panels = Array.prototype.slice.call(document.querySelectorAll(".menu-panel[data-category]"));

    if (tabs.length === 0 || panels.length === 0) {
        return;
    }

    var allSlug = "tumu";

    function activate(slug, updateUrl) {
        var showAll = slug === allSlug;
        var activeTab = null;

        tabs.forEach(function (tab) {
            var isActive = tab.dataset.category === slug;
            tab.classList.toggle("is-active", isActive);
            tab.setAttribute("aria-selected", isActive ? "true" : "false");
            if (isActive) {
                activeTab = tab;
            }
        });

        panels.forEach(function (panel) {
            var isActive = showAll || panel.dataset.category === slug;
            panel.hidden = !isActive;
            panel.classList.toggle("is-active", isActive);
        });

        if (updateUrl) {
            var label = activeTab
                ? activeTab.querySelector("span:last-child").textContent.trim()
                : "";
            var url = new URL(window.location.href);

            if (showAll) {
                url.searchParams.delete("kategori");
            } else {
                url.searchParams.set("kategori", label);
            }

            url.hash = "menu";
            window.history.replaceState(null, "", url.toString());
        }
    }

    tabs.forEach(function (tab) {
        tab.addEventListener("click", function () {
            activate(tab.dataset.category, true);
        });
    });

    var initial = tabs.find(function (tab) { return tab.classList.contains("is-active"); });
    if (initial) {
        activate(initial.dataset.category, false);
    }

    // Büyük kategori kartları: sayfa yenilenmeden ilgili sekmeyi aç ve menüye kaydır.
    document.querySelectorAll(".category-tile[data-category-slug]").forEach(function (tile) {
        tile.addEventListener("click", function (event) {
            var slug = tile.dataset.categorySlug;
            var tab = tabs.find(function (item) { return item.dataset.category === slug; });
            var menu = document.getElementById("menu");

            if (!tab || !menu) {
                return;
            }

            event.preventDefault();

            activate(slug, true);

            menu.scrollIntoView({
                behavior: "smooth",
                block: "start"
            });
        });
    });
})();

// Sipariş takip formunda büyük harfe çevirme
(function () {
    "use strict";

    var orderCode = document.querySelector('input[name="OrderCode"]');
    if (!orderCode) {
        return;
    }

    orderCode.addEventListener("blur", function () {
        orderCode.value = orderCode.value.trim().toUpperCase();
    });
})();
// Sepet adet artır/azalt düğmeleri
(function () {
    "use strict";

    document.querySelectorAll(".qty-step").forEach(function (button) {
        button.addEventListener("click", function () {
            var stepper = button.closest(".qty-stepper");
            var input = stepper ? stepper.querySelector("input[data-cart-qty]") : null;

            if (!input) {
                return;
            }

            var value = parseInt(input.value, 10);
            if (isNaN(value)) {
                value = 1;
            }

            var next = value + parseInt(button.dataset.step, 10);
            var max = parseInt(input.max || "10", 10);

            next = Math.max(1, Math.min(max, next));
            input.value = String(next);
            input.dispatchEvent(new Event("change", { bubbles: true }));
        });
    });
})();
