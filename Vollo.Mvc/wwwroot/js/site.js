(function () {
    "use strict";

    // Theme switch
    document.addEventListener("click", function (e) {
        if (!e.target.closest("[data-theme-toggle]")) return;
        var next = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
        document.documentElement.setAttribute("data-bs-theme", next);
        try { localStorage.setItem("vollo-theme", next); } catch (err) { }
        document.dispatchEvent(new CustomEvent("vollo:theme"));
    });

    // Toast notifications. Text is set with textContent, so it is never treated as HTML.
    function toast(message, type) {
        var host = document.getElementById("toasts");
        if (!host || !message || !window.bootstrap) return;
        var el = document.createElement("div");
        el.className = "toast is-" + (type || "success");
        el.setAttribute("role", type === "error" ? "alert" : "status");
        el.innerHTML = '<div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button></div>';
        el.querySelector(".toast-body").textContent = message;
        host.appendChild(el);
        el.addEventListener("hidden.bs.toast", function () { el.remove(); });
        new bootstrap.Toast(el, { delay: type === "error" ? 8000 : 4500 }).show();
    }
    window.vollo = { toast: toast };

    var flash = document.getElementById("flash-data");
    if (flash) JSON.parse(flash.textContent).forEach(function (m) { toast(m.text, m.type); });

    // Replace images that fail to load with a placeholder
    function useFallback(img) {
        var src = img.getAttribute("data-fallback");
        img.removeAttribute("data-fallback");
        img.src = src;
    }
    document.addEventListener("error", function (e) {
        if (e.target.tagName === "IMG" && e.target.hasAttribute("data-fallback")) useFallback(e.target);
    }, true);
    document.querySelectorAll("img[data-fallback]").forEach(function (img) {
        if (img.complete && img.naturalWidth === 0) useFallback(img);
    });

    // Show / hide password
    document.addEventListener("click", function (e) {
        var button = e.target.closest("[data-toggle-password]");
        if (!button) return;
        var input = document.getElementById(button.getAttribute("data-toggle-password"));
        var show = input.type === "password";
        input.type = show ? "text" : "password";
        button.setAttribute("aria-pressed", show);
        button.querySelector("i").className = show ? "bi bi-eye-slash" : "bi bi-eye";
    });

    // Ask before a destructive submit: <button data-confirm="Question?">
    document.addEventListener("click", function (e) {
        var button = e.target.closest("button[data-confirm]");
        if (!button || button.dataset.confirmed) return;
        e.preventDefault();
        var submit = function () {
            button.dataset.confirmed = "1";
            button.form.requestSubmit(button);
            delete button.dataset.confirmed;
        };
        if (!window.Swal) { if (window.confirm(button.dataset.confirm)) submit(); return; }
        Swal.fire({
            title: button.dataset.confirm, icon: "warning", showCancelButton: true,
            confirmButtonText: button.dataset.confirmText || "Yes, continue",
            cancelButtonText: "Go back", confirmButtonColor: "#b3261e"
        }).then(function (result) { if (result.isConfirmed) submit(); });
    });

    // Block double submits on forms marked data-busy-on-submit
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!form.hasAttribute("data-busy-on-submit")) return;
        // Runs after jQuery validation has had a chance to cancel the submit
        setTimeout(function () {
            if (e.defaultPrevented) return;
            form.querySelectorAll('button[type="submit"]').forEach(function (b) {
                b.disabled = true;
                b.insertAdjacentHTML("afterbegin", '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span>');
            });
        }, 0);
    });
    window.addEventListener("pageshow", function (e) { if (e.persisted) window.location.reload(); });

    // Preview a chosen image: <input type="file" data-preview="imgId">
    document.addEventListener("change", function (e) {
        var input = e.target.closest("input[type=file][data-preview]");
        if (!input || !input.files[0]) return;
        var img = document.getElementById(input.dataset.preview);
        URL.revokeObjectURL(img.dataset.url || "");
        img.dataset.url = URL.createObjectURL(input.files[0]);
        img.src = img.dataset.url;
    });
})();
