(function () {
    "use strict";
    var table = document.getElementById("tblBookings");
    // Escapes values typed by guests before they are put into the page
    var text = DataTable.render.text();

    new DataTable(table, {
        ajax: { url: table.dataset.url + "?status=" + encodeURIComponent(table.dataset.status), dataSrc: "data" },
        order: [[0, "desc"]],
        language: { emptyTable: "No bookings with this status.", search: "Search:", loadingRecords: "Loading bookings..." },
        columns: [
            { data: "id" },
            { data: "name", render: text },
            { data: "phone", render: text },
            { data: "email", render: text },
            { data: "status", render: text },
            { data: "checkInDate" },
            { data: "nights" },
            { data: "totalCost", render: DataTable.render.number(",", ".", 2, "$") },
            {
                data: "id", orderable: false, searchable: false,
                render: function (id) { return '<a class="btn btn-sm btn-quiet" href="/Booking/Details/' + Number(id) + '">Open</a>'; }
            }
        ]
    });
    DataTable.ext.errMode = "none";
    table.addEventListener("error.dt", function () { window.vollo.toast("Couldn't load bookings. Reload the page to try again.", "error"); });
})();
