
function redirectToListOracle() {
    window.location.href = '/DBConfiguration/Listoracle';
}

function showError(message) {
    document.getElementById("errorText").value = message;
    $("#errorModal").modal("show");
}

function validateInput(input) {
    const errorMessage = document.getElementById('error-message');
    errorMessage.style.display = input.value ? 'none' : 'block';
}


function checkQuery() {
    $('#btnSubmit, #btnapprove, #btnReject, #btnprocess').hide();
    $('#divReason, #radioDivContainer, #grdTable_hide').hide();

    let status = $("#viewStatus").val();




    if (status === 'Approved') {
        $('#btnSubmit').show();
        $('#radioDiv').hide();
        $('#txtareaQuery').prop('readonly', true);
    }
    else if (status === 'Pending') {
        $('#btnSubmit').hide();
        $('#radioDiv').hide();
        $('#txtareaQuery').prop('readonly', true);
        $('#btnapprove').show();
    }
    else {
        $('#btnapprove').show();
        $('#divReason').show();
        $('#radioDivContainer').show();
    }



}

$(document).ready(function () {

    let isExecuting = false;
    let wakeLock = null;
    let isAllowed = true;
    let keepAliveInterval = null;
    let suppressLoader = false;
    let sessionKeepAlive = null;
    let lastRightClickTime = 0;

    checkQuery();

    $("#Loader").hide();

    $('input[name="queryType"]').change(function () {
        let selectedValue = $('input[name="queryType"]:checked').val();
        let noteText = "";

        if (selectedValue === "DML") {
            noteText = "*Under DML query execution, kindly enclose the query with ; ";
        }
        else if (selectedValue === "DDL") {
            noteText = "*Under DDL query execution, kindly enclose only one query at a time.";
        }

        $("#queryNote").html(noteText);
    });

    $('#txtareaQuery').on('input', function () {
        checkQuery();
    });

    $(document).on('click', '#btnBack', function () {
        redirectToListOracle();
    });

    $(document).on('input', '#TicketInput', function () {
        validateInput(this);
    });

    $(document).on('keydown', function (e) {

        if ($(e.target).is('#txtareaQuery')) {
            if (e.ctrlKey && e.key === "Enter") {
                e.preventDefault();
                $("#btnRaiseQuery").trigger("click");
            }
            return;
        }

        if (e.key === "Enter") {
            e.preventDefault();
            $("#btnRaiseQuery").trigger("click");
        }
    });

    let FILEID = $("#query2").val();
    let dbType = $("#commandType").val();
    let queryId = $("#queryId").val();
    let TICKETID = $("#ticketId").val();
    let status = $("#statusVal").val();
    let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();


    // ===============================
    // SUBMIT BUTTON
    // ===============================
    $("#btnSubmit").click(function (e) {

        e.preventDefault();
        $('#grdTable_hide').hide();




        let querytext = $('#txtareaQuery').val().trim();

        if (!querytext) {
            Swal.fire({
                icon: 'warning',
                title: 'Missing Query',
                text: 'Please enter query.'
            });
            return;
        }

        startExecution();


        let FILEID = $("#query2").val();
        let dbType = $("#commandType").val();
        let queryId = $("#queryId").val();
        let TICKETID = $("#ticketId").val();
        let status = $("#statusVal").val();
        let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();

        let firstWord = querytext.split(/\s+/)[0].toUpperCase();

        // =======================
        // SELECT
        // =======================
        if (firstWord === "SELECT") {

            stopExecution();
            releaseTransactionLock();

            Swal.fire({
                icon: 'error',
                title: 'Invalid Operation',
                text: 'SELECT Not allowed'
            });

        
            return;
        }

        // =======================
        // DML / DDL QUERY
        // =======================
        let urlstring = "";

        if (dbType === 'DML') {
            startKeepAlive();
            urlstring = "/DBManualConfiguration/DMLUpdateQueryOracle";
        }
        else {
            stopExecution();
            releaseTransactionLock();

            Swal.fire({
                icon: 'error',
                title: 'Invalid Operation',
                text: 'Unsupported database operation type!'
            });

            return;
        }

        ajaxcall1(urlstring, querytext, dbType, queryId);
    });




    // ===============================
    // DML / DDL
    // ===============================


    function redirectToStatus(type, message) {

        let icon = "error";
        let title = "Error";

        if (type === "Success") {
            icon = "success";
            title = "Success";
        }
        else if (type === "SessionExpired") {
            icon = "warning";
            title = "Session Expired";
        }

        Swal.fire({
            icon: icon,
            title: title,
            text: message || "Something went wrong.",
            allowOutsideClick: false,
            allowEscapeKey: false,
            confirmButtonText: "OK"
        }).then(function () {

            if (type === "SessionExpired") {
                window.location.href = "/Login/Index";
                return;
            }

            const successPageUrl = $("#successPageUrl").val();

            window.location.href =
                successPageUrl +
                "?status=" + encodeURIComponent(type) +
                "&message=" + encodeURIComponent(message || "Something went wrong.");
        });
    }
    function ajaxcall1(urlstring, querytext, dbType, queryId) {
        let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();

        startExecution();

        $.ajax({
            url: urlstring,
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify({
                querytext: querytext,
                Command_Type: dbType,
                queryId: queryId,
                DB_LANGUAGE_ID: DB_LANGUAGE_ID
            }),

            success: function (data) {

                stopExecution();
                $('#resultSection').show();

                if (data.statuss === "PendingConfirmation") {

                    suppressLoader = true;
                    startExecution();

                    let affectedRowsHtml =
                        "<p class='affected-title'><strong>Affected Rows per Query:</strong></p><ul>";

                    data.affectedRowsList.forEach((rows, index) => {
                        affectedRowsHtml +=
                            `<li class="affected-item">Query ${index + 1}: ${rows} rows affected</li>`;
                    });

                    affectedRowsHtml += "</ul>";

                    $('#resultMessage')
                        .html("Queries executed successfully. Confirm to commit or rollback the changes.")
                        .removeClass('alert-danger')
                        .addClass('alert-success');

                    $('#confirmTransaction').show().prop('disabled', false);
                    $('#rollbackTransaction').show().prop('disabled', false);

                    $('#confirmationModal .modal-body').html(affectedRowsHtml);
                    $('#confirmationModal').modal('show');
                }
                else if (data.statuss === "Success") {
                    releaseTransactionLock();
                    redirectToStatus("Success", "Query has been executed successfully.");
                }
                else if (data.statuss === "Failure") {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Query execution failed.");
                }
                else if (data.statuss === "SessionExpired") {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Session has expired. Please login again.");
                }
                else if (data.statuss === "InvalidCommandType") {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Invalid command type.");
                }
                else if (data.statuss === "Error") {
                    releaseTransactionLock();
                    redirectToStatus("Error", data.message);
                }
                else {
                    releaseTransactionLock();
                    redirectToStatus("Error", data.errorMessage || "Unknown error occurred.");
                }
            },

            error: function (xhr) {

                stopExecution();
                releaseTransactionLock();

                const errorMessage =
                    xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "An error occurred while executing the queries.";

                redirectToStatus("Error", errorMessage);
            },

            complete: function () {
              
                $("#Loader").hide();
            }
        });
    }







    // ===============================
    // Commit
    // ===============================
    $('#confirmTransaction').on('click', function () {

        suppressLoader = false;
        startExecution();

        let FILEID = $("#query2").val();
        let queryId = $("#queryId").val();
        let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();
        let querytext = $('#txtareaQuery').val().trim();
        let TICKETID = $("#ticketId").val();

        $.ajax({
            url: '/DBManualConfiguration/ConfirmTransaction',
            type: 'POST',
            contentType: "application/json",
            data: JSON.stringify({
                decision: "commit",
                queryId: queryId,
                QueryText: querytext,
                DB_LANGUAGE_ID: DB_LANGUAGE_ID,
                TICKETID: TICKETID
            }),

            success: function (response) {
                stopExecution();
                $('#confirmationModal').modal('hide');

                if (response.status === "Committed") {
                    releaseTransactionLock();
                    stopExecution();
                    redirectToStatus("Success", "Transaction committed successfully.");
                }
                else if (response.status === "Error") {
                    releaseTransactionLock();
                    stopExecution();
                    redirectToStatus("Error", response.message);
                }
                else if (response.status === "SessionExpired") {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Your session has expired. Please log in again.");
                }
                else {
                    releaseTransactionLock();
                    redirectToStatus("Error", response.status || "Unexpected status received.");
                }
            },

            error: function (xhr) {

                $('#confirmationModal').modal('hide');
                stopExecution();
                releaseTransactionLock();

                const errorMessage =
                    xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "An error occurred while processing the transaction.";

                redirectToStatus("Error", errorMessage);
            },

            complete: function () {
                stopExecution();
                releaseTransactionLock();
                $("#Loader").hide();
            }
        });

    });









    // ===============================
    // Rollback
    // ===============================
    $('#rollbackTransaction').on('click', function () {

        suppressLoader = false;
        startExecution();

        let FILEID = $("#query2").val();
        let queryId = $("#queryId").val();
        let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();
        let querytext = $('#txtareaQuery').val().trim();
        let TICKETID = $("#ticketId").val();


        $.ajax({
            url: '/DBManualConfiguration/ConfirmTransaction',
            type: 'POST',
            contentType: "application/json",
            data: JSON.stringify({
                decision: "rollback",
                queryId: queryId,
                QueryText: querytext,
                DB_LANGUAGE_ID: DB_LANGUAGE_ID,
                TICKETID: TICKETID
            }),

            success: function (data) {
                stopExecution();
                $('#confirmationModal').modal('hide');

                if (data.status === "RolledBack") {
                    releaseTransactionLock();
                    redirectToStatus("Success", "Transaction rolled back successfully.");
                }
                else if (data.status === "Error") {
                    releaseTransactionLock();
                    redirectToStatus("Error", data.message);
                }
                else if (data.status === "SessionExpired") {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Your session has expired. Please log in again.");
                }
                else {
                    releaseTransactionLock();
                    redirectToStatus("Error", "Unexpected response from the server.");
                }
            },

            error: function (xhr) {

                $('#confirmationModal').modal('hide');
                stopExecution();
                releaseTransactionLock();

                const errorMessage =
                    xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "An error occurred while rolling back the transaction.";

                redirectToStatus("Error", errorMessage);
            },

            complete: function () {
                stopExecution();
                releaseTransactionLock();
                $("#Loader").hide();
            }
        });

    });











    var columns = [];

    var t0;


    var t0;
    var count = 1;



    // ================= START =================
    function startExecution() {
        isExecuting = true;
        sessionStorage.setItem("isExecuting", "true");
        showFullLock();
    }

    // ================= STOP =================
    function stopExecution() {
        isExecuting = false;
        sessionStorage.removeItem("isExecuting");
        removeFullLock();
    }

    function removeFullLock() {
        let lockDiv = document.getElementById("bankLock");
        if (lockDiv) lockDiv.remove();
        $("#Loader").hide();
    }

    function showFullLock() {
        if (suppressLoader) return;
        $("#Loader").show();
    }



    // ======================================================
    // BLOCK F5 / CTRL+R / ALT+F4
    // ======================================================
    $(document).on("keydown", function (e) {

        if (!isExecuting) {
            return;
        }

        if (
            e.key === "F5" ||
            (e.ctrlKey && (e.key === "r" || e.key === "R")) ||
            (e.altKey && e.key === "F4")
        ) {

            e.preventDefault();
            e.stopPropagation();

            // Do not show multiple popups
            if (Swal.isVisible()) {
                return false;
            }

            Swal.fire({
                icon: "warning",
                title: "Transaction Active",
                text: "Please commit or rollback before leaving this page.",
                timer: 1500,
                showConfirmButton: false,
                timerProgressBar: true
            });

            return false;
        }
    });


    // ======================================================
    // BLOCK NORMAL CLICK
    // ======================================================
    document.addEventListener("click", function (e) {

        if (!isExecuting) {
            return;
        }


        // Allow Swal popup and buttons
        if ($(e.target).closest(".swal2-container").length) {
            return;
        }


        // Allow everything inside Confirmation Modal
        if ($(e.target).closest("#confirmationModal").length) {
            return;
        }


        // Block Submit button
        if ($(e.target).closest("#btnSubmit").length) {

            e.preventDefault();
            e.stopPropagation();

            return;
        }


        // Block all other clicks
        e.preventDefault();
        e.stopPropagation();


        // Don't create multiple Swal
        if (Swal.isVisible()) {
            return;
        }


        Swal.fire({
            icon: "warning",
            title: "Transaction Active",
            text: "Please Commit or Rollback first.",
            timer: 1500,
            showConfirmButton: false,
            timerProgressBar: true
        });

    }, true);


    //// ======================================================
    //// BLOCK RIGHT CLICK
    //// ======================================================
    //document.addEventListener("contextmenu", function (e) {

    //    if (!isExecuting) {
    //        return;
    //    }


    //    // Allow Swal
    //    if ($(e.target).closest(".swal2-container").length) {
    //        return;
    //    }


    //    // Allow Confirmation Modal
    //    if ($(e.target).closest("#confirmationModal").length) {
    //        return;
    //    }


    //    e.preventDefault();
    //    e.stopPropagation();


    //    // Don't create multiple Swal
    //    if (Swal.isVisible()) {
    //        return;
    //    }


    //    Swal.fire({
    //        icon: "warning",
    //        title: "Blocked",
    //        text: "Right click disabled during transaction.",
    //        timer: 1500,
    //        showConfirmButton: false,
    //        timerProgressBar: true
    //    });

    //}, true);


    // ======================================================
    // BACK BUTTON BLOCK
    // ======================================================
    history.pushState(null, null, location.href);

    window.onpopstate = function () {

        if (!isExecuting) {
            return;
        }


        Swal.fire({
            icon: "warning",
            title: "Transaction Active",
            text: "Back is not allowed! Please Commit or Rollback.",
            timer: 1500,
            showConfirmButton: false,
            timerProgressBar: true
        });


        // Stay on same page
        history.pushState(null, null, location.href);
    };



    // ======================================================
    // RELEASE TRANSACTION LOCK
    // ======================================================
    function releaseTransactionLock() {

        if (sessionKeepAlive) {

            clearInterval(sessionKeepAlive);

            sessionKeepAlive = null;
        }
    }


    // ======================================================
    // FORCE LOCK
    // ======================================================
    setInterval(function () {

        if (
            isExecuting &&
            !document.getElementById("bankLock")
        ) {

            showFullLock();
        }

    }, 500);


    // ======================================================
    // BLOCK BROWSER REFRESH / CLOSE
    // ======================================================
    window.addEventListener("beforeunload", function (e) {

        if (!isExecuting) {
            return;
        }


        e.preventDefault();

        e.returnValue = "";

        return "";
    });


    // ======================================================
    // RESTORE AFTER RELOAD
    // ======================================================
    window.addEventListener("load", function () {

        if (sessionStorage.getItem("pendingPopup") === "true") {

            // Transaction still active
            isExecuting = true;

            sessionStorage.setItem("isExecuting", "true");


            // Hide all other buttons
            $("#btnSubmit").hide();
            $("#btnapprove").hide();
            $("#btnprocess").hide();
            $("#btnBack").hide();


            // Show ONLY Commit / Rollback
            $("#confirmTransaction")
                .show()
                .prop("disabled", false);

            $("#rollbackTransaction")
                .show()
                .prop("disabled", false);


            // Keep modal static
            $("#confirmationModal").modal({
                backdrop: "static",
                keyboard: false
            });


            $("#confirmationModal").modal("show");


            // Keep Loader active
            showFullLock();
        }
    });



    // ================= right click block =================
    window.document.addEventListener("contextmenu", function (e) {
       


        if (!isExecuting) {
            return;
        }

             if ($(e.target).closest('#confirmationmodal').length) return;
             if ($(e.target).closest('#btnsubmit').length) return;

             //swal.fire({
             //    icon: 'warning',
             //    title: 'blocked',
             //    text: 'right click disabled during transaction.'
             //});


        Swal.fire({
            icon: "warning",
            title: "Transaction Active",
            text: "Right click disabled during transaction.",
            timer: 1500,
            showConfirmButton: false,
            timerProgressBar: true
        });


        e.preventDefault();
         });


    // ================= KEEP ALIVE =================
    function startKeepAlive() {

        if (sessionKeepAlive) clearInterval(sessionKeepAlive);

        sessionKeepAlive = setInterval(function () {
            $.ajax({
                url: '/DBConfiguration/KeepSessionAlive',
                type: 'POST',
                success: function (res) {

                    if (res.status === "dead") {

                        clearInterval(sessionKeepAlive);
                        releaseTransactionLock();

                        redirectToStatus(
                            "Error",
                            "The database transaction has expired or was lost."
                        );
                    }
                }
            });
        }, 300000);
    }


    function releaseTransactionLock() {
        if (sessionKeepAlive) {
            clearInterval(sessionKeepAlive);
            sessionKeepAlive = null;
        }
    }


    // ================= FORCE LOCK =================
    setInterval(() => {
        if (isExecuting && !document.getElementById("bankLock")) {
            showFullLock();
        }
    }, 500);


    window.addEventListener("beforeunload", function (e) {
        if (isExecuting) {
            e.preventDefault();
            e.returnValue = 'Transaction in progress!';
        }
    });


    // $("#btnapprove").click(function (e) {
    //     e.preventDefault();

    //     var querytext = $('#txtareaQuery').val().trim();
    //     var queryreason = $('#txtqueryReason').val().trim();
    //     var TicketInput = $('#TicketInput').val().trim();

    //     if (!querytext) {
    //         Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Query cannot be empty.' });
    //         return;
    //     }

    //     if (!queryreason) {
    //         Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Query Reason cannot be empty.' });
    //         return;
    //     }

    //     if (!TicketInput) {
    //         Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Ticket number is required.' });
    //         return;
    //     }

    //     if (/<[^>]*>/.test(queryreason)) {
    //         Swal.fire({ icon: 'error', title: 'Error', text: 'HTML tags are not allowed in Query Reason.' });
    //         return;
    //     }

    //     if (!/^\d+$/.test(TicketInput) && TicketInput !== 'Emergency') {
    //         Swal.fire({
    //             icon: 'warning',
    //             title: 'Validation Error',
    //             text: 'Ticket must be numeric only or exactly Emergency.'
    //         });
    //         return;
    //     }

    //     if (TicketInput.length > 10) {
    //         Swal.fire({
    //             icon: 'warning',
    //             title: 'Validation Error',
    //             text: 'Ticket must be max 10 digits.'
    //         });
    //         return;
    //     }

    //     var upperQuery = querytext.toUpperCase();

    //     if (upperQuery.startsWith("SELECT")) {
           
    //         Swal.fire({
    //             icon: 'warning',
    //             title: 'SELECT',
    //             text: ' select Query Not Allowed.'
    //         });
            
    //         return;
    //     }

    //     var queryType = $('input[name="queryType"]:checked').val();

    //     if (!queryType) {
    //         Swal.fire({
    //             icon: 'warning',
    //             title: 'Query Type Missing',
    //             text: 'Please select Query type.'
    //         });
    //         return;
    //     }

    //     proceedWithValidation(querytext, queryType, queryreason, TicketInput);
    // });




    // function proceedWithValidation(querytext, queryType, queryreason, TicketInput) {

    //     // Only DML Allowed
    //     if (queryType !== "DML") {

    //         Swal.fire({
    //             icon: "error",
    //             title: "Invalid Query Type",
    //             text: "Only DML queries are allowed for validation."
    //         });

    //         resetButtons();
    //         return;
    //     }

    //     var validationUrl = $("#validateOracleQueryUrl").val();

    //     var token = $('input[name="__RequestVerificationToken"]').val();

    //     $("#btnBack").hide();
    //     $("#btnapprove").hide();
    //     $("#btnprocess").show();
    //     $("#Loader").show();
    //     $.ajax({
    //         url: validationUrl,
    //         type: "POST",
    //         headers: {
    //             "__RequestVerificationToken": token
    //         },
    //         data: {
    //             __RequestVerificationToken: token,
    //             queryText: querytext
    //         },

    //         success: function (response) {
    //             $("#Loader").hide();
    //             if (response.sessionExpired) {

    //                 Swal.fire({
    //                     icon: "warning",
    //                     title: "Session Expired",
    //                     text: "Please login again."
    //                 }).then(function () {
    //                     window.location.href = $("#logoutUrl").val();
    //                 });

    //                 return;
    //             }

    //             if (response.status === true) {

    //                 callInsertQuery(querytext, queryType, queryreason, TicketInput);

    //             } else {

    //                 Swal.fire({
    //                     icon: "error",
    //                     title: "Validation Failed",
    //                     text: response.errors
    //                         ? response.errors.join(", ")
    //                         : "Unknown validation error."
    //                 });

    //                 resetButtons();
    //             }
    //         },

    //         error: function () {
    //             $("#Loader").hide();

    //             Swal.fire({
    //                 icon: "error",
    //                 title: "Validation Error",
    //                 text: "Error during validation."
    //             });

    //             resetButtons();
    //         }
    //     });
    // }


    // -------------------------------------abhi------------------------




    // $("#btnapprove").on("click", function () {

    //     var queryType = $('input[name="queryType"]:checked').val();

    //     var TicketInput = $("#TicketInput").val().trim();

    //     // Validate Ticket ID
    //     if (TicketInput === "") {

    //         $("#ticket-error-message").removeClass("d-none");

    //         Swal.fire({
    //             icon: "warning",
    //             title: "Ticket ID Required",
    //             text: "Please enter Ticket ID."
    //         });

    //         return;
    //     }

    //     $("#ticket-error-message").addClass("d-none");

    //     // Collect all query groups
    //     var queryList = getQueryList();

    //     if (queryList === null || queryList.length === 0) {

    //         return;
    //     }

    //     console.log("Query List:", queryList);

    //     // Validate all queries
    //     proceedWithValidation(
    //         queryList,
    //         queryType,
    //         TicketInput
    //     );

    // });


    let queryCount = 1;

    // Store original panel as template
    const queryTemplate = $('#queryPanels .query-panel')
        .first()
        .clone(false, false);

    // Expand / Collapse panel
    function setPanelState(panel, isOpen) {

        panel.toggleClass('active', isOpen);

        panel.find('.btn-collapse-query')
            .attr('aria-expanded', String(isOpen));
    }

    // Collapse all panels
    function collapseAllPanels() {

        $('#queryPanels .query-panel').each(function () {

            setPanelState($(this), false);

        });
    }

    // Add Query
    $('#btnAddQuery').on('click', function () {

        queryCount++;

        const newPanel = queryTemplate.clone(false, false);

        newPanel.attr('data-query-id', queryCount);

        // Update all IDs and corresponding labels
        newPanel.find('[id]').each(function () {

            const oldId = $(this).attr('id');

            const newId = oldId + '_' + queryCount;

            newPanel.find('label[for="' + oldId + '"]')
                .attr('for', newId);

            $(this).attr('id', newId);

        });

        // Update collapse body ID
        newPanel.find('.query-panel-collapse')
            .attr('id', 'queryBody_' + queryCount);

        newPanel.find('.btn-collapse-query')
            .attr('aria-controls', 'queryBody_' + queryCount)
            .attr('aria-expanded', 'true');

        // Clear all input values
        newPanel.find('textarea, input').val('');

        newPanel.find('.query-note').empty();

        newPanel.find('.query-error').addClass('d-none');

        newPanel.find('.query-textarea, .query-reason')
            .removeClass('query-invalid');

        // Update query number
        newPanel.find('.query-number')
            .text(queryCount);

        // Add remove button
        newPanel.find('.panel-controls').prepend(
            '<button type="button" class="btn-remove-query">Remove</button>'
        );

        // Collapse previous panels
        collapseAllPanels();

        // Expand new panel
        setPanelState(newPanel, true);

        // Append new panel
        $('#queryPanels').append(newPanel);

        // Focus query textarea
        newPanel.find('.query-textarea').trigger('focus');

    });


    // Expand / Collapse
    $('#queryPanels').on('click', '.btn-collapse-query', function () {

        const panel = $(this).closest('.query-panel');

        const isOpen = panel.hasClass('active');

        collapseAllPanels();

        setPanelState(panel, !isOpen);

    });


    // Remove Query
    $('#queryPanels').on('click', '.btn-remove-query', function () {

        const panel = $(this).closest('.query-panel');

        const wasOpen = panel.hasClass('active');

        if ($('#queryPanels .query-panel').length <= 1) {

            Swal.fire({
                icon: 'warning',
                title: 'Cannot Remove',
                text: 'At least one query is required.'
            });

            return;
        }

        panel.remove();

        // Recalculate displayed query numbers
        $('#queryPanels .query-panel').each(function (index) {

            $(this).find('.query-number').text(index + 1);

        });

        if (wasOpen) {

            collapseAllPanels();

            setPanelState(
                $('#queryPanels .query-panel').last(),
                true
            );

        }

    });


    // Collect all queries and reasons
    function getQueryList() {

        var queryList = [];

        var isValid = true;

        $('#queryPanels .query-panel').each(function (index) {

            var queryItem = $(this);

            var queryText = queryItem
                .find('.query-textarea')
                .val()
                .trim();

            var queryReason = queryItem
                .find('.query-reason')
                .val()
                .trim();

            // Reset validation
            queryItem.find('.query-error')
                .addClass('d-none');

            queryItem.find('.query-textarea, .query-reason')
                .removeClass('query-invalid');

            // Validate query
            if (queryText === '') {

                queryItem.find('.query-textarea')
                    .addClass('query-invalid');

                isValid = false;

            }

            // Validate reason
            if (queryReason === '') {

                queryItem.find('.query-reason')
                    .addClass('query-invalid');

                isValid = false;

            }

            if (queryText === '' || queryReason === '') {

                queryItem.find('.query-error')
                    .removeClass('d-none');

                // Open invalid panel
                collapseAllPanels();

                setPanelState(queryItem, true);

            }

            // Collect data
            queryList.push({

                QueryNo: index + 1,

                QueryText: queryText,

                QueryReason: queryReason

            });

        });

        if (!isValid) {

            Swal.fire({
                icon: 'warning',
                title: 'Validation Failed',
                text: 'Please enter Query Text and Query Reason for all queries.'
            });

            return null;

        }

        return queryList;

    }


    // Approve / Send button
    $('#btnapprove').on('click', function () {

        var queryType = $('input[name="queryType"]:checked').val();

        var TicketInput = $('#TicketInput').val().trim();

        // Validate Ticket ID
        if (TicketInput === '') {

            $('#ticket-error-message').removeClass('d-none');

            Swal.fire({
                icon: 'warning',
                title: 'Ticket ID Required',
                text: 'Please enter Ticket ID.'
            });

            return;

        }

        $('#ticket-error-message').addClass('d-none');

        // Collect all queries
        var queryList = getQueryList();

        if (queryList === null || queryList.length === 0) {

            return;

        }

        console.log('Query List:', queryList);

        // Continue existing validation process
        proceedWithValidation(
            queryList,
            queryType,
            TicketInput
        );

    });



    function proceedWithValidation(queryList, queryType, TicketInput) {

        // Only DML Allowed
        if (queryType !== "DML") {

            Swal.fire({
                icon: "error",
                title: "Invalid Query Type",
                text: "Only DML queries are allowed for validation."
            });

            resetButtons();
            return;
        }

        // Validate Query List
        if (!queryList || queryList.length === 0) {

            Swal.fire({
                icon: "warning",
                title: "Validation Failed",
                text: "Please enter at least one query."
            });

            resetButtons();
            return;
        }

        var validationUrl = $("#validateOracleQueryUrl").val();

        var token = $('input[name="__RequestVerificationToken"]').val();

        $("#btnBack").hide();
        $("#btnapprove").hide();
        $("#btnSubmit").hide();
        $("#btnprocess").show();
        $("#Loader").show();

        $("#btnAddQuery").prop("disabled", true);
        $(".btn-remove-query").prop("disabled", true);

        $(".query-textarea, .query-reason, #TicketInput")
            .prop("readonly", true);

        // Prepare MVC compatible data
        var requestData = {

            __RequestVerificationToken: token,

            queryType: queryType,

            TicketInput: TicketInput

        };

        // Add each query group
        $.each(queryList, function (index, item) {

            requestData["queryList[" + index + "].QueryNo"] =
                item.QueryNo;

            requestData["queryList[" + index + "].QueryText"] =
                item.QueryText;

            requestData["queryList[" + index + "].QueryReason"] =
                item.QueryReason;

        });

        $.ajax({

            url: validationUrl,

            type: "POST",

            headers: {
                "__RequestVerificationToken": token
            },

            data: requestData,

            success: function (response) {

                $("#Loader").hide();

                // Session Validation
                if (response.sessionExpired) {

                    Swal.fire({
                        icon: "warning",
                        title: "Session Expired",
                        text: "Please login again."
                    }).then(function () {

                        window.location.href = $("#logoutUrl").val();

                    });

                    return;
                }

                // All Queries Successfully Validated
                if (response.status === true) {

                    console.log("All query groups validated.");

                    callInsertQuery(
                        queryList,
                        queryType,
                        TicketInput
                    );

                } else {

                    Swal.fire({
                        icon: "error",
                        title: "Validation Failed",
                        text: response.errors
                            ? response.errors.join("\n")
                            : "Unknown validation error."
                    });

                    resetButtons();
                }

            },

            error: function () {

                $("#Loader").hide();

                Swal.fire({
                    icon: "error",
                    title: "Validation Error",
                    text: "Error during validation."
                });

                resetButtons();

            }

        });

    }




    function callInsertQuery(queryList, queryType, TicketInput) {

        var token = $('input[name="__RequestVerificationToken"]').val();

        if (!queryList || queryList.length === 0) {

            Swal.fire({
                icon: "warning",
                title: "Validation Failed",
                text: "At least one query is required."
            });

            resetButtons();
            return;
        }

        $("#Loader").show();

        $("#btnapprove").hide();
        $("#btnBack").hide();
        $("#btnprocess").show();

        var requestData = {

            __RequestVerificationToken: token,

            Command_Type: queryType,

            TicketInput: TicketInput

        };

        // Prepare complete query list
        $.each(queryList, function (index, item) {

            requestData["queryList[" + index + "].QueryNo"] =
                index + 1;

            requestData["queryList[" + index + "].QueryText"] =
                item.QueryText;

            requestData["queryList[" + index + "].QueryReason"] =
                item.QueryReason;

        });

        $.ajax({

            url: $("#insertQueryOracleUrl").val(),

            type: "POST",

            data: requestData,

            success: handleResponse,

            error: function () {

                $("#Loader").hide();

                Swal.fire({
                    icon: "error",
                    title: "Error",
                    text: "Error while submitting queries."
                });

                resetButtons();
            }

        });
    }



    function handleResponse(response) {

        $("#Loader").hide();

        if (!response || !response.statuss) {
            Swal.fire({
                icon: 'error',
                title: 'Error',
                text: 'Invalid response from server.'
            });
            resetButtons();
            return;
        }

        if (response.statuss === "Success") {
            Swal.fire({
                icon: 'success',
                title: 'Success',
                text: 'Query has been sent for approval successfully!'
            }).then(() => {
                window.location.href = $("#listOracleUrl").val();
            });
        }

        else if (response.statuss === "Failure") {
            Swal.fire({
                icon: 'error',
                title: 'Operation Failed',
                text: 'Operation failed. Please try again.'
            });
            resetButtons();
        }

        else if (response.statuss === "Failed") {
            Swal.fire({
                icon: 'error',
                title: 'Operation Failed',
                text: 'You cannot raise a query as employee and manager are same.'
            });
            resetButtons();
        }

        else if (response.statuss === "SessionExpired") {
            Swal.fire({
                icon: 'warning',
                title: 'Session Expired',
                text: 'Session expired. Redirecting to login...'
            }).then(() => {
                window.location.href = $("#logoutUrl").val();
            });
        }

        else if (response.statuss === "Error") {
            Swal.fire({
                icon: 'error',
                title: 'Error',
                text: response.message || 'Something went wrong.'
            });
            resetButtons();
        }

        else {
            Swal.fire({
                icon: 'error',
                title: 'Unknown Response',
                text: 'Unexpected response from server.'
            });
            resetButtons();
        }
    }


    function resetButtons() {
        $("#btnapprove").show();
        $("#btnprocess").hide();
        $("#btnBack").show();
    }



    // function callInsertQuery(querytext, queryType, queryreason, TicketInput) {

    //     var token = $('input[name="__RequestVerificationToken"]').val();
    //     $("#Loader").show();
    //     $.ajax({
    //         url: $("#insertQueryOracleUrl").val(),
    //         type: "POST",
    //         data: {
    //             __RequestVerificationToken: token,
    //             QueryText: querytext,
    //             Command_Type: queryType,
    //             queryreason: queryreason,
    //             TicketInput: TicketInput
    //         },
    //         success: handleResponse,
    //         error: function () {
    //             Swal.fire({
    //                 icon: "error",
    //                 title: "Error",
    //                 text: "Error while submitting."
    //             });
    //             resetButtons();
    //         }
    //     });
    // }














});












/*======================================================================*/

//Afzal


//function redirectToListOracle() {
//    window.location.href = '/DBConfiguration/Listoracle';
//}

//function showError(message) {
//    document.getElementById("errorText").value = message;
//    $("#errorModal").modal("show");
//}

//function validateInput(input) {
//    const errorMessage = document.getElementById('error-message');
//    errorMessage.style.display = input.value ? 'none' : 'block';
//}


//function checkQuery() {
//    $('#btnSubmit, #btnapprove, #btnReject, #btnprocess').hide();
//    $('#divReason, #radioDivContainer, #grdTable_hide').hide();

//    let status = $("#viewStatus").val();

//    if (status === 'Pending') {
//        $('#btnSubmit').show();
//        $('#radioDiv').hide();
//        $('#txtareaQuery').prop('readonly', true);
//    } else {
//        $('#btnapprove').show();
//        $('#divReason').show();
//        $('#radioDivContainer').show();
//    }
//}

//$(document).ready(function () {

//    let isExecuting = false;
//    let wakeLock = null;
//    let isAllowed = true;
//    let keepAliveInterval = null;
//    let suppressLoader = false;
//    let sessionKeepAlive = null;
//    let lastRightClickTime = 0;

//    checkQuery();

//    $("#Loader").hide();

//    $('input[name="queryType"]').change(function () {
//        let selectedValue = $('input[name="queryType"]:checked').val();
//        let noteText = "";

//        if (selectedValue === "DML") {
//            noteText = "*Under DML query execution, kindly enclose the query with ; ";
//        }
//        else if (selectedValue === "DDL") {
//            noteText = "*Under DDL query execution, kindly enclose only one query at a time.";
//        }

//        $("#queryNote").html(noteText);
//    });

//    $('#txtareaQuery').on('input', function () {
//        checkQuery();
//    });

//    $(document).on('click', '#btnBack', function () {
//        redirectToListOracle();
//    });

//    $(document).on('input', '#TicketInput', function () {
//        validateInput(this);
//    });

//    $(document).on('keydown', function (e) {

//        if ($(e.target).is('#txtareaQuery')) {
//            if (e.ctrlKey && e.key === "Enter") {
//                e.preventDefault();
//                $("#btnRaiseQuery").trigger("click");
//            }
//            return;
//        }

//        if (e.key === "Enter") {
//            e.preventDefault();
//            $("#btnRaiseQuery").trigger("click");
//        }
//    });

//    let FILEID = $("#query2").val();
//    let dbType = $("#commandType").val();
//    let queryId = $("#queryId").val();
//    let TICKETID = $("#ticketId").val();
//    let status = $("#statusVal").val();


//    // ===============================
//    // SUBMIT BUTTON
//    // ===============================
//    $("#btnSubmit").click(function (e) {

//        e.preventDefault();
//        $('#grdTable_hide').hide();




//        let querytext = $('#txtareaQuery').val().trim();

//        if (!querytext) {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Missing Query',
//                text: 'Please enter query.'
//            });
//            return;
//        }

//        startExecution();


//        let FILEID = $("#query2").val();
//        let dbType = $("#commandType").val();
//        let queryId = $("#queryId").val();
//        let TICKETID = $("#ticketId").val();
//        let status = $("#statusVal").val();

//        let firstWord = querytext.split(/\s+/)[0].toUpperCase();



//        // =======================
//        // DML / DDL QUERY
//        // =======================
//        let urlstring = "";

//        if (dbType === 'DML') {
//            startKeepAlive();
//            urlstring = "/DBConfiguration/DMLUpdateQueryOracle";
//        }
//        else {
//            stopExecution();
//            releaseTransactionLock();

//            Swal.fire({
//                icon: 'error',
//                title: 'Invalid Operation',
//                text: 'Unsupported database operation type!'
//            });

//            return;
//        }

//        ajaxcall1(urlstring, querytext, dbType, queryId);
//    });



//        // ===============================
//        // DML / DDL
//        // ===============================


//        function redirectToStatus(status, message) {
//            stopExecution();
//            const successPageUrl = $("#successPageUrl").val();

//            window.location.href =
//                successPageUrl +
//                "?status=" + encodeURIComponent(status) +
//                "&message=" + encodeURIComponent(message);
//        }
//        function ajaxcall1(urlstring, querytext, dbType, queryId) {
//            let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();

//            startExecution();

//            $.ajax({
//                url: urlstring,
//                type: "POST",
//                contentType: "application/json",
//                data: JSON.stringify({
//                    querytext: querytext,
//                    Command_Type: dbType,
//                    queryId: queryId,
//                    DB_LANGUAGE_ID: DB_LANGUAGE_ID
//                }),

//                success: function (data) {

//                    stopExecution();
//                    $('#resultSection').show();

//                    if (data.statuss === "PendingConfirmation") {

//                      suppressLoader = true;
//                      startExecution();

//                        let affectedRowsHtml =
//                            "<p class='affected-title'><strong>Affected Rows per Query:</strong></p><ul>";

//                        data.affectedRowsList.forEach((rows, index) => {
//                            affectedRowsHtml +=
//                                `<li class="affected-item">Query ${index + 1}: ${rows} rows affected</li>`;
//                        });

//                        affectedRowsHtml += "</ul>";

//                        $('#resultMessage')
//                            .html("Queries executed successfully. Confirm to commit or rollback the changes.")
//                            .removeClass('alert-danger')
//                            .addClass('alert-success');

//                        $('#confirmTransaction').show().prop('disabled', false);
//                        $('#rollbackTransaction').show().prop('disabled', false);

//                        $('#confirmationModal .modal-body').html(affectedRowsHtml);
//                        $('#confirmationModal').modal('show');
//                    }
//                    else if (data.statuss === "Success") {
//                        releaseTransactionLock();
//                        redirectToStatus("Success", "Query has been executed successfully.");
//                    }
//                    else if (data.statuss === "Failure") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Query execution failed.");
//                    }
//                    else if (data.statuss === "SessionExpired") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Session has expired. Please login again.");
//                    }
//                    else if (data.statuss === "InvalidCommandType") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Invalid command type.");
//                    }
//                    else if (data.statuss === "Error") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", data.message);
//                    }
//                    else {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", data.errorMessage || "Unknown error occurred.");
//                    }
//                },

//                error: function (xhr) {

//                    stopExecution();
//                    releaseTransactionLock();

//                    const errorMessage =
//                        xhr.responseJSON && xhr.responseJSON.message
//                            ? xhr.responseJSON.message
//                            : "An error occurred while executing the queries.";

//                    redirectToStatus("Error", errorMessage);
//                },

//                complete: function () {
//                   // stopExecution();
//                    $("#Loader").hide();
//                }
//            });
//        }







//        // ===============================
//        // Commit
//        // ===============================
//        $('#confirmTransaction').on('click', function () {

//            suppressLoader = false;
//            startExecution();

//            let FILEID = $("#query2").val();
//            let queryId = $("#queryId").val();
//            let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();
//            let querytext = $('#txtareaQuery').val().trim();
//            let TICKETID = $("#ticketId").val();

//            $.ajax({
//                url: '/DBConfiguration/ConfirmTransaction',
//                type: 'POST',
//                contentType: "application/json",
//                data: JSON.stringify({
//                    decision: "commit",
//                    queryId: queryId,
//                    QueryText: querytext,
//                    DB_LANGUAGE_ID: DB_LANGUAGE_ID,
//                    TICKETID: TICKETID
//                }),

//                success: function (response) {
//                    stopExecution();
//                    $('#confirmationModal').modal('hide');

//                    if (response.status === "Committed") {
//                        releaseTransactionLock();
//                        stopExecution();
//                        redirectToStatus("Success", "Transaction committed successfully.");
//                    }
//                    else if (response.status === "Error") {
//                        releaseTransactionLock();
//                        stopExecution();
//                        redirectToStatus("Error", response.message);
//                    }
//                    else if (response.status === "SessionExpired") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Your session has expired. Please log in again.");
//                    }
//                    else {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", response.status || "Unexpected status received.");
//                    }
//                },

//                error: function (xhr) {

//                    $('#confirmationModal').modal('hide');
//                    stopExecution();
//                    releaseTransactionLock();

//                    const errorMessage =
//                        xhr.responseJSON && xhr.responseJSON.message
//                            ? xhr.responseJSON.message
//                            : "An error occurred while processing the transaction.";

//                    redirectToStatus("Error", errorMessage);
//                },

//                complete: function () {
//                    stopExecution();
//                    releaseTransactionLock();
//                    $("#Loader").hide();
//                }
//            });

//        });









//        // ===============================
//        // Rollback
//        // ===============================
//        $('#rollbackTransaction').on('click', function () {

//            suppressLoader = false;
//            startExecution();

//            let FILEID = $("#query2").val();
//            let queryId = $("#queryId").val();
//            let DB_LANGUAGE_ID = $("#DB_LANGUAGE_ID").val();
//            let querytext = $('#txtareaQuery').val().trim();
//            let TICKETID = $("#ticketId").val();


//            $.ajax({
//                url: '/DBConfiguration/ConfirmTransaction',
//                type: 'POST',
//                contentType: "application/json",
//                data: JSON.stringify({
//                    decision: "rollback",
//                    queryId: queryId,
//                    QueryText: querytext,
//                    DB_LANGUAGE_ID: DB_LANGUAGE_ID,
//                    TICKETID: TICKETID
//                }),

//                success: function (data) {
//                    stopExecution();
//                    $('#confirmationModal').modal('hide');

//                    if (data.status === "RolledBack") {
//                        releaseTransactionLock();
//                        redirectToStatus("Success", "Transaction rolled back successfully.");
//                    }
//                    else if (data.status === "Error") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", data.message);
//                    }
//                    else if (data.status === "SessionExpired") {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Your session has expired. Please log in again.");
//                    }
//                    else {
//                        releaseTransactionLock();
//                        redirectToStatus("Error", "Unexpected response from the server.");
//                    }
//                },

//                error: function (xhr) {

//                    $('#confirmationModal').modal('hide');
//                    stopExecution();
//                    releaseTransactionLock();

//                    const errorMessage =
//                        xhr.responseJSON && xhr.responseJSON.message
//                            ? xhr.responseJSON.message
//                            : "An error occurred while rolling back the transaction.";

//                    redirectToStatus("Error", errorMessage);
//                },

//                complete: function () {
//                    stopExecution();
//                    releaseTransactionLock();
//                    $("#Loader").hide();
//                }
//            });

//        });








//    var columns = [];

//    var t0;


//    var t0;
//    var count = 1;


//    // ================= START =================
//    function startExecution() {
//        isExecuting = true;
//        sessionStorage.setItem("isExecuting", "true");
//        showFullLock();
//    }

//    // ================= STOP =================
//    function stopExecution() {
//        isExecuting = false;
//        sessionStorage.removeItem("isExecuting");
//        removeFullLock();
//    }

//    function removeFullLock() {
//        let lockDiv = document.getElementById("bankLock");
//        if (lockDiv) lockDiv.remove();
//        $("#Loader").hide();
//    }

//    function showFullLock() {
//        if (suppressLoader) return;
//        $("#Loader").show();
//    }


//    // ================= BLOCK REFRESH =================
//    $(document).on('keydown', function (e) {
//        if (!isExecuting) return;

//        if (
//            e.key === 'F5' ||
//            (e.ctrlKey && (e.key === 'r' || e.key === 'R')) ||
//            (e.altKey && e.key === 'F4')
//        ) {
//            e.preventDefault();

//            Swal.fire({
//                icon: 'warning',
//                title: 'Transaction Active',
//                text: 'Please commit or rollback before leaving this page.'
//            });

//            return false;
//        }
//    });


//    // ================= CLICK BLOCK =================
//    // document.addEventListener("click", function (e) {
//    //     if (!isExecuting) return;

//    //     if ($(e.target).closest('#confirmationModal').length) return;
//    //     if ($(e.target).closest('#btnSubmit').length) return;

//    //     Swal.fire({
//    //         icon: 'warning',
//    //         title: 'Transaction Active',
//    //         text: 'Please Commit or Rollback first.'
//    //     });

//    //     e.preventDefault();
//    // });



//    // // ================= RIGHT CLICK BLOCK =================
//    // document.addEventListener("contextmenu", function (e) {
//    //     if (!isExecuting) return;

//    //     if ($(e.target).closest('#confirmationModal').length) return;
//    //     if ($(e.target).closest('#btnSubmit').length) return;

//    //     Swal.fire({
//    //         icon: 'warning',
//    //         title: 'Blocked',
//    //         text: 'Right click disabled during transaction.'
//    //     });

//    //     e.preventDefault();
//    // });



//    // document.addEventListener("contextmenu", function (e) {

//    //     console.log("Right click detected");

//    //     if (!isExecuting) return;

//    //     e.preventDefault();

//    //     Swal.fire({
//    //         icon: 'warning',
//    //         title: 'Blocked',
//    //         text: 'Right click disabled during transaction.'
//    //     });

//    // });


//    // ================= RIGHT CLICK BLOCK =================
//    document.addEventListener("contextmenu", function (e) {

//        if (!isExecuting) return;

//        e.preventDefault();

//        Swal.fire({
//            icon: 'warning',
//            title: 'Blocked',
//            text: 'Right click disabled during transaction.'
//        });
//    });

//    // ================= KEYBOARD SHORTCUT BLOCK =================
//    document.addEventListener("keydown", function (e) {

//        if (!isExecuting) return;

//        let blocked = false;

//        // F12
//        if (e.key === "F12") {
//            blocked = true;
//        }

//        // Ctrl + Shift + I (Inspect)
//        if (e.ctrlKey && e.shiftKey && e.key.toUpperCase() === "I") {
//            blocked = true;
//        }

//        // Ctrl + Shift + J (Console)
//        if (e.ctrlKey && e.shiftKey && e.key.toUpperCase() === "J") {
//            blocked = true;
//        }

//        // Ctrl + Shift + C (Element Picker)
//        if (e.ctrlKey && e.shiftKey && e.key.toUpperCase() === "C") {
//            blocked = true;
//        }

//        // Ctrl + U (View Source)
//        if (e.ctrlKey && e.key.toUpperCase() === "U") {
//            blocked = true;
//        }

//        // Ctrl + S (Optional)
//        if (e.ctrlKey && e.key.toUpperCase() === "S") {
//            blocked = true;
//        }

//        // Ctrl + P (Optional)
//        if (e.ctrlKey && e.key.toUpperCase() === "P") {
//            blocked = true;
//        }

//        if (blocked) {

//            e.preventDefault();
//            e.stopPropagation();

//            Swal.fire({
//                icon: 'warning',
//                title: 'Blocked',
//                text: 'This action is disabled while a transaction is active.'
//            });

//            return false;
//        }
//    }, true);


//    // ================= RESTORE AFTER RELOAD =================
//    window.addEventListener("load", function () {
//        if (sessionStorage.getItem("pendingPopup") === "true") {
//            isExecuting = true;

//            $('#confirmationModal').modal({
//                backdrop: 'static',
//                keyboard: false
//            });
//        }
//    });


//    // ================= BACK BUTTON BLOCK =================
//    history.pushState(null, null, location.href);

//    window.onpopstate = function () {
//        if (isExecuting) {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Blocked',
//                text: 'Back not allowed! Please Commit or Rollback.'
//            });

//            history.pushState(null, null, location.href);
//        }
//    };


//    // ================= KEEP ALIVE =================
//    function startKeepAlive() {

//        if (sessionKeepAlive) clearInterval(sessionKeepAlive);

//        sessionKeepAlive = setInterval(function () {
//            $.ajax({
//                url: '/DBConfiguration/KeepSessionAlive',
//                type: 'POST',
//                success: function (res) {

//                    if (res.status === 'dead') {
//                        releaseTransactionLock();

//                        Swal.fire({
//                            icon: 'error',
//                            title: 'Transaction Lost',
//                            text: 'The database transaction has expired or was lost.'
//                        }).then(() => {
//                            window.location.href = $("#listOracleUrl").val();
//                        });
//                    }
//                }
//            });
//            //}, 600000);
//        }, 60000);

//    }


//    function releaseTransactionLock() {
//        if (sessionKeepAlive) {
//            clearInterval(sessionKeepAlive);
//            sessionKeepAlive = null;
//        }
//    }


//    // ================= FORCE LOCK =================
//    setInterval(() => {
//        if (isExecuting && !document.getElementById("bankLock")) {
//            showFullLock();
//        }
//    }, 500);


//    window.addEventListener("beforeunload", function (e) {
//        if (isExecuting) {
//            e.preventDefault();
//            e.returnValue = 'Transaction in progress!';
//        }
//    });


//    $("#btnapprove").click(function (e) {
//        e.preventDefault();

//        var querytext = $('#txtareaQuery').val().trim();
//        var queryreason = $('#txtqueryReason').val().trim();
//        var TicketInput = $('#TicketInput').val().trim();

//        if (!querytext) {
//            Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Query cannot be empty.' });
//            return;
//        }

//        if (!queryreason) {
//            Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Query Reason cannot be empty.' });
//            return;
//        }

//        if (!TicketInput) {
//            Swal.fire({ icon: 'warning', title: 'Validation Error', text: 'Ticket number is required.' });
//            return;
//        }

//        if (/<[^>]*>/.test(queryreason)) {
//            Swal.fire({ icon: 'error', title: 'Error', text: 'HTML tags are not allowed in Query Reason.' });
//            return;
//        }

//        if (!/^\d+$/.test(TicketInput) && TicketInput !== 'Emergency') {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Validation Error',
//                text: 'Ticket must be numeric only or exactly Emergency.'
//            });
//            return;
//        }

//        if (TicketInput.length > 10) {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Validation Error',
//                text: 'Ticket must be max 10 digits.'
//            });
//            return;
//        }

//        var upperQuery = querytext.toUpperCase();

//        if (upperQuery.startsWith("SELECT")) {
//            $("#btnBack").hide();
//            $("#btnapprove").hide();
//            $("#btnprocess").show();

//            callInsertQuery(querytext, "SELECT", queryreason, TicketInput);
//            return;
//        }

//        var queryType = $('input[name="queryType"]:checked').val();

//        if (!queryType) {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Query Type Missing',
//                text: 'Please select Query type.'
//            });
//            return;
//        }

//        proceedWithValidation(querytext, queryType, queryreason, TicketInput);
//    });




//    function proceedWithValidation(querytext, queryType, queryreason, TicketInput) {

//        // Only DML Allowed
//        if (queryType !== "DML") {

//            Swal.fire({
//                icon: "error",
//                title: "Invalid Query Type",
//                text: "Only DML queries are allowed for validation."
//            });

//            resetButtons();
//            return;
//        }

//        var validationUrl = $("#validateOracleQueryUrl").val();

//        var token = $('input[name="__RequestVerificationToken"]').val();

//        $("#btnBack").hide();
//        $("#btnapprove").hide();
//        $("#btnprocess").show();
//        $("#Loader").show();
//        $.ajax({
//            url: validationUrl,
//            type: "POST",
//            headers: {
//                "__RequestVerificationToken": token
//            },
//            data: {
//                __RequestVerificationToken: token,
//                queryText: querytext
//            },

//            success: function (response) {
//                $("#Loader").hide();
//                if (response.sessionExpired) {

//                    Swal.fire({
//                        icon: "warning",
//                        title: "Session Expired",
//                        text: "Please login again."
//                    }).then(function () {
//                        window.location.href = $("#logoutUrl").val();
//                    });

//                    return;
//                }

//                if (response.status === true) {

//                    callInsertQuery(querytext, queryType, queryreason, TicketInput);

//                } else {

//                    Swal.fire({
//                        icon: "error",
//                        title: "Validation Failed",
//                        text: response.errors
//                            ? response.errors.join(", ")
//                            : "Unknown validation error."
//                    });

//                    resetButtons();
//                }
//            },

//            error: function () {
//                $("#Loader").hide();

//                Swal.fire({
//                    icon: "error",
//                    title: "Validation Error",
//                    text: "Error during validation."
//                });

//                resetButtons();
//            }
//        });
//    }



//    function callInsertQuery(querytext, queryType, queryreason, TicketInput) {

//        var token = $('input[name="__RequestVerificationToken"]').val();
//        $("#Loader").show();
//        $.ajax({
//            url: $("#insertQueryOracleUrl").val(),
//            type: "POST",
//            data: {
//                __RequestVerificationToken: token,
//                QueryText: querytext,
//                Command_Type: queryType,
//                queryreason: queryreason,
//                TicketInput: TicketInput
//            },
//            success: handleResponse,
//            error: function () {
//                Swal.fire({
//                    icon: "error",
//                    title: "Error",
//                    text: "Error while submitting."
//                });
//                resetButtons();
//            }
//        });
//    }
//    function handleResponse(response) {

//        $("#Loader").hide();

//        if (!response || !response.statuss) {
//            Swal.fire({
//                icon: 'error',
//                title: 'Error',
//                text: 'Invalid response from server.'
//            });
//            resetButtons();
//            return;
//        }

//        if (response.statuss === "Success") {
//            Swal.fire({
//                icon: 'success',
//                title: 'Success',
//                text: 'Query has been sent for approval successfully!'
//            }).then(() => {
//                window.location.href = $("#listOracleUrl").val();
//            });
//        }

//        else if (response.statuss === "Failure") {
//            Swal.fire({
//                icon: 'error',
//                title: 'Operation Failed',
//                text: 'Operation failed. Please try again.'
//            });
//            resetButtons();
//        }

//        else if (response.statuss === "Failed") {
//            Swal.fire({
//                icon: 'error',
//                title: 'Operation Failed',
//                text: 'You cannot raise a query as employee and manager are same.'
//            });
//            resetButtons();
//        }

//        else if (response.statuss === "SessionExpired") {
//            Swal.fire({
//                icon: 'warning',
//                title: 'Session Expired',
//                text: 'Session expired. Redirecting to login...'
//            }).then(() => {
//                window.location.href = $("#logoutUrl").val();
//            });
//        }

//        else if (response.statuss === "Error") {
//            Swal.fire({
//                icon: 'error',
//                title: 'Error',
//                text: response.message || 'Something went wrong.'
//            });
//            resetButtons();
//        }

//        else {
//            Swal.fire({
//                icon: 'error',
//                title: 'Unknown Response',
//                text: 'Unexpected response from server.'
//            });
//            resetButtons();
//        }
//    }


//    function resetButtons() {
//        $("#btnapprove").show();
//        $("#btnprocess").hide();
//        $("#btnBack").show();
//    }
















//});

// $(document).ready(function () {

//     let queryCount = 1;

//     const queryTemplate = $('#queryPanels .query-panel')
//         .first()
//         .clone(false, false);

//     // Expand or collapse panel
//     function setPanelState(panel, isOpen) {

//         panel.toggleClass('active', isOpen);

//         panel.find('.btn-collapse-query')
//             .attr('aria-expanded', String(isOpen));
//     }

//     // Collapse all panels
//     function collapseAllPanels() {

//         $('#queryPanels .query-panel').each(function () {

//             setPanelState($(this), false);

//         });
//     }

//     // Add Query
//     $('#btnAddQuery').on('click', function () {

//         queryCount++;

//         const newPanel = queryTemplate.clone(false, false);

//         newPanel.attr('data-query-id', queryCount);

//         // Generate unique IDs
//         newPanel.find('[id]').each(function () {

//             const oldId = $(this).attr('id');
//             const newId = oldId + '_' + queryCount;

//             newPanel.find('label[for="' + oldId + '"]')
//                 .attr('for', newId);

//             $(this).attr('id', newId);

//         });

//         // Update collapse body ID
//         newPanel.find('.query-panel-collapse')
//             .attr('id', 'queryBody_' + queryCount);

//         newPanel.find('.btn-collapse-query')
//             .attr('aria-controls', 'queryBody_' + queryCount);

//         // Clear previous values
//         newPanel.find('textarea, input').val('');

//         newPanel.find('.query-note').empty();

//         newPanel.find('.reason-error, .ticket-error')
//             .addClass('d-none');

//         // Add Remove button
//         newPanel.find('.panel-controls').prepend(
//             '<button type="button" class="btn-remove-query">' +
//             'Remove</button>'
//         );

//         // Collapse previous panels
//         collapseAllPanels();

//         // Expand new panel
//         setPanelState(newPanel, true);

//         // Append new panel
//         $('#queryPanels').append(newPanel);

//         newPanel.find('.query-textarea').trigger('focus');

//     });


//     // Expand / Collapse
//     $('#queryPanels').on('click', '.btn-collapse-query', function () {

//         const panel = $(this).closest('.query-panel');

//         const isOpen = panel.hasClass('active');

//         collapseAllPanels();

//         setPanelState(panel, !isOpen);

//     });


//     // Remove Query
//     $('#queryPanels').on('click', '.btn-remove-query', function () {

//         const panel = $(this).closest('.query-panel');

//         const wasOpen = panel.hasClass('active');

//         if ($('#queryPanels .query-panel').length > 1) {

//             panel.remove();

//             if (wasOpen) {

//                 collapseAllPanels();

//                 setPanelState(
//                     $('#queryPanels .query-panel').last(),
//                     true
//                 );
//             }
//         }

//     });

// });


$(document).ready(function () {

  

});
