(function () {
    "use strict";
    var form = document.getElementById("stayForm");
    var dateInput = document.getElementById("CheckInDate");
    var nights = document.getElementById("Nights");
    var checkOut = document.getElementById("checkOut");
    var button = document.getElementById("btnCheckAvailability");

    function showCheckOut() {
        if (!dateInput.value) { checkOut.textContent = "Choose a check-in date"; return; }
        var parts = dateInput.value.split("-").map(Number);
        var date = new Date(parts[0], parts[1] - 1, parts[2] + Number(nights.value));
        checkOut.textContent = date.toLocaleDateString("en-US", { weekday: "short", month: "short", day: "numeric", year: "numeric" });
    }

    // Results on screen are only valid for the dates they were searched with
    function markStale() {
        showCheckOut();
        var list = document.getElementById("VillasList");
        if (list.dataset.searched !== "true") return;
        list.querySelectorAll("[data-book]").forEach(function (link) { link.classList.add("disabled"); link.setAttribute("aria-disabled", "true"); link.tabIndex = -1; });
        var note = list.querySelector("[data-stale-note]");
        if (note) note.hidden = false;
    }

    dateInput.addEventListener("change", markStale);
    nights.addEventListener("change", markStale);
    showCheckOut();

    // "Check dates" buttons on the cards bring the visitor back to the planner
    document.addEventListener("click", function (e) {
        if (!e.target.closest("[data-pick-dates]")) return;
        form.scrollIntoView({ behavior: "smooth", block: "center" });
        dateInput.focus({ preventScroll: true });
    });

    form.addEventListener("submit", function (e) {
        e.preventDefault();
        if (!form.reportValidity()) return;
        var list = document.getElementById("VillasList");
        list.setAttribute("aria-busy", "true");
        button.disabled = true;

        fetch(form.action, { method: "POST", body: new FormData(form), headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (response) {
                if (!response.ok) throw new Error(String(response.status));
                return response.text();
            })
            .then(function (html) {
                var template = document.createElement("template");
                template.innerHTML = html.trim();
                var next = template.content.getElementById("VillasList");
                if (!next) throw new Error("Unexpected response");
                list.replaceWith(next);
                document.getElementById("villas").scrollIntoView({ behavior: "smooth" });
            })
            .catch(function () {
                list.removeAttribute("aria-busy");
                window.vollo.toast("We couldn't check those dates. Choose a future check-in date and try again.", "error");
            })
            .finally(function () { button.disabled = false; });
    });
})();
