// Loaded in <head> so the saved theme applies before the first paint.
(function () {
    var theme;
    try { theme = localStorage.getItem("vollo-theme"); } catch (e) { }
    if (!theme) theme = window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    document.documentElement.setAttribute("data-bs-theme", theme);
})();
