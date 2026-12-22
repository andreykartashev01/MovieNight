// Тема MovieNight: переключение режимов и своя палитра
(function () {
    var html = document.documentElement;
    var panel = document.getElementById("themePanel");
    var toggle = document.getElementById("themeToggle");

    // Элементы обязательны: без них темизацию не включаем
    if (!panel || !toggle) return;

    /**
     * Подбирает цвет текста по яркости фона.
     * @param {HTMLElement} el
     * @param {string} bgHex
     */
    function applyContrast(el, bgHex) {
        if (!bgHex || bgHex.length < 7) return;
        var r = parseInt(bgHex.substr(1, 2), 16),
            g = parseInt(bgHex.substr(3, 2), 16),
            b = parseInt(bgHex.substr(5, 2), 16);
        var lum = 0.2126 * r + 0.7152 * g + 0.0722 * b;
        if (lum > 140) {
            el.style.setProperty("--text", "#1d2330");
            el.style.setProperty("--muted", "#5c6478");
        } else {
            el.style.setProperty("--text", "#f2f2f7");
            el.style.setProperty("--muted", "#a0a0b4");
        }
    }

    function applyCustom() {
        var cAccent = document.getElementById("cAccent");
        var cAccent2 = document.getElementById("cAccent2");
        var cBg = document.getElementById("cBg");
        var cSurface = document.getElementById("cSurface");
        if (!cAccent || !cAccent2 || !cBg || !cSurface) return;

        var palette = {
            accent: cAccent.value,
            accent2: cAccent2.value,
            bg: cBg.value,
            surface: cSurface.value
        };
        html.style.setProperty("--accent", palette.accent);
        html.style.setProperty("--accent2", palette.accent2);
        html.style.setProperty("--bg", palette.bg);
        html.style.setProperty("--surface", palette.surface);
        html.setAttribute("data-theme", "custom");
        applyContrast(html, palette.bg);
        localStorage.setItem("mn-theme", "custom");
        localStorage.setItem("mn-palette", JSON.stringify(palette));
    }

    toggle.addEventListener("click", function () {
        panel.classList.toggle("open");
    });

    // Клик мимо панели — закрыть её
    document.addEventListener("click", function (e) {
        if (!panel.contains(e.target) && e.target !== toggle) {
            panel.classList.remove("open");
        }
    });

    panel.querySelectorAll("[data-set]").forEach(function (b) {
        b.addEventListener("click", function () {
            var mode = b.dataset.set;
            if (mode === "custom") {
                applyCustom();
            } else {
                html.removeAttribute("style");
                html.setAttribute("data-theme", mode);
                localStorage.setItem("mn-theme", mode);
            }
        });
    });

    ["cAccent", "cAccent2", "cBg", "cSurface"].forEach(function (id) {
        var input = document.getElementById(id);
        if (input) input.addEventListener("input", applyCustom);
    });
})();
