// <button data-delete="Controller" data-id="1" data-name="Label"> inside an element marked data-row
document.addEventListener("click", function (e) {
    "use strict";
    var button = e.target.closest("[data-delete]");
    if (!button) return;

    Swal.fire({
        title: "Delete " + (button.dataset.name || "this item") + "?",
        text: "This can't be undone.",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Delete",
        cancelButtonText: "Keep it",
        confirmButtonColor: "#b3261e",
        focusCancel: true
    }).then(function (result) {
        if (!result.isConfirmed) return;
        var body = new URLSearchParams({
            id: button.dataset.id,
            __RequestVerificationToken: document.querySelector('#deleteForm input[name="__RequestVerificationToken"]').value
        });
        // Some records have a two-part key. Send the second part when the button has it. #LEARN-08
        if (button.dataset.villaId) body.append("villaId", button.dataset.villaId);
        button.disabled = true;
        fetch("/Admin/" + button.dataset.delete + "/Delete", { method: "POST", body: body })
            .then(function (response) {
                if (!response.ok) throw new Error(String(response.status));
                return response.json();
            })
            .then(function (data) {
                if (!data.success) { button.disabled = false; window.vollo.toast(data.message, "error"); return; }
                var row = button.closest("[data-row]");
                if (row) row.remove();
                window.vollo.toast(data.message, "success");
            })
            .catch(function () {
                button.disabled = false;
                window.vollo.toast("Couldn't delete it. It may still be used by other records.", "error");
            });
    });
});
