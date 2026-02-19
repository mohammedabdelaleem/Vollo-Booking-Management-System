

function loadRadialBarChart(id, data) {

    var chartColors = getChartColorsArray(id);

    var options = {
        fill: {
            colors: chartColors
        },
        chart: {
            height: 280,
            width: 150,
            type: "radialBar"
        },

        series: data.series,

        labels: [""],

        plotOptions: {
            radialBar: {
                hollow: {
                    size: "55%"
                },

                dataLabels: {
                    name: {
                        show: false
                    },
                    value: {
                        show: true,
                        fontSize: "26px",
                        fontWeight: 700,
                        color: "#ffffff",

                        offsetY: 0,   // ✅ vertical center
                        offsetX: 0,   // ✅ horizontal center
                        textAnchor: "middle", // ✅ force true horizontal centering

                        formatter: function (val) {
                            return Math.round(val) + "%";
                        }
                    }
                }
            }
        }

        ,
        dropShadow: {
            enabled: true,
            top: 1,
            left: 1,
            blur: 2,
            opacity: 0.3
        }

        ,
        stroke: {
            lineCap: "round"
        }
    };

    var chart = new ApexCharts(document.querySelector("#" + id), options);


    chart.render();
    window.dispatchEvent(new Event('resize'));

}


function getChartColorsArray(id) {
    if (document.getElementById(id) !== null) {
        var colors = document.getElementById(id).getAttribute("data-colors");

        if (colors) {
            colors = JSON.parse(colors);
            return colors.map(function (value) {
                var newValue = value.replace(" ", "");
                if (newValue.indexOf(",") === -1) {
                    var color = getComputedStyle(document.documentElement).getPropertyValue(newValue);
                    if (color) return color;
                    else return newValue;;
                }
            });
        }
    }
}