let customerBookingsChart = null;

$(document).ready(function () {
    loadCustomerBookingsPieChart();
});

function loadCustomerBookingsPieChart() {
    $(".chart-spinner").show();

    $.ajax({
        url: "/Admin/Home/GetCustomerBookingsPieChartData",
        type: "GET",
        dataType: "json",
        success: function (data) {

            loadPieChart("customerBookingsPieChart", data);
            $(".chart-spinner").hide();
        },
        error: function () {
            $(".chart-spinner").hide();
            console.error("Failed to load pie chart data");
        }
    });
}

function loadPieChart(id, data) {

    // destroy old chart if found 
    if (customerBookingsChart) {
        customerBookingsChart.destroy();
    }

    var chartColors = getChartColorsArray(id);

    var options = {
        chart: {
            type: 'pie',
            width: 400
        },
        series: data.series,
        labels: data.labels,
        fill: {
            colors: chartColors
        },
        stroke:
        {
            show: false
        },
        legend: {
            position: 'bottom',
            horizontalAlign: 'center',
            labels: {
                colors: '#433B37',
                useSeriesColors: true
            }
        },
        
    };

    customerBookingsChart = new ApexCharts(
        document.querySelector("#" + id),
        options
    );

    customerBookingsChart.render();
}
