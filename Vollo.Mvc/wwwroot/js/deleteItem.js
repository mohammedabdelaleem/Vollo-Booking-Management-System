function confirmDelete(itemId, controller, removeCallback, successText = "Item has been deleted.") {
    const isDarkMode = document.body.classList.contains("dark-mode") ||
        localStorage.getItem("theme") === "dark" ||
        window.matchMedia("(prefers-color-scheme: dark)").matches;

    // SweetAlert base colors
    const swalTheme = {
        background: isDarkMode ? "#1e1e2f" : "#ffffff",
        titleColor: isDarkMode ? "#f8f9fa" : "#111",
        textColor: isDarkMode ? "#dcdcdc" : "#333",
        confirmButtonColor: isDarkMode ? "#4a90e2" : "#3085d6",
        cancelButtonColor: isDarkMode ? "#e74c3c" : "#d33",
    };

    Swal.fire({
        title: "Are you sure?",
        text: "You won't be able to revert this!",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Yes, delete it!",
        background: swalTheme.background,
        color: swalTheme.textColor,
        confirmButtonColor: swalTheme.confirmButtonColor,
        cancelButtonColor: swalTheme.cancelButtonColor,
        customClass: {
            title: 'swal2-dark-title',
            popup: 'swal2-dark-popup',
            htmlContainer: 'swal2-dark-text'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: `/Admin/${controller}/Delete`,
                type: "POST",
                data: {
                    __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val(),
                    id: itemId
                },
                success: function (response) {
                    if (response.success) {

                        // CHANGED: RED TOAST FOR DELETE
                        toastr.error(response.message, "Deleted", {
                            timeOut: 3000,
                            closeButton: true,
                            progressBar: true,
                            toastClass: "toast toast-error"
                        });

                        if (removeCallback) removeCallback(itemId);

                        Swal.fire({
                            title: "Deleted!",
                            text: successText,
                            icon: "error",
                            background: swalTheme.background,
                            color: swalTheme.textColor,
                            confirmButtonColor: swalTheme.confirmButtonColor,
                            customClass: {
                                title: 'swal2-dark-title',
                                popup: 'swal2-dark-popup',
                                htmlContainer: 'swal2-dark-text'
                            }
                        });
                    } else {
                        toastr.error("Error: " + response.message);
                    }
                },
                error: function (xhr, status, error) {
                    toastr.error("Something went wrong " + error);
                }
            });
        }
    });
}

// Table version (Actor, Producer, etc.)
function deleteItem(itemId, controller) {
    confirmDelete(itemId, controller,
        id => $(`tr[data-id='${id}']`).remove(),
        "Your item has been deleted."
    );
}

// Card/Grid version (Cinemas)
function deleteItem2(itemId, controller) {
    confirmDelete(itemId, controller,
        id => $(`button[data-id='${id}']`).closest(".col-12").remove(),
        "Cinema has been deleted."
    );
}

// Movie version
function deleteMovie(movieId) {
    confirmDelete(movieId, "Movie",
        id => $(`[data-id='${id}']`).remove(),
        "Movie has been deleted."
    );
}
