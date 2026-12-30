

const loader = $("#Loader");

function showLoader() {
    loader.show();
}

function hideLoader() {
    loader.hide();
}

$(function () {

    console.log("Home.js Loaded");

  

    function showAlert(icon, title, message) {

        var validIcons = ["success", "error", "warning", "info", "question"];

        // Only message passed
        if (arguments.length === 1) {
            message = icon;
            title = "Error";
            icon = "error";
        }

        // Title + Message passed
        else if (arguments.length === 2) {
            message = title;
            title = icon;
            icon = "error";
        }

        // Invalid icon passed
        if ($.inArray(icon, validIcons) === -1) {
            message = icon;
            title = "Error";
            icon = "error";
        }

        Swal.fire({
            icon: icon,
            title: title,
            html: message,
            confirmButtonText: "OK",
            allowOutsideClick: false,
            allowEscapeKey: false
        });
    }

    function getToken() {
        return $('input[name="__RequestVerificationToken"]').first().val();
    }

    hideLoader();

    //=========================================================
    // FIND MY IP
    //=========================================================

    $('#searchKey').select2({

        placeholder: "Type App Code / App Name / Primary IP",

        minimumInputLength: 2,

        allowClear: true,

        dropdownParent: $('#findIpModal'),

        ajax: {

            url: "/Home/GetServerDataSuggestions",

            dataType: "json",

            delay: 300,

            data: function (params) {

                return {

                    term: params.term,
                    dbLanguage: $("#DatabaseLanguageId").val(),   // Added
                    page: params.page || 1

                };

            },

            processResults: function (data) {

                return {

                    results: data.items,

                    pagination: {

                        more: data.hasMore

                    }

                };

            }

        }

    });

    //---------------------------------------------------------
    $(document).on("submit", "#findIpForm", function (e) {

        e.preventDefault();

        var selectedIp = $("#searchKey").val();

        if (!selectedIp) {
            Swal.fire({
                icon: "warning",
                title: "Warning",
                text: "Please select IP."
            });
            return;
        }

        $("#IPAddress").val(selectedIp);

        var modal = bootstrap.Modal.getInstance(document.getElementById("findIpModal"));
        if (modal) {
            modal.hide();
        }

        $("#DatabaseName")
            .empty()
            .append('<option value="">-- Select Database --</option>');

        $("#SID")
            .empty()
            .append('<option value="">-- Select SID --</option>');

        $("#sidDiv").addClass("hidden");
        $("#buttonDiv").addClass("hidden");

        Swal.fire({
            icon: "success",
            title: "Success",
            text: "IP Address selected successfully.",
            timer: 1500,
            showConfirmButton: false
        });

    });




    //---------------------------------------------------------

    document
        .getElementById("findIpModal")
        .addEventListener("hidden.bs.modal", function () {

            $("#searchKey")
                .val(null)
                .trigger("change");

            $("#relatedIpResult").text("");

        });


    $(document).on("click", "#btnFindIP", function () {

        sessionStorage.setItem("OpenFindIPModal", "true");

        window.location.href = "/Home/Index";
    });


    $(function () {

        if (sessionStorage.getItem("OpenFindIPModal") === "true") {

            sessionStorage.removeItem("OpenFindIPModal");

            var modal = new bootstrap.Modal(document.getElementById("findIpModal"));
            modal.show();
        }

    });
    //=========================================================
    // GET DATA
    //=========================================================
    
    $(document).on("submit", "#ConfigForm", function (e) {

        var ip = $.trim($("#IPAddress").val());
        var databaseLanguageId = $("#DatabaseLanguageId").val();

        // Trim value
        $("#IPAddress").val(ip);

        // IP Validation
        if (ip.length === 0) {
            e.preventDefault();
            showAlert("warning", "Warning", "Please enter IP Address.");
            $("#IPAddress").focus();
            return false;
        }
        // var ipRegex = /^(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}$/;

        // if (!ipRegex.test(ip)) {
        //     e.preventDefault();
        //     showAlert("warning", "Warning", "Please enter a valid IP Address.");
        //     $("#IPAddress").focus();
        //     return false;
        // }
        // Database Language Validation
        if (!databaseLanguageId || databaseLanguageId === "") {
            e.preventDefault();
            showAlert("warning", "Warning", "Please select Database Language.");
            $("#DatabaseLanguageId").focus();
            return false;
        }

        // Prevent multiple submit
        $(this).find(":submit").prop("disabled", true);

        showLoader();

        // Allow normal form submit
        return true;
    });

    //=========================================================
    // DATABASE CHANGE
    //=========================================================

    $(document).on("change", "#DatabaseName", function () {

        var database = $.trim($(this).val());

        if (!database) {
            hideLoader();
            $("#sidDiv").addClass("hidden");
            $("#buttonDiv").addClass("hidden");
            return;
        }

        showLoader();

        $.ajax({
            url: "/Home/GetDatabaseDetails",
            type: "POST",
            data: {
                __RequestVerificationToken: getToken(),
                IPAddress: $("#IPAddress").val(),
                DatabaseName: database,
                DatabaseLanguageId: $("#DatabaseLanguageId").val()
            },

            success: function (res) {

                hideLoader();

                if (!res.success) {

                    $("#SID").empty();

                    $("#sidDiv").addClass("hidden");
                    $("#buttonDiv").addClass("hidden");

                    showAlert(
                        "error",
                        "Error",
                        res.message || "Unable to load database details."
                    );

                    return;
                }

                $("#SID").empty().append(
                    $("<option>")
                        .val("")
                        .text("-- Select SID --")
                );

                if (res.sidList && res.sidList.length > 0) {
                    $.each(res.sidList, function (i, item) {
                        $("#SID").append(
                            $("<option>")
                                .val(item)
                                .text(item)
                        );
                    });
                }

                $("#sidDiv").toggleClass("hidden", !res.showSID);
                $("#buttonDiv").toggleClass("hidden", !res.showButtons);

                if (res.errorMessages && res.errorMessages.length > 0) {
                    showAlert(
                        "warning",
                        "Warning",
                        res.errorMessages.join("<br/>")
                    );
                }
            },

            error: function () {

                hideLoader();

                $("#SID").empty();
                $("#sidDiv").addClass("hidden");
                $("#buttonDiv").addClass("hidden");

                showAlert(
                    "error",
                    "Error",
                    "Unable to communicate with server."
                );
            }
        });
    });



   

});

$(document).ready(function () {

    var error = $("#serverError").val();

    if (error && $.trim(error) !== "") {

        showAlert(
            "error",
            "Error",
            error
        );

    }
    const loader = $("#Loader");

    function showLoader() {
        loader.show();
    }

            //  btnTest
            $("#btnTest").click(function (e) {

                e.preventDefault();

                var ipAddressId = $.trim($("#IPAddress").val());
                var dbName = $.trim($("#DatabaseName").val());
                var sid = $.trim($("#SID").val());
               var dbLanguage = $.trim($("#DatabaseLanguageId").val());


                // IP Address Validation
                if (ipAddressId === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select IP Address."
                    });
                    return;
                }

                // Database Validation
                if (dbName === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select Database Name."
                    });
                    return;
                }

                // Database Language Validation
                if (dbLanguage === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select Database Language."
                    });
                    return;
                }

                // SID Validation (Only for Oracle)
                if (dbLanguage === "Oracle" && sid === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select SID."
                    });
                    return;
                }
                showLoader();
                $.ajax({
                    url: "/Home/TestConnection",
                    type: "POST",
                    dataType: "json",
                    data: {
                        __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val(),
                        ipAddressId: ipAddressId,
                        dbName: dbName,
                        sid: sid,
                        dbLanguage: dbLanguage
                    },
                    beforeSend: function () {
                        $("#btnTest").prop("disabled", true);
                    },
                    complete: function () {
                        $("#btnTest").prop("disabled", false);
                    },
                    success: function (response) {
                        hideLoader();
                        if (response.status === "Success") {

                            Swal.fire({
                                icon: "success",
                                title: "Success",
                                text: response.message,
                                allowOutsideClick: false
                            });

                        } else {

                            Swal.fire({
                                icon: "error",
                                title: "Connection Failed",
                                text: response.message,
                                allowOutsideClick: false
                            });

                        }
                    },
                    error: function (xhr) {
                        hideLoader();
                        var message = "Something went wrong.";

                        if (xhr.responseJSON && xhr.responseJSON.message) {
                            message = xhr.responseJSON.message;
                        }

                        Swal.fire({
                            icon: "error",
                            title: "Error",
                            text: message,
                            allowOutsideClick: false
                        });
                    }
                });

            });


            // btnCreate
            $("#btnCreate").click(function (e) {

                e.preventDefault();

                var ipAddressId = $.trim($("#IPAddress").val());
                var dbName = $.trim($("#DatabaseName").val());
                var sid = $.trim($("#SID").val());
                var dbLanguage = $.trim($("#DatabaseLanguageId").val());

            
                // IP Address Validation
                if (ipAddressId === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select IP Address."
                    });
                    return;
                }

                // Database Validation
                if (dbName === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select Database Name."
                    });
                    return;
                }

                // Database Language Validation
                if (dbLanguage === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select Database Language."
                    });
                    return;
                }

                // SID Validation (Only for Oracle)
                if (dbLanguage === "Oracle" && sid === "") {
                    Swal.fire({
                        icon: "warning",
                        title: "Validation",
                        text: "Please select SID."
                    });
                    return;
                }
                showLoader();
                $.ajax({
                    url: "/Home/CreateConnection",
                    type: "POST",
                    dataType: "json",
                    data: {
                        __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val(),
                        ipAddressId: ipAddressId,
                        dbName: dbName,
                        sid: sid,
                        dbLanguage: dbLanguage
                    },
                    beforeSend: function () {
                        $("#btnCreate").prop("disabled", true);
                    },
                    complete: function () {
                        $("#btnCreate").prop("disabled", false);
                    },
                    success: function (response) {
                        hideLoader();
                        if (response.success) {

                            Swal.fire({
                                icon: "success",
                                title: "Connection Successful",
                                text: "Database connection established. Loading the next page...",
                                timer: 1500,
                                showConfirmButton: false,
                                allowOutsideClick: false,
                                allowEscapeKey: false
                            }).then(function () {

                                showLoader();

                                setTimeout(function () {
                                    window.location.href = response.redirectUrl;
                                }, 100);

                            });

                        } else {

                            Swal.fire({
                                icon: "error",
                                title: "Connection Failed",
                                text: response.message,
                                allowOutsideClick: false
                            });

                        }
                    },
                    error: function (xhr) {
                        hideLoader();
                        var message = "Something went wrong.";

                        if (xhr.responseJSON && xhr.responseJSON.message) {
                            message = xhr.responseJSON.message;
                        }

                        Swal.fire({
                            icon: "error",
                            title: "Error",
                            text: message,
                            allowOutsideClick: false
                        });
                    }
                });

            });



        // btnClear
          $("#btnClear").click(function (e) {

            e.preventDefault();

            Swal.fire({
                title: "Are you sure?",
                text: "This will clear all selected values.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes, Clear",
                cancelButtonText: "Cancel"
            }).then(function (result) {

                if (result.isConfirmed) {
                    showLoader();

                    $.ajax({
                        url: "/Home/ClearDatabaseList",
                        type: "POST",
                        data: {
                            __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val()
                        },
                        success: function () {
                            hideLoader();
                            window.location.href = "/Home/Index";

                        },
                        error: function () {

                            Swal.fire({
                                icon: "error",
                                title: "Error",
                                text: "Unable to clear data."
                            });

                        }
                    });

                }

            });

        });





});