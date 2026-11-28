(function () {
    "use strict";
    var money = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD", maximumFractionDigits: 0 });
    var number = new Intl.NumberFormat("en-US");
    var charts = [];

    function getJson(url) {
        return fetch(url, { headers: { Accept: "application/json" } }).then(function (r) {
            if (!r.ok) throw new Error(String(r.status));
            return r.json();
        });
    }
    function note(element, text) {
        var p = document.createElement("p");
        p.className = "text-muted text-center py-5 mb-0";
        p.textContent = text;
        element.replaceChildren(p);
    }

    document.querySelectorAll("[data-stat]").forEach(function (card) {
        var format = card.dataset.stat === "revenue" ? money : number;
        var value = card.querySelector("[data-value]");
        var trend = card.querySelector("[data-trend]");
        getJson(card.dataset.url).then(function (data) {
            value.textContent = format.format(data.totalCount);
            var text = format.format(data.countInCurrentMonth) + " this month";
            var previous = data.countInPreviousMonth;
            if (previous > 0) {
                var change = Math.round((data.countInCurrentMonth - previous) / previous * 100);
                var direction = change > 0 ? "up " + change + "%" : change < 0 ? "down " + Math.abs(change) + "%" : "no change";
                text += ", " + direction + " from last month";
                trend.classList.add(change < 0 ? "text-danger" : change > 0 ? "text-success" : "text-muted");
            } else {
                trend.classList.add("text-muted");
            }
            trend.textContent = text;
        }).catch(function () {
            value.textContent = "Unavailable";
            trend.textContent = "Reload the page to try again.";
        }).finally(function () { card.removeAttribute("aria-busy"); });
    });

    function css(name) { return getComputedStyle(document.documentElement).getPropertyValue(name).trim(); }
    function themeOptions() {
        return {
            theme: { mode: document.documentElement.getAttribute("data-bs-theme") },
            colors: [css("--v-chart-1"), css("--v-chart-2")],
            grid: { borderColor: css("--v-border") }
        };
    }
    function draw(element, options) {
        var chart = new ApexCharts(element, Object.assign(options, themeOptions()));
        chart.render();
        charts.push(chart);
    }
    document.addEventListener("vollo:theme", function () {
        charts.forEach(function (chart) { chart.updateOptions(themeOptions()); });
    });

    var trendEl = document.getElementById("trendChart");
    getJson(trendEl.dataset.url).then(function (data) {
        if (!data.categories.length) { note(trendEl, "No new bookings or customers in the last 40 days."); return; }
        draw(trendEl, {
            chart: { type: "line", height: 320, background: "transparent", toolbar: { show: false }, zoom: { enabled: false }, fontFamily: "Figtree, sans-serif" },
            series: data.series,
            stroke: { width: 2, curve: "straight" },
            markers: { size: 4 },
            xaxis: { categories: data.categories, tickAmount: 6, labels: { rotate: 0, hideOverlappingLabels: true, formatter: function (v) { return v ? String(v).slice(0, 5) : ""; } } },
            yaxis: { min: 0, forceNiceScale: true, labels: { formatter: function (v) { return Math.round(v); } } },
            legend: { position: "top", horizontalAlign: "left" }
        });
    }).catch(function () { note(trendEl, "Couldn't load this chart. Reload the page to try again."); });

    var customerEl = document.getElementById("customerChart");
    getJson(customerEl.dataset.url).then(function (data) {
        if (!data.series.some(function (v) { return v > 0; })) { note(customerEl, "No bookings in the last 40 days."); return; }
        draw(customerEl, {
            chart: { type: "donut", height: 340, background: "transparent", fontFamily: "Figtree, sans-serif" },
            series: data.series,
            labels: data.labels,
            stroke: { width: 2, colors: [css("--v-surface")] },
            legend: { position: "bottom" }
        });
    }).catch(function () { note(customerEl, "Couldn't load this chart. Reload the page to try again."); });
})();
