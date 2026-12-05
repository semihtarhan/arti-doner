// Artı Döner — menü kategori sekmeleri
(function () {
    "use strict";

    var tabs = Array.prototype.slice.call(document.querySelectorAll(".menu-tab[data-category]"));
    var panels = Array.prototype.slice.call(document.querySelectorAll(".menu-panel[data-category]"));

    if (tabs.length === 0 || panels.length === 0) {
        return;
    }

    function activate(slug, updateUrl) {
        tabs.forEach(function (tab) {
            var isActive = tab.dataset.category === slug;
            tab.classList.toggle("is-active", isActive);
            tab.setAttribute("aria-selected", isActive ? "true" : "false");
        });

        panels.forEach(function (panel) {
            var isActive = panel.dataset.category === slug;
            panel.hidden = !isActive;
            panel.classList.toggle("is-active", isActive);
        });

        if (updateUrl) {
            var activeTab = tabs.find(function (tab) { return tab.dataset.category === slug; });
            var label = activeTab ? activeTab.querySelector("span").textContent.trim() : "";
            var url = new URL(window.location.href);
            url.searchParams.set("kategori", label);
            url.hash = "menu";
            window.history.replaceState(null, "", url.toString());

            if (activeTab && activeTab.scrollIntoView) {
                activeTab.scrollIntoView({ block: "nearest", inline: "center", behavior: "smooth" });
            }
        }
    }

    tabs.forEach(function (tab) {
        tab.addEventListener("click", function () {
            activate(tab.dataset.category, true);
        });
    });

    // Kategori kartlarından gelen bağlantılarda sekmeyi hazırla.
    var initial = tabs.find(function (tab) { return tab.classList.contains("is-active"); });
    if (initial) {
        activate(initial.dataset.category, false);
    }
})();

// Sipariş takip formunda büyük harfe çevirme (AD-XXXXX kolaylığı)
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
