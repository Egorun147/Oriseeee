(() => {
    const root = document.documentElement;
    const key = 'cerberus-theme';
    let button;

    function apply(dark) {
        root.dataset.theme = dark ? 'dark' : 'light';
        button?.setAttribute('aria-pressed', String(dark));
    }

    function restore() {
        try {
            apply(localStorage.getItem(key) === 'dark');
        } catch {
            // The switch still works for the current page if storage is unavailable.
        }
    }

    restore();
    window.addEventListener('pageshow', restore);
    window.addEventListener('storage', event => {
        if (event.key === key || event.key === null) restore();
    });

    document.addEventListener('DOMContentLoaded', () => {
        button = document.getElementById('theme-toggle');
        if (!button) return;

        button.setAttribute('aria-pressed', String(root.dataset.theme === 'dark'));
        button.hidden = false;
        button.addEventListener('click', () => {
            const dark = root.dataset.theme !== 'dark';
            apply(dark);
            try {
                localStorage.setItem(key, dark ? 'dark' : 'light');
            } catch {
                // Keep the applied colors when saving is unavailable.
            }
        });
    });
})();
