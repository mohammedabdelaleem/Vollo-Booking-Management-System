
// ali shaheen js ,
// bootstrab project
// iti js , js advanced



$(document).ready(function () {
    loadTotalUsersRadialChart();
})

function loadTotalUsersRadialChart() {
  $(".chart-spinner").show();

  $.ajax({
      url: "/Admin/Home/GetTotalUsersRadialChartData",
    type: "GET",
    dataType: "JSON",
    success: function (data) {
        document.querySelector("#totalUsersCount").innerHTML = data.totalCount;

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

        document.getElementById("currentMonthUsersCount").prepend(sectionCurrentCount);

        var afterCurrentCountSection = document.createElement("span");
        afterCurrentCountSection.className = "text-secondary ";
        afterCurrentCountSection.innerHTML = `<span >since Last Month</span>`
        document.getElementById("currentMonthUsersCount").append(afterCurrentCountSection);

        loadRadialBarChart("totalUsersRadialChart", data);

      $(".chart-spinner").hide();
    }
  })
}