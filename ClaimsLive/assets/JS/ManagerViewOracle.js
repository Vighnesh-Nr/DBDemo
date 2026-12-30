
$(document).ready(function () {
    function showLoader() {
        $("#Loader").removeClass("d-none").show();
    }

    $(document).ready(function () {
        $("#Loader").addClass("d-none").hide();
    });

    function hideLoader() {
        $("#Loader").addClass("d-none").hide();
    }

    hideLoader();
    // Read Razor URLs from the container's data attributes
    const $container = $("#managerViewContainer");
    const indexUrl = $container.data("index-url") || "/DBManager/IndexOracle";
    const logoutUrl = $container.data("logout-url") || "/Login/Logout";

    // 🔁 Redirect function to go back to main list page
    function redirectToListOracle() {
        window.location.href = indexUrl;
    }

    // Bind Back button click event (replaces inline onclick)
    $(".btn-back").on("click", function () {
        redirectToListOracle();
    });

    // ✅ COMMON FUNCTION: Handles all API responses
    function handleResponse(response, successMsg) {
        $("#Loader").hide();

        if (response.status === "Success") {
            Swal.fire({
                icon: 'success',
                title: 'Success',
                text: successMsg
            }).then(() => {
                redirectToListOracle();
            });

        } else if (response.status === "Failure") {
            Swal.fire({
                icon: 'error',
                title: 'Failed',
                text: 'Operation failed. Please try again.'
            });

        } else if (response.status === "SessionExpired") {
            Swal.fire({
                icon: 'warning',
                title: 'Session Expired',
                text: 'Redirecting to login page...'
            }).then(() => {
                window.location.href = logoutUrl;
            });

        } else if (response.status === "Error") {
            Swal.fire({
                icon: 'error',
                title: 'Error',
                text: response.message || 'An unknown error occurred.'
            }).then(() => {
                redirectToListOracle();
            });
        }
    }

    // ✅ APPROVE BUTTON CLICK
    $("#btnApprove").on("click", function (e) {
        e.preventDefault();

        Swal.fire({
            title: 'Are you sure?',
            text: 'You want to approve this query?',
            icon: 'question',
            showCancelButton: true,
            confirmButtonText: 'Yes, Approve',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                $('#grdTable thead').empty();
                $('#grdTable tbody').empty();
                $("#Loader").show();

                $.ajax({
                    url: '/DBManager/UpdateByQueryOracle',
                    type: 'POST',
                    data: { Status: 'A' },
                    success: function (response) {
                        handleResponse(response, 'Query approved successfully!');
                    },
                    error: function (xhr, status, error) {
                        $("#Loader").hide();
                        Swal.fire({
                            icon: 'error',
                            title: 'AJAX Error',
                            text: error || 'Something went wrong.'
                        });
                    }
                });
            }
        });
    });

    // ❌ REJECT BUTTON CLICK
    $("#btnReject").on("click", function (e) {
        e.preventDefault();

        let queryInput = $("#txtReject").val().trim();

        if (!queryInput) {
            Swal.fire({
                icon: 'warning',
                title: 'Validation Error',
                text: 'Reject Reason is required.'
            });
            return;
        }

        Swal.fire({
            title: 'Are you sure?',
            text: 'You want to reject this query?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Yes, Reject',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                $('#grdTable thead').empty();
                $('#grdTable tbody').empty();
                $("#Loader").show();

                $.ajax({
                    url: '/DBManager/RejectByQueryOracle',
                    type: 'POST',
                    data: {
                        Status: 'R',
                        Remark: queryInput
                    },
                    success: function (response) {
                        handleResponse(response, 'Query rejected successfully!');
                    },
                    error: function (xhr, status, error) {
                        $("#Loader").hide();
                        Swal.fire({
                            icon: 'error',
                            title: 'Error',
                            text: 'An error occurred: ' + error
                        });
                    }
                });
            }
        });
    });

});
