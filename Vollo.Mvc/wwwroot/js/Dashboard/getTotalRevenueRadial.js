
// ali shaheen js ,
// bootstrab project
// iti js , js advanced



$(document).ready(function () {
  loadTotalRevenueRadialChart();
})

function loadTotalRevenueRadialChart() {
  $(".chart-spinner").show();

  $.ajax({
      url: "/Admin/Home/GetTotalRevenueRadialChartData",
    type: "GET",
    dataType: "JSON",
    success: function (data) {
        document.querySelector("#totalRevenueCount").innerHTML = data.totalCount;

      var sectionCurrentCount = document.createElement("span");
      if (data.hasRatioIncreased) {
        sectionCurrentCount.className = 'text-success font-weight-bold me-1 pt-5'
        sectionCurrentCount.innerHTML = `
        <span style="font-size:16px; font-weight:bolder;">
            <i class="bi bi-arrow-up-right-circle"></i>
            <span>${data.countInCurrentMonth}</span>
        </span>
        `
      }
      else {
        sectionCurrentCount.className = 'text-danger me-1'
        sectionCurrentCount.innerHTML = `
        <span style="font-size:16px; font-weight:bolder;">
            <i class="bi bi-arrow-up-right-circle"></i>
            <span>${data.countInCurrentMonth}</span>
        </span>
        `
      }

        document.getElementById("currentMonthRevenue").prepend(sectionCurrentCount);

        var afterCurrentCountSection = document.createElement("span");
        afterCurrentCountSection.className = "text-secondary ";
        afterCurrentCountSection.innerHTML = `<span >since Last Month</span>`
        document.getElementById("currentMonthRevenue").append(afterCurrentCountSection);

        loadRadialBarChart("totalRevenueRadialChart", data);

      $(".chart-spinner").hide();
    }
  })
}