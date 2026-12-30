$(document).ready(function () {






    // Restrict future dates
    const today = new Date().toISOString().split("T")[0];
    $("#txtFromDate, #txtToDate").attr("max", today);

    // Clear Button
    $("#btnClear").on("click", function () {

        $("#txtFromDate").val("");
        $("#txtToDate").val("");

        $("#btnExport").prop("disabled", true);

        $("#grdTableAudit").DataTable().ajax.reload(null, true);
    });

    // Filter Button
    $("#btnFilter").on("click", function () {

        const fromDate = $("#txtFromDate").val().trim();
        const toDate = $("#txtToDate").val().trim();

        // Both dates are mandatory
        if (!fromDate || !toDate) {
            Swal.fire({
                icon: "warning",
                title: "Validation",
                text: "Please select both From Date and To Date."
            });
            return;
        }

        const from = new Date(fromDate);
        const to = new Date(toDate);

        // From Date > To Date
        if (from > to) {
            Swal.fire({
                icon: "warning",
                title: "Validation",
                text: "From Date cannot be greater than To Date."
            });
            return;
        }

        // Maximum 90 days
        const diffDays = Math.floor((to - from) / (1000 * 60 * 60 * 24));

        if (diffDays > 90) {
            Swal.fire({
                icon: "warning",
                title: "Validation",
                text: "Date range cannot exceed 90 days."
            });
            return;
        }

        // Enable Export after successful validation
        $("#btnExport").prop("disabled", false);

        // Reload DataTable
        $("#grdTableAudit").DataTable().ajax.reload(null, true);
    });







    $('#grdTableAudit').on('click', 'td', function () {

        var table = $('#grdTableAudit').DataTable();
        var cell = table.cell(this);

        // Current clicked column name
        var columnName = table.settings()[0].aoColumns[cell.index().column].data;

        var rowData = table.row($(this).closest('tr')).data();
        var queryId = rowData.Q_ID;

        if (columnName === "QUERY" ||
            columnName === "QUERY_REASON" ||
            columnName === "ERROR") {

            $.ajax({
                type: "POST",
                url: "/DBConfiguration/GetQueryDetailsOracle",
                data: JSON.stringify({ queryId: queryId }),
                contentType: "application/json; charset=utf-8",
                dataType: "json",
                success: function (response) {

                    if (columnName === "QUERY") {
                        $('#queryDetails').text(response.query);
                        $('#dataModalLabel').text("Query Details");
                        $('#queryDetails').show();
                        $('#ERRORMESSAGE,#query_reason,#Remark').hide();
                    }
                    else if (columnName === "ERROR") {
                        $('#ERRORMESSAGE').text(response.errormessage);
                        $('#dataModalLabel').text("Error Details");
                        $('#ERRORMESSAGE').show();
                        $('#queryDetails,#query_reason,#Remark').hide();
                    }
                    else if (columnName === "QUERY_REASON") {
                        $('#query_reason').text(response.query_reason);
                        $('#dataModalLabel').text("Query Reason");
                        $('#query_reason').show();
                        $('#queryDetails,#ERRORMESSAGE,#Remark').hide();
                    }

                    $('#dataModal').modal('show');
                }
            });
        }

    });


    $(document).on('click', function (event) {

        if (!$(event.target).closest('#dataModal').length && !$(event.target).is('#dataModal')) {
            $('#dataModal').modal('hide');
        }
    });







    var count = 1;
    // Show the claim approval table by default



    function bindDataAudit(url, tableId, theadId, tbodyId) {
        $(theadId).empty();
        $(tbodyId).empty();
        $(tableId).empty();

        $.ajax({
            type: "GET",
            url: url,
            contentType: "application/json;charset=utf-8",
            dataType: 'json',
            success: function (response) {
                let columns = [];
                let thHTML = '';
                const obj = JSON.parse(response);

                if (obj.length > 0) {
                    thHTML += '<tr>';

                    $.each(obj, function (i, item) {
                        thHTML += '<th class="nosort">' + $.trim(item[0]) +
                            ' <input type="hidden" id="hdn' + $.trim(item[0]) +
                            '" name="hdn' + $.trim(item[0]) +
                            '" value="' + $.trim(item[1]) + '"></th>';

                        columns.push({
                            data: $.trim(item[0]),
                            name: $.trim(item[0]),
                            title: $.trim(item[0]),
                            value: $.trim(item[1])
                        });
                    });

                    thHTML += '<th>Action</th></tr>';

                    columns.push({
                        data: "Action",
                        name: "Action",
                        title: "Action",
                        value: "String"
                    });
                }

                $(theadId).append(thHTML);

                document.getElementById('tow').style.display = "block";

                bindTableUsingTheadAudit('/DBConfiguration/BindGridviewQuery_History_Admin', columns, tableId, tbodyId);
            },
            error: function (jqXHR, exception) {
                $("#Loader").hide();
                Errormsg(jqXHR, exception);
            },
            complete: function () {
                $("#Loader").hide();
            }
        });
    }

    bindDataAudit('/DBConfiguration/Bind_Query_History_Admin', '#grdTableAudit', '#grdTableAudit_head', '#grdTableAudit_body');



    // Function to bind data to a specified table using the columns and table IDs
    function bindTableUsingTheadAudit(url, columns, tableId, tbodyId) {
        $("#Loader").show();

        if ($.fn.DataTable.isDataTable(tableId)) {
            $(tableId).DataTable().destroy();
            $(tbodyId).empty();
        }

        let table = $(tableId).DataTable({
            pagingType: 'full_numbers',
            destroy: true,
            responsive: true,
            oLanguage: {
                oPaginate: {
                    sNext: '<img src="/assets/icon/images/icons8-forward-14.png" alt="next" />',
                    sPrevious: '<img src="/assets/icon/images/icons8-back-14.png" alt="prev"/>',
                    sFirst: '<img src="/assets/icon/images/icons8-double-left-14.png" alt="first"/>',
                    sLast: '<img src="/assets/icon/images/icons8-double-right-14.png" alt="last" />'
                },
                search: "",
                searchPlaceholder: "Search..."
            },
            ordering: false,
            order: [[0, 'desc'], [6, 'desc']],
            dom: "<'row'<'col-sm-3 m-auto'l><'col-sm-6 m-auto'f><'col-sm-3 m-auto'B>><'row'<'col-sm-12 m-auto'tr>><'row'<'col-sm-5'i><'col-sm-7'p>>",
            buttons: [
                {
                    text: 'Export',
                    className: 'btn btn-primary w-auto ml-1',
                    action: function () {

                        var fromDate = $("#txtFromDate").val();
                        var toDate = $("#txtToDate").val();

                        /* Validation 1 */
                        if ((fromDate && !toDate) || (!fromDate && toDate)) {

                            Swal.fire({
                                icon: 'warning',
                                title: 'Validation Error',
                                text: 'Please select both From Date and To Date.'
                            });

                            return;
                        }

                        /* Validation 2 */
                        if (fromDate && toDate) {

                            if (new Date(fromDate) > new Date(toDate)) {

                                Swal.fire({
                                    icon: 'error',
                                    title: 'Invalid Date Range',
                                    text: 'From Date cannot be greater than To Date.'
                                });

                                return;
                            }
                        }

                        var message = "";

                        if (fromDate && toDate) {

                            message =
                                "<b>Date Range :</b><br>" +
                                fromDate + " To " + toDate;

                        } else {

                            message =
                                "<b>No Date Filter Selected</b><br>" +
                                "All Data and Logs will be downloaded.";
                        }

                        Swal.fire({
                            title: 'Download Options',
                            html: message,
                            icon: 'question',
                            showDenyButton: true,
                            showCancelButton: true,
                            confirmButtonText: '📊 Export Data',
                            denyButtonText: '📁 Download Logs',
                            cancelButtonText: 'Cancel'
                        }).then((result) => {

                            if (result.isConfirmed) {

                                Swal.fire({
                                    title: 'Generating Excel...',
                                    text: 'Please wait',
                                    allowOutsideClick: false,
                                    showConfirmButton: false,
                                    didOpen: () => {
                                        Swal.showLoading();
                                    }
                                });

                                var exportUrl =
                                    '/DBConfiguration/ExportHistory?fromDate=' +
                                    encodeURIComponent(fromDate || '') +
                                    '&toDate=' +
                                    encodeURIComponent(toDate || '');





                                // Create hidden iframe
                                var iframe = document.getElementById("exportFrame");
                                if (!iframe) {
                                    iframe = document.createElement("iframe");
                                    iframe.id = "exportFrame";
                                    iframe.style.display = "none";
                                    document.body.appendChild(iframe);
                                }

                                iframe.src = exportUrl;

                                // Close loader after a short delay
                                setTimeout(function () {
                                    Swal.close();
                                }, 2000);


                            }

                            else if (result.isDenied) {

                                Swal.fire({
                                    title: 'Preparing Logs...',
                                    text: 'Please wait while logs are being generated.',
                                    allowOutsideClick: false,
                                    allowEscapeKey: false,
                                    showConfirmButton: false,
                                    didOpen: () => {
                                        Swal.showLoading();
                                    }
                                });

                                var downloadUrl =
                                    '/DBConfiguration/DownloadLogs?fromDate=' +
                                    encodeURIComponent(fromDate || '') +
                                    '&toDate=' +
                                    encodeURIComponent(toDate || '');

                                // Create hidden iframe for download
                                var iframe = document.getElementById("downloadFrame");
                                if (!iframe) {
                                    iframe = document.createElement("iframe");
                                    iframe.id = "downloadFrame";
                                    iframe.style.display = "none";
                                    document.body.appendChild(iframe);
                                }

                                iframe.src = downloadUrl;

                                // Hide loader after a short delay
                                setTimeout(function () {
                                    Swal.close();
                                }, 2000);
                            }
                        });
                    }
                },
                // =====================================================
                // SPECIFIC SEARCH BUTTON
                // =====================================================
                {
                    text: 'Specific Search',
                    className: 'btn btn-primary w-auto ml-1',

                    action: function () {

                        openSpecificSearch();

                    }
                }
            ],
            columns: columns,
            order: [[0, 'desc']],
            pagingType: 'full_numbers',

            columnDefs: [


                { searchable: false, orderable: false, targets: [-1] },
                { searchable: true, orderable: false, targets: "_all" },
                { className: "text-center", targets: "_all" },
                {
                    render: function (data, type, full, meta) {
                        let i = meta.row;
                        let Q_ID = full.Q_ID;
                        var status = full.STATUS;
                        var actionButtons = '';// Assuming `g_id` is a property in the data r
                        /*    if (status === 'Executed', 'Error') {*/

                        if (status === 'Executed' || status === 'Error' || status === 'Committed' || status === 'Rollback') {
                            return `<a href="#" class="download-btn" data-id="${Q_ID}">
                            <img src="/assets/icon/images/download.png" class="download-icon" alt="Download" />
                        </a>`;
                        }


                        // 🗑️ Delete button - CASE SENSITIVE
                        if (status === 'Pending') {
                                    return `<a class="action-btn delete-row-btn" data-row="${i}">
                            <img src="/assets/icon/images/delete.png"
                                 class="small-icon"
                                 alt="🗑️ Delete" />
                               </a>`;
                        }
                        return actionButtons;

                    },
                    data: null,
                    defaultContent: "",
                    targets: [-1]
                },
                {
                    render: function (data, type, full, meta) {
                        let i = meta.col;
                        let j = meta.row;
                        if (full[Object.keys(full)[i]].length >= 30) {
                            return '<label id="label' + Object.keys(full)[i] + '_' + j + '">' + full[Object.keys(full)[i]] + '</label> <textarea class="form-control" id="txt' + Object.keys(full)[i] + '_' + j + '" value="' + full[Object.keys(full)[i]] + '" style="display:none;">' + full[Object.keys(full)[i]] + '</textarea>';
                        } else {
                            return '<label id="label' + Object.keys(full)[i] + '_' + j + '">' + full[Object.keys(full)[i]] + '</label> <input type="text" class="form-control" id="txt' + Object.keys(full)[i] + '_' + j + '" value="' + full[Object.keys(full)[i]] + '" style="display:none;"/>';
                        }
                    },
                    targets: 'nosort'

                }
            ],
            createdRow: function (row, data_use, dataIndex, cells) {
                // Apply alternate row colors for better readability

                if (dataIndex % 2 == 0) {
                    // Even rows (0, 2, 4, ...) - White background
                    $('td', row).css({
                        'background-color': '#ffffff',

                    });
                }
                else {
                    $('td', row).css({
                        // Odd rows (1, 3, 5, ...) - background
                        'background-color': '#E9ECEF',


                    });
                }

                $(row).find('td').each(function () {
                    if (!$(this).is(':last-child')) {
                        $(this).attr('data-toggle', 'modal').attr('data-target', '#dataModal').attr('data-query', data_use.Query);
                    }
                });
            },
            processing: true,
            serverSide: true,
            ajax: {
                url: url,
                type: "POST",
                data: function (d) {

                    d.fromDate = $("#txtFromDate").val();
                    d.toDate = $("#txtToDate").val();


                    d.searchType = window.searchType || "";
                    d.searchValue = window.searchValue || "";
                },
                dataType: "JSON",
                dataSrc: function (json) {


                    //let jsonObj = $.parseJSON(json.data);
                    //$(tbodyId).empty();
                    //return jsonObj;

                    let jsonObj = json.data;

                    $(tbodyId).empty();
                    return json.data;
                    $("#Loader").hide();
                },
                error: function (jqXHR, exception) {
                    $("#Loader").hide();
                    Errormsg(jqXHR, exception);
                },
                complete: function () {
                    TablecssgrdTableAudit();
                    $("#Loader").hide();
                },


            },
            preDrawCallback: function () {
                $("#Loader").show(); // ✅ Show before DataTable draws (pagination/sort/search)
            },
            drawCallback: function () {
                $("#Loader").hide(); // ✅ Hide after DataTable render completes
            },

            pageLength: 50,
            lengthMenu: [[50, 200, 500, 1000], ['50', '200', '500', '1000']],
            responsive: false, // Disable auto-collapse for horizontal scrolling
            autoWidth: false, // Prevent auto-adjusting column widths

            initComplete: function () {
                let y = $(tableId).find("[id^='td']");
                for (let j = 0; j < y.length; j++) {
                    $(y[j]).hide();
                    $(y[j]).find(".form-control").hide();
                }

                $('#UserAuditContent input[type="search"]').on('input', function () {

                    var input = $(this);
                    var value = input.val();

                    // Allow letters, numbers, spaces, dot(.), underscore(_), hyphen(-)
                    var isValid = /^[a-zA-Z0-9._\-\s]*$/.test(value);

                    if (!isValid) {

                        Swal.fire({
                            icon: "warning",
                            title: "Validation",
                            text: "Only letters, numbers, spaces, dot (.), hyphen (-), and underscore (_) are allowed."
                        });

                        input.val('');
                        return;
                    }

                    if (value.length > 50) {

                        Swal.fire({
                            icon: "warning",
                            title: "Validation",
                            text: "Search value cannot exceed 50 characters."
                        });

                        input.val('');
                    }

                });

                $(tableId).on('click', '.download-btn', function (e) {
                    e.preventDefault();

                    let fileId = $(this).attr('data-id');
                    console.log(fileId);

                    downloadMethod(fileId);
                });


                // 🗑️ Delete button
                $(tableId).on('click', '.delete-row-btn', function (e) {
                    e.preventDefault();

                    let rowIndex = $(this).attr('data-row');
                    console.log("Delete Row:", rowIndex);

                    // Call your delete method here
                    deleteMethod(rowIndex);
                });

            },
            autoFill: true,
            bFilter: true
        });

        $(".newrow").attr("ID", "btnAddProd");
    }




    function TablecssgrdTableAudit() {
        //$("body").removeClass("hid_o");
        $("#Table_wrapper").removeAttr("style");
        if (count == 1) {
            count = 2;
            //$('#grdTable').DataTable({
            //    pagingType: 'full_numbers',
            //    oLanguage: {
            //        oPaginate: {
            //            sNext: '<i class="fa-solid fa-angle-right"></i>',
            //            sPrevious: '<i class="fa-solid fa-angle-left"></i>',
            //            sFirst: '<i class="fa-solid fa-angles-left"></i>',
            //            sLast: '<i class="fa-solid fa-angles-right"></i>'
            //        }
            //    }
            //});
        }
        $("#grdTable").parent().addClass("table-responsive").css("left", "15px");
        $("#grdTableAudit").parent().css({ "left": "1px", "overflow": "auto" });

        $("#grdTableAudit").parent().parent().addClass("w-100 m-auto");
        //$("#grdTable_length").css("float", "left");
        $("#grdTableAudit_length label select").css("width", "100px");
        //$("#grdTable_filter").css("float", "left");
        $("#grdTableAudit_info").css("color", "black");
        $("#grdTableAudit_wrapper").removeClass("form-inline");
        $("#grdTableAudit_paginate ul li a").addClass("page-link");
        $("#grdTableAudit_paginate ul li").removeClass("paginate_button").addClass("page-item");
        $("#grdTableAudit_wrapper .row .dt-buttons").css("float", "right");

        if (!$("#grdTableAudit_wrapper").find('#btnAddProd').length) {
            //$("#grdTable_wrapper").prepend('<input type="button" class="btn btn-primary w-auto float-right ml-1" id="btnAddProd" value="Add New Row" onclick="AddRowProductData();" />');
        }
    }







    var columns = [];

    var t0;







});


function downloadMethod(g_id) {

    console.log("downloadMethod called:", g_id);

    if (!g_id) {
        showAlert('Warning', 'Unable to download.');
        return;
    }

    const downloadUrl = '/DBConfiguration/DownloadFileOracle_ForSpool_Admin?fileId=' + g_id;
    const xhr = new XMLHttpRequest();

    xhr.open("GET", downloadUrl, true);
    xhr.responseType = "text";

    xhr.onload = function () {

        if (xhr.status === 200) {
            let responseText = xhr.responseText;

            try {
                const json = JSON.parse(responseText);

                if (json.success === false && json.message) {
                    showAlert('Download Failed', json.message);
                    return;
                }
            } catch (e) {
                // normal file response
            }

            window.location.href = downloadUrl;
        }
        else if (xhr.status === 404) {
            showAlert('File Not Found', 'The requested file could not be found.');
        }
        else {
            showAlert('Download Error', 'An error occurred while downloading the file.');
        }
    };

    xhr.onerror = function () {
        showAlert('Network Error', 'Unable to reach server.');
    };

    xhr.send();
}





// 🗑️ Delete method with mandatory reason validation
function deleteMethod(g_id) {


    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete this row?',
        icon: 'warning',
        input: 'textarea',
        inputLabel: 'Deletion Reason',
        inputPlaceholder: 'Enter the reason for deletion...',
        inputAttributes: {
            'aria-label': 'Enter deletion reason',
            'maxlength': 500
        },
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel',

        // ✅ Reason validation
        inputValidator: (value) => {
            if (!value || value.trim() === '') {
                return 'Please enter a reason for deletion.';
            }

            if (value.trim().length < 5) {
                return 'Reason must be at least 5 characters.';
            }

            return null;
        }

    }).then((result) => {

        if (result.isConfirmed) {

            console.log("Delete Q_ID:", queryId);
            var reason = result.value.trim();

            var table = $('#grdTableAudit').DataTable();
            var rowData = table.row(g_id).data();
            var queryId = rowData.Q_ID;

            $.ajax({
                url: '/DBConfiguration/deleteRowData',
                type: 'POST',
                contentType: 'application/json; charset=utf-8',

                data: JSON.stringify({
                    queryId: queryId,
                    reason: reason
                }),

                dataType: 'json',

                success: function (response) {

                    if (response.status === "Success") {

                        Swal.fire(
                            'Deleted!',
                            'Row has been deleted successfully.',
                            'success'
                        ).then(() => {
                            location.reload();
                        });

                    } else if (response.status === "SessionExpired") {

                        Swal.fire({
                            icon: 'warning',
                            title: 'Session expired',
                            text: 'Please log in again.'
                        }).then(() => {
                            window.location.href = '/Login/Logout';
                        });

                    } else {

                        Swal.fire(
                            'Error',
                            response.message || 'Failed to delete the row.',
                            'error'
                        );
                    }
                },

                error: function () {

                    Swal.fire(
                        'Error',
                        'An error occurred while deleting the row.',
                        'error'
                    );
                }
            });
        }
    });
}







function openSpecificSearch() {

    var cspNonce = document
        .querySelector('meta[name="csp-nonce"]')
        ?.getAttribute('content');

    Swal.fire({

        nonce: cspNonce,

        title: "Specific Search",

        html: `
            <div class="text-start">

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="TicketId">
                    <label class="form-check-label">Ticket ID</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="RequestedBy">
                    <label class="form-check-label">Requested By</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="ExecutedBy">
                    <label class="form-check-label">Executed By</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Database">
                    <label class="form-check-label">Database</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="SID">
                    <label class="form-check-label">SID</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="IPAddress">
                    <label class="form-check-label">IP Address</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Status">
                    <label class="form-check-label">Status</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Query">
                    <label class="form-check-label">Query</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="CreatedDate">
                    <label class="form-check-label">Created Date</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="ExecutedDate">
                    <label class="form-check-label">Executed Date</label>
                </div>

            

                <input type="text"
                       id="specificSearchValue"
                       class="form-control mt-3"
                       placeholder="Select an option first"
                       disabled />

                <select id="specificStatus"
                        class="form-control mt-3"
                        hidden>

                    <option value="">-- Select Status --</option>
                    <option value="P">Pending</option>
                    <option value="DT">Error</option>
                    <option value="C">Committed</option>
                    <option value="RB">Rollback</option>
                    <option value="E">Executed</option>
                    <option value="A">Approved</option>
                    <option value="R">Rejected</option>
                    <option value="D">Deleted</option>

                </select>

            </div>
        `,

        width: "500px",

        showCancelButton: true,

        confirmButtonText: "Search",

        cancelButtonText: "Cancel",

        didOpen: function () {

            var searchInput = $("#specificSearchValue");
            var statusInput = $("#specificStatus");

            searchInput
                .val("")
                .attr("type", "text")
                .attr("placeholder", "Select an option first")
                .prop("disabled", true)
                .show();

            statusInput
                .val("")
                .prop("hidden", true);


            $("input[name='specificSearch']").on(
                "change",
                function () {

                    var selectedValue = $(this).val();

                    searchInput
                        .hide()
                        .val("")
                        .prop("disabled", true);

                    statusInput
                        .val("")
                        .prop("hidden", true);


                    if (selectedValue === "Status") {

                        statusInput
                            .prop("disabled", false)
                            .prop("hidden", false);

                        return;
                    }


                    searchInput
                        .show()
                        .prop("disabled", false)
                        .attr("type", "text");


                    switch (selectedValue) {

                        case "TicketId":

                            searchInput.attr(
                                "placeholder",
                                "Enter Ticket ID"
                            );

                            break;

                        case "RequestedBy":

                            searchInput.attr(
                                "placeholder",
                                "Enter Requested By"
                            );

                            break;

                        case "ExecutedBy":

                            searchInput.attr(
                                "placeholder",
                                "Enter Executed By"
                            );

                            break;

                        case "Database":

                            searchInput.attr(
                                "placeholder",
                                "Enter Database"
                            );

                            break;

                        case "SID":

                            searchInput.attr(
                                "placeholder",
                                "Enter SID"
                            );

                            break;

                        case "IPAddress":

                            searchInput.attr(
                                "placeholder",
                                "Enter IP Address"
                            );

                            break;

                        case "Query":

                            searchInput.attr(
                                "placeholder",
                                "Enter Query"
                            );

                            break;

                        case "CreatedDate":

                            searchInput
                                .attr("type", "date")
                                .attr("max", getTodayDate())
                                .removeAttr("placeholder");

                            break;

                        case "ExecutedDate":

                            searchInput
                                .attr("type", "date")
                                .attr("max", getTodayDate())
                                .removeAttr("placeholder");

                            break;
                    }
                }
            );
        },


        preConfirm: function () {

            var searchType =
                $("input[name='specificSearch']:checked").val();

            var searchValue = "";


            if (!searchType) {

                Swal.showValidationMessage(
                    "Please select a search option."
                );

                return false;
            }


            if (searchType === "Status") {

                searchValue =
                    $("#specificStatus").val();

            }
            else {

                searchValue =
                    $("#specificSearchValue")
                        .val()
                        .trim();
            }


            if (!searchValue) {

                Swal.showValidationMessage(
                    "Please select/enter search value."
                );

                return false;
            }


            return {
                searchType: searchType,
                searchValue: searchValue
            };
        }

    }).then(function (result) {

        if (result.isConfirmed) {

            performSpecificSearch(
                result.value.searchType,
                result.value.searchValue
            );

        }

    });
}


function getTodayDate() {

    var date = new Date();

    var year = date.getFullYear();

    var month = String(
        date.getMonth() + 1
    ).padStart(2, "0");

    var day = String(
        date.getDate()
    ).padStart(2, "0");

    return year + "-" + month + "-" + day;
} function openSpecificSearch() {

    var cspNonce = document
        .querySelector('meta[name="csp-nonce"]')
        ?.getAttribute('content');

    Swal.fire({

        nonce: cspNonce,

        title: "Specific Search",

        html: `
            <div class="text-start">

            <div class="form-check mb-2">
    <input class="form-check-input"
           type="radio"
           name="specificSearch"
           value="Q_ID">
    <label class="form-check-label">Q_ID</label>
</div>


            <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="TicketId">
                    <label class="form-check-label">Ticket ID</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="RequestedBy">
                    <label class="form-check-label">Requested By</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="ExecutedBy">
                    <label class="form-check-label">Executed By</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Database">
                    <label class="form-check-label">Database</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="SID">
                    <label class="form-check-label">SID</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="IPAddress">
                    <label class="form-check-label">IP Address</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Status">
                    <label class="form-check-label">Status</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="Query">
                    <label class="form-check-label">Query</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="CreatedDate">
                    <label class="form-check-label">Created Date</label>
                </div>

                <div class="form-check mb-2">
                    <input class="form-check-input"
                           type="radio"
                           name="specificSearch"
                           value="ExecutedDate">
                    <label class="form-check-label">Executed Date</label>
                </div>

                <input type="text"
                       id="specificSearchValue"
                       class="form-control mt-3"
                       placeholder="Select an option first"
                       disabled />

                <select id="specificStatus"
                        class="form-control mt-3"
                        hidden>

                    <option value="">-- Select Status --</option>
                    <option value="P">Pending</option>
                    <option value="DT">Error</option>
                    <option value="C">Committed</option>
                    <option value="RB">Rollback</option>
                    <option value="E">Executed</option>
                    <option value="A">Approved</option>
                    <option value="R">Rejected</option>
                    <option value="D">Deleted</option>

                </select>

            </div>
        `,

        width: "500px",

        showCancelButton: true,

        confirmButtonText: "Search",

        cancelButtonText: "Cancel",

        didOpen: function () {

            var searchInput = $("#specificSearchValue");
            var statusInput = $("#specificStatus");

            searchInput
                .val("")
                .attr("type", "text")
                .attr("placeholder", "Select an option first")
                .prop("disabled", true)
                .show();

            statusInput
                .val("")
                .prop("hidden", true);


            $("input[name='specificSearch']").on(
                "change",
                function () {

                    var selectedValue = $(this).val();

                    searchInput
                        .hide()
                        .val("")
                        .prop("disabled", true);

                    statusInput
                        .val("")
                        .prop("hidden", true);


                    if (selectedValue === "Status") {

                        statusInput
                            .prop("disabled", false)
                            .prop("hidden", false);

                        return;
                    }


                    searchInput
                        .show()
                        .prop("disabled", false)
                        .attr("type", "text");


                    switch (selectedValue) {

                        case "TicketId":

                            searchInput.attr(
                                "placeholder",
                                "Enter Ticket ID"
                            );

                            break;

                        case "RequestedBy":

                            searchInput.attr(
                                "placeholder",
                                "Enter Requested By"
                            );

                            break;

                        case "ExecutedBy":

                            searchInput.attr(
                                "placeholder",
                                "Enter Executed By"
                            );

                            break;

                        case "Database":

                            searchInput.attr(
                                "placeholder",
                                "Enter Database"
                            );

                            break;

                        case "SID":

                            searchInput.attr(
                                "placeholder",
                                "Enter SID"
                            );

                            break;

                        case "IPAddress":

                            searchInput.attr(
                                "placeholder",
                                "Enter IP Address"
                            );

                            break;

                        case "Query":

                            searchInput.attr(
                                "placeholder",
                                "Enter Query"
                            );

                            break;

                        case "CreatedDate":

                            searchInput
                                .attr("type", "date")
                                .attr("max", getTodayDate())
                                .removeAttr("placeholder");

                            break;

                        case "ExecutedDate":

                            searchInput
                                .attr("type", "date")
                                .attr("max", getTodayDate())
                                .removeAttr("placeholder");

                            break;
                    }
                }
            );
        },


        preConfirm: function () {

            var searchType =
                $("input[name='specificSearch']:checked").val();

            var searchValue = "";


            if (!searchType) {

                Swal.showValidationMessage(
                    "Please select a search option."
                );

                return false;
            }


            if (searchType === "Status") {

                searchValue =
                    $("#specificStatus").val();

            }
            else {

                searchValue =
                    $("#specificSearchValue")
                        .val()
                        .trim();
            }


            if (!searchValue) {

                Swal.showValidationMessage(
                    "Please select/enter search value."
                );

                return false;
            }


            return {
                searchType: searchType,
                searchValue: searchValue
            };
        }

    }).then(function (result) {

        if (result.isConfirmed) {

            performSpecificSearch(
                result.value.searchType,
                result.value.searchValue
            );

        }

    });
}


function getTodayDate() {

    var date = new Date();

    var year = date.getFullYear();

    var month = String(
        date.getMonth() + 1
    ).padStart(2, "0");

    var day = String(
        date.getDate()
    ).padStart(2, "0");

    return year + "-" + month + "-" + day;
}

// =========================================
// TODAY'S DATE

//====
// FUTURE DATE
// =========================================


function performSpecificSearch(searchType, searchValue) {

    window.searchType = searchType;
    window.searchValue = searchValue;


    console.log("Type:", window.searchType);
    console.log("Value:", window.searchValue);

    $('#grdTableAudit').DataTable().ajax.reload();
}




