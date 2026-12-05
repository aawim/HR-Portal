// Apply before styles load to avoid a light flash on navigation or reload.
(() => {
    const key = "hrm.colour-theme";
    const contrastKey = "pa.high-contrast";
    const valid = value => value === "light" || value === "dark" || value === "system";
    let preference = "system";
    let theme = "light";
    let highContrast = false;
    let userKey = null;

    function resolveEffective(pref) {
        if (pref === "light" || pref === "dark") return pref;
        return window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    }

    try {
        const saved = localStorage.getItem(key);
        if (valid(saved)) {
            preference = saved;
        }
        highContrast = localStorage.getItem(contrastKey) === "true";
    } catch { /* Private browsing may disable storage; toggling still works. */ }

    theme = resolveEffective(preference);

    function updateButtons() {
        document.querySelectorAll("[data-theme-toggle]").forEach(button => {
            button.setAttribute("aria-pressed", String(theme === "dark"));
            const label = `Switch to ${theme === "dark" ? "light" : "dark"} mode`;
            button.setAttribute("aria-label", label);
            button.setAttribute("title", label);
        });
    }

    function apply(value) {
        preference = valid(value) ? value : "light";
        theme = resolveEffective(preference);
        document.documentElement.dataset.theme = theme;
        document.documentElement.dataset.themePreference = preference;
        document.documentElement.setAttribute("data-bs-theme", theme);
        document.documentElement.classList.toggle("dark", theme === "dark");
        if (highContrast) {
            document.documentElement.dataset.contrast = "high";
        } else {
            delete document.documentElement.dataset.contrast;
        }
        updateButtons();
    }

    apply(preference);
    if (window.matchMedia) {
        window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change", () => {
            if (preference === "system") apply("system");
        });
    }

    // Authenticated settings come from UserPreferences. Browser storage is only
    // a first-paint hint and a guest preference; it never overrides a valid database value.
    window.hrmTheme = {
        initialize(serverTheme, userId) {
            userKey = userId == null ? null : `${key}.user.${userId}`;
            const normalized = typeof serverTheme === "string" ? serverTheme.trim().toLowerCase() : null;
            if (userKey && valid(normalized)) {
                apply(normalized);
                try {
                    localStorage.setItem(key, preference);
                    localStorage.setItem(userKey, preference);
                } catch { }
            }
            updateButtons();
        },
        get() { return theme; },
        getPreference() { return preference; },
        set(value) {
            apply(value);
            try {
                localStorage.setItem(key, preference);
                if (userKey) localStorage.setItem(userKey, preference);
            } catch { /* Keep the current tab usable. */ }
        },
        setContrast(enabled) {
            highContrast = Boolean(enabled);
            apply(preference);
            try { localStorage.setItem(contrastKey, String(highContrast)); } catch { }
        },
        getContrast() { return highContrast; },
        setDensity(density) {
            const val = (density || "comfortable").toString().trim().toLowerCase();
            document.documentElement.dataset.density = val;
            try { localStorage.setItem("pa.density", val); } catch { }
        },
        setDirection(dir) {
            const val = dir === "rtl" || dir === "dv" ? "rtl" : "ltr";
            document.documentElement.setAttribute("dir", val);
            try { localStorage.setItem("pa.dir", val); } catch { }
        },
        setReducedMotion(enabled) {
            if (enabled) document.documentElement.dataset.motion = "reduced";
            else delete document.documentElement.dataset.motion;
            try { localStorage.setItem("pa.reduced-motion", String(Boolean(enabled))); } catch { }
        },
        applyTenantTokens(tokens) {
            if (!tokens || typeof tokens !== "object") return;
            const allowed = {};
            Object.entries(tokens).forEach(([k, v]) => {
                if ((k.startsWith("--pa-") || k.startsWith("--app-")) && typeof v === "string" && !v.includes("url(") && !v.includes(";")) {
                    document.documentElement.style.setProperty(k, v);
                    allowed[k] = v;
                }
            });
            try { localStorage.setItem("pa.tenant-tokens", JSON.stringify(allowed)); } catch { }
        }
    };
    try {
        const savedTokens = JSON.parse(localStorage.getItem("pa.tenant-tokens") || "null");
        if (savedTokens) window.hrmTheme.applyTenantTokens(savedTokens);
        const savedDensity = localStorage.getItem("pa.density");
        if (savedDensity) document.documentElement.dataset.density = savedDensity;
        const savedDir = localStorage.getItem("pa.dir");
        if (savedDir) document.documentElement.setAttribute("dir", savedDir);
        if (localStorage.getItem("pa.reduced-motion") === "true") document.documentElement.dataset.motion = "reduced";
    } catch { }
    window.addEventListener("storage", event => {
        if (event.key === (userKey || key)) apply(event.newValue);
        if (event.key === contrastKey) {
            highContrast = event.newValue === "true";
            apply(preference);
        }
    });
    // Blazor can replace the topbar during interactive navigation.
    const observer = new MutationObserver(records => {
        if (records.some(record => Array.from(record.addedNodes).some(node =>
            node instanceof Element && (node.matches("[data-theme-toggle]") || node.querySelector("[data-theme-toggle]"))))) updateButtons();
    });
    observer.observe(document.documentElement, { childList: true, subtree: true });
})();
