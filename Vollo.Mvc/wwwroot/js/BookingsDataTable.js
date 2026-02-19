
var dataTable;

$(document).ready(function () {
    var urlParams = new URLSearchParams(window.location.search)
    var status = urlParams.get('status')
    LoadData(status);
});

function LoadData(status) {
    dataTable = $("#tblBookings").DataTable({
        "ajax": {
            "url": "/Admin/Booking/GetAllJson?status="+status,
            "type": "GET",
            "datatype": "json",
            "dataSrc": "data" // Extracts array from the "data" key
        },
        "columns": [ // must match number of columns in thead
            { "data": "id" , "width":"5%"},
            { "data": "name", "width": "15%" },
            { "data": "phone", "width": "10%" },
            { "data": "email", "width": "15%" }, 
            { "data": "status", "width": "10%" }, 
            { "data": "checkInDate", "width": "10%" }, 
            { "data": "nights", "width": "10%" },
            { "data": "totalCost", render: $.fn.dataTable.render.number(',', '.', 2), "width": "10%" }, //7,600.00
            {
                "data": "id", // Actions column, recive id and pass it to the function to handle rendering 
                "render": function (data) {
                    return `
                        <a href="/Booking/Details/${data}" class="btn btn-outline-warning btn-sm">
                        <i  class="bi bi-pencil-square"></i> Details     
                        </a>
                    `;
                },
                "orderable": false
            }
        ]
    });
}
