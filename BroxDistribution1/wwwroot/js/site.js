// Public site behaviour: the mobile menu and the light/dark theme switch.
(function () {
    "use strict";

    const nav = document.querySelector(".site-nav");
    const toggle = document.querySelector(".nav-toggle");
    if (!nav || !toggle) return;

    const setOpen = (isOpen) => {
        nav.classList.toggle("is-open", isOpen);
        toggle.setAttribute("aria-expanded", String(isOpen));
        toggle.setAttribute("aria-label", isOpen ? "Close menu" : "Open menu");
        toggle.innerHTML = isOpen
            ? '<i class="bi bi-x-lg" aria-hidden="true"></i>'
            : '<i class="bi bi-list" aria-hidden="true"></i>';
    };

    toggle.addEventListener("click", () => setOpen(!nav.classList.contains("is-open")));
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape") setOpen(false);
    });
})();

// The theme is first set by the inline script in the layout's <head>, before paint.
// This keeps it in step with the toggle and, until the visitor picks one, with the system setting.
(function () {
    "use strict";

    const STORAGE_KEY = "brox-theme";
    const root = document.documentElement;
    const button = document.querySelector(".theme-toggle");
    const systemDark = window.matchMedia("(prefers-color-scheme: dark)");
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");

    const readSaved = () => {
        try {
            const saved = localStorage.getItem(STORAGE_KEY);
            return saved === "light" || saved === "dark" ? saved : null;
        } catch {
            return null;
        }
    };

    const save = (theme) => {
        try {
            localStorage.setItem(STORAGE_KEY, theme);
        } catch {
            // Storage blocked (private mode, strict settings): the choice lasts for this page only.
        }
    };

    const syncButton = (theme) => {
        if (!button) return;
        const isDark = theme === "dark";
        button.setAttribute("aria-pressed", String(isDark));
        button.setAttribute("aria-label", isDark ? "Switch to light mode" : "Switch to dark mode");
        button.title = isDark ? "Light mode" : "Dark mode";
    };

    const apply = (theme) => {
        root.dataset.theme = theme;
        syncButton(theme);
    };

    const applyWithFade = (theme) => {
        if (document.startViewTransition && !reducedMotion.matches) {
            document.startViewTransition(() => apply(theme));
        } else {
            apply(theme);
        }
    };

    syncButton(root.dataset.theme === "dark" ? "dark" : "light");

    if (button) {
        button.addEventListener("click", () => {
            const next = root.dataset.theme === "dark" ? "light" : "dark";
            save(next);
            applyWithFade(next);
        });
    }

    systemDark.addEventListener("change", (event) => {
        if (readSaved()) return; // an explicit choice wins over the system
        applyWithFade(event.matches ? "dark" : "light");
    });
})();
