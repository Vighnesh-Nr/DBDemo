
const loader = $("#Loader");

function showLoader() {
    loader.show();
}

function hideLoader() {
    loader.hide();
}










$(document).ready(function () {

    hideLoader();



    $("#btnprocess").on("click", function (e) {

        e.preventDefault();

        var ticketId = $.trim($("#TicketId").val());

        if (ticketId === "") {

            Swal.fire({

                icon: "warning",

                title: "Validation",

                text: "Ticket ID is missing."

            });

            return;

        }

        Swal.fire({

            title: "Testing Connection...",

            text: "Please wait",

            allowOutsideClick: false,

            allowEscapeKey: false,

            didOpen: function () {

                Swal.showLoading();

            }

        });

        // STEP 1: Test Connection

        $.ajax({

            url: "/DBConfiguration/TestConnectionByTicket",

            type: "POST",

            dataType: "json",

            data: {

                __RequestVerificationToken:

                    $('input[name="__RequestVerificationToken"]').val(),

                ticketId: ticketId

            },

            success: function (response) {

                Swal.close();

                // Session expired

                if (response.status === "SessionExpired") {

                    Swal.fire({

                        icon: "warning",

                        title: "Session Expired",

                        text: response.message

                    }).then(function () {

                        window.location.replace("/Home/Index");

                    });

                    return;

                }

                // STEP 2: Connection successful -> Encrypt and Redirect

                if (response.status === "Success") {

                    Swal.fire({

                        icon: "success",

                        title: "Connection Successful",

                        text: response.message,

                        allowOutsideClick: false

                    }).then(function () {

                        // Encrypt Ticket ID

                        $.ajax({

                            url: "/DBConfiguration/EncryptTicketId",

                            type: "POST",

                            data: {

                                ticketId: ticketId

                            },

                            success: function (encryptResponse) {

                                if (encryptResponse.SessionExpired) {

                                    Swal.fire({

                                        icon: "warning",

                                        title: "Session Expired",

                                        text: encryptResponse.message

                                    }).then(function () {

                                        window.location.replace("/Home/Index");

                                    });

                                    return;

                                }

                                // FINAL REDIRECT

                                window.location.href =

                                    "/DBConfiguration/IndexOracle?param=" +

                                    encodeURIComponent(

                                        encryptResponse.encryptedTicket

                                    );

                            },

                            error: function () {

                                Swal.fire({

                                    icon: "error",

                                    title: "Error",

                                    text: "Failed to redirect."

                                });

                            }

                        });

                    });

                }

                else {

                    // STEP 3: Connection failed -> NO REDIRECT

                    Swal.fire({

                        icon: "error",

                        title: "Connection Failed",

                        text: response.message,

                        allowOutsideClick: false

                    });

                    // Stay on current page

                }

            },

            error: function (xhr) {

                Swal.close();

                var message = "Something went wrong.";

                if (xhr.responseJSON &&

                    xhr.responseJSON.message) {

                    message = xhr.responseJSON.message;

                }

                Swal.fire({

                    icon: "error",

                    title: "Error",

                    text: message

                });

                // Stay on current page

            }

        });

    });


    $("#btnTest").on("click", function (e) {

        e.preventDefault();

        var ticketId = $.trim($("#TicketId").val());

        if (ticketId === "") {

            Swal.fire({
                icon: "warning",
                title: "Validation",
                text: "Ticket ID is missing."
            });

            return;
        }

        Swal.fire({
            title: "Testing Connection...",
            text: "Please wait",
            allowOutsideClick: false,
            allowEscapeKey: false,
            didOpen: function () {
                Swal.showLoading();
            }
        });

        $.ajax({

            url: "/DBConfiguration/TestConnectionByTicket",

            type: "POST",

            dataType: "json",

            data: {
                __RequestVerificationToken:
                    $('input[name="__RequestVerificationToken"]').val(),

                ticketId: ticketId
            },

            success: function (response) {

                Swal.close();

                if (response.status === "Success") {

                    Swal.fire({
                        icon: "success",
                        title: "Connection Successful",
                        text: response.message,
                        allowOutsideClick: false
                    });

                }
                else if (response.status === "SessionExpired") {

                    Swal.fire({
                        icon: "warning",
                        title: "Session Expired",
                        text: response.message
                    }).then(function () {

                        window.location.replace("/login/logout");

                    });

                }
                else {

                    Swal.fire({
                        icon: "error",
                        title: "Connection Failed",
                        text: response.message,
                        allowOutsideClick: false
                    });

                }
            },

            error: function (xhr) {

                Swal.close();

                var message = "Something went wrong.";

                if (xhr.responseJSON &&
                    xhr.responseJSON.message) {

                    message = xhr.responseJSON.message;
                }

                Swal.fire({
                    icon: "error",
                    title: "Error",
                    text: message
                });
            }
        });
    });

    $("#btnBack").on("click", function () {
       

      
        redirectToListOracle();

        window.close();

        setTimeout(function () {
            if (!window.closed) {
                alert("This browser tab cannot be closed automatically. Please close it manually.");
            }
        }, 300);

      
    });

    function redirectToListOracle() {
        window.location.href = '/login/LoggedOut';
    }

});

