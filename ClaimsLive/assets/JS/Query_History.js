$(document).ready(function () {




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
                            value: $.trim(item[1]), 
                            render: function (data, type, row, meta) {
                                const activeCol = meta.settings.aoColumns[meta.col].data;
                                if (type === "display" && String(activeCol).toUpperCase() === "Q_ID") {

                                    const safeText = $("<div>").text(data == null ? "" : data).html();

                                    // return '<a href="#" class="open-child-query" ' +
                                    //     'data-qid="' + encodeURIComponent(data == null ? "" : data) + '" ' +
                                    //     'data-table="audit">' +
                                    //     safeText +
                                    //     '</a>';

                                    return '<button type="button" class="qid-view-btn open-child-query" ' +
                                        'data-qid="' + encodeURIComponent(data == null ? "" : data) + '" ' +
                                        'data-table="audit">' +
                                        safeText +
                                        '</button>';
                                }

                                return data == null ? "" : data;
                            }
                        });
                    });

                    thHTML += '<th>Action</th></tr>';

                    columns.push({
                        //data: "Action",
                        data: null,
                        name: "Action",
                        title: "Action",
                        defaultContent: "",
                        /* value: "String"*/
                    });
                }

                $(theadId).append(thHTML);

                document.getElementById('tow').style.display = "block";

                bindTableUsingTheadAudit('/DBConfiguration/BindGridviewQuery_History', columns, tableId, tbodyId);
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

    bindDataAudit('/DBConfiguration/BindQuery_History', '#grdTableAudit', '#grdTableAudit_head', '#grdTableAudit_body');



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
                    extend: 'excel',
                    text: 'Export',
                    /* className: 'btn btn-primary w-auto ml-1',*/
                    className: 'btn btn--primary w-auto ml-1',
                    exportOptions: {
                        columns: ':visible:not(:last-child)',
                        rows: ':visible'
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
                        return actionButtons;

                    },
                    data: null,
                    defaultContent: "",
                    targets: [-1]
                },

                //{
                //    targets: 0,
                //    render: function (data, type, full) {

                //        return `<a href="#" class="open-query" data-qid="${full.Q_ID}">
                //    ${full.Q_ID}
                //</a>`;
                //    }
                //},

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

                //$(tableId).on("click", ".open-query", function (e) {

                //    e.preventDefault();

                //    let qid = $(this).data("qid");

                //    openQuery(qid);
                //});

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



    // ======================================
    // OPEN CHILD QUERY POPUP ON Q_ID CLICK
    // ======================================


    $(document).on("click", ".open-child-query", function (e) {

        e.preventDefault();

        var qid = decodeURIComponent($(this).attr("data-qid"));
        var tableName = $(this).attr("data-table");

        var tableTitle = "";

        if (tableName === "allocation") {
            tableTitle = "User Allocation";
        }
        else if (tableName === "audit") {
            tableTitle = "User Query History";
        }

        $("#childQueryModalLabel").text(
            tableTitle + " | Query Activity Details - Q_ID: " + qid
        );

        var modal = bootstrap.Modal.getOrCreateInstance(
            document.getElementById("childQueryModal")
        );

        modal.show();

        loadChildQueryGrid(qid);
    });

    // ======================================
    // DYNAMIC CHILD QUERY GRID - FINAL
    // STATUS-BASED ACTION & DOWNLOAD ACTION
    // ======================================

    var DOWNLOADABLE_STATUSES = ['executed', 'error', 'committed', 'rollback'];

    function normalizeStatus(status) {
        return status == null ? '' : String(status).trim().toLowerCase();
    }

    function escapeHtml(value) {
        return $('<div>').text(value == null ? '' : String(value)).html();
    }

    function submitPostForm(action, params) {
        var $form = $('<form>', {
            action: action,
            method: 'POST',
            style: 'display:none;'
        });

        Object.entries(params).forEach(function ([key, value]) {
            if (value !== undefined && value !== null) {
                $('<input>', {
                    type: 'hidden',
                    name: key,
                    value: String(value)
                }).appendTo($form);
            }
        });

        $('body').append($form);
        $form.trigger('submit');
    }

    function buildStatusActionHtml(row, rowIndex) {
        var statusNorm = normalizeStatus(row.STATUS);

        if (statusNorm === 'pending') {
            return `
            <div class="btn-group">
                <a href="javascript:void(0);" class="action-btn pending-row-btn" data-row="${rowIndex}" title="Pending">
                    <img src="/assets/icon/images/Pending2.png" class="approve-icon" alt="Pending" />
                </a>
            </div>
        `;
        }

        if (statusNorm === 'approved') {
            return `
            <div class="btn-group">
                <a href="javascript:void(0);" class="action-btn edit-row-btn" data-row="${rowIndex}" title="Approved">
                    <img src="/assets/icon/images/approve1.png" class="approve-icon" alt="Approved" />
                </a>
            </div>
        `;
        }

        return '';
    }

    function buildDownloadActionHtml(row) {
        var statusNorm = normalizeStatus(row.STATUS);
        var queryMasterId = row.QUERYMASTERID;

        if (DOWNLOADABLE_STATUSES.indexOf(statusNorm) !== -1) {
            return `
            <a href="javascript:void(0);"
               class="download-child-file"
               data-id="${escapeHtml(queryMasterId)}"
               data-status="${escapeHtml(row.STATUS)}"
               title="Download">
                <img src="/assets/icon/images/download.png"
                     class="download-icon"
                     alt="Download" />
            </a>
        `;
        }

        return '';
    }

    function bindChildGridEvents(tableId) {
        var $table = $(tableId);

        $table.off('click', '.edit-row-btn').on('click', '.edit-row-btn', function () {
            var dt = $table.DataTable();
            var rowData = dt.row($(this).closest('tr')).data();
            if (!rowData) return;

            var queryId = rowData.Q_ID || rowData.QUERYMASTERID || '';
            var fileId = rowData.FILEID;
            var statusRaw = rowData.STATUS || '';
            var hasFileId = fileId != null && String(fileId).trim() !== '';

            if (hasFileId) {
                submitPostForm('/DBManualConfiguration/IndexoracleManual', {
                    query2: statusRaw,
                    queryId: queryId,
                    FILEID: fileId
                });
            } else {
                submitPostForm('/DBManualConfiguration/IndexoracleManual', {
                    query2: statusRaw,
                    queryId: queryId
                });
            }
        });

        $table.off('click', '.download-child-file').on('click', '.download-child-file', function () {
            var id = $(this).data('id');
            if (!id) return;

            var queryMasterId = $(this).attr('data-id');
            downloadChildQueryFile(queryMasterId);
        });
    }

    function loadChildQueryGrid(qid) {
        var tableId = '#grdChildQuery';

        if ($.fn.DataTable.isDataTable(tableId)) {
            $(tableId).DataTable().clear().destroy();
        }

        $(tableId + ' thead').empty();
        $(tableId + ' tbody').empty();

        $.ajax({
            url: '/DBConfiguration/GetChildQueryColumns',
            type: 'GET',
            data: { qid: qid },
            success: function (response) {
                var columns = [];
                var header = '<tr>';

                $.each(response, function (i, item) {
                    var columnName = String(item[0] || '').trim();
                    if (!columnName) return;

                    header += '<th>' + escapeHtml(columnName) + '</th>';

                    columns.push({
                        data: columnName,
                        name: columnName,
                        defaultContent: '',
                        render: function (data, type, row) {
                            if (data == null) return '';

                            var upperCol = columnName.toUpperCase();

                            if (upperCol === 'QUERY') {
                                if (type !== 'display')

                                    return data;

                                return `<a href="javascript:void(0);"
                                                class="view-child-text view-query-link"
                                                data-id="${escapeHtml(row.QUERYMASTERID)}"
                                                data-type="QUERY"
                                                data-content="${encodeURIComponent(String(data))}">
                                                <i class="fa fa-eye"></i>
                                                <span>View</span>
                                            </a>`;
                            }

                            if (upperCol === 'ERRORMESSAGE') {
                                if (!data) return '';
                                if (type !== 'display') return data;
                                return `<a href="javascript:void(0);"
                                        class="view-child-text view-error-link"
                                        data-id="${escapeHtml(row.QUERYMASTERID)}"
                                        data-type="ERRORMESSAGE"
                                        data-content="${encodeURIComponent(String(data))}">
                                        <i class="fa fa-eye"></i>
                                        <span>View</span>
                                    </a>`;
                            }

                            return escapeHtml(data);
                        }
                    });
                });

                header += '<th>ACTION</th></tr>';

                columns.push({
                    data: null,
                    name: 'ACTION',
                    orderable: false,
                    searchable: false,
                    defaultContent: '',
                    render: function (data, type, row, meta) {
                        if (type !== 'display') return '';

                        // var statusHtml = buildStatusActionHtml(row, meta.row);
                        // var downloadHtml = buildDownloadActionHtml(row);

                        // if (!statusHtml && !downloadHtml) return '';

                        // return `<div class="action-cell-wrapper">${statusHtml}${downloadHtml}</div>`;

                        var downloadHtml = buildDownloadActionHtml(row);

                        if (!downloadHtml) return '';

                        return `<div class="action-cell-wrapper">${downloadHtml}</div>`;
                    }
                });

                $(tableId + ' thead').html(header);

                $(tableId).DataTable({
                    processing: true,
                    serverSide: true,
                    searching: true,
                    ordering: false,
                    paging: true,
                    pageLength: 10,
                    lengthMenu: [10, 25, 50, 100],
                    scrollX: false,
                    autoWidth: true,
                    destroy: true,
                    columns: columns,
                    ajax: {
                        url: '/DBConfiguration/GetChildQueryHistory',
                        type: 'POST',
                        data: function (d) {
                            d.qid = qid;
                        }
                    },
                    
               
                    language: {
                        emptyTable: 'No Child Query Records Found'
                    }
                });

                bindChildGridEvents(tableId);
            },
            error: function () {
                Swal.fire(
                    'Error',
                    'Unable to load child query columns.',
                    'error'
                );
            }
        });
    }




    // ======================================
    // DOWNLOAD BUTTON CLICK EVENT
    // ======================================

    $(document).on('click', '.download-child-file', function () {

        var queryMasterId = $(this).attr('data-id');

        console.log('Download QUERYMASTERID:', queryMasterId);

        if (!queryMasterId) {

            showAlert('Warning', 'Query Master ID not found.');
            return;

        }

        // Call existing download function
        downloadChildQueryFile(queryMasterId);

    });



    /* ==========================================
       VIEW FULL QUERY / ERROR MESSAGE
    ========================================== */

    $(document).on('click', '.view-child-text', function (e) {

        e.preventDefault();

        var type = $(this).attr('data-type');
        var content = $(this).attr('data-content');

        // Decode full query or error message
        var fullText = content
            ? decodeURIComponent(content)
            : '';

        // Set popup title
        if (type === 'QUERY') {

            $('#childTextTitle').text('Full Query Details');

        } else {

            $('#childTextTitle').text('Error Message Details');

        }

        // Display full content
        $('#childTextContent').text(fullText);

        // Open Bootstrap 5 modal
        var modalElement = document.getElementById('childTextModal');

        var modal = bootstrap.Modal.getOrCreateInstance(modalElement);

        modal.show();

    });






});





function downloadChildQueryFile(queryMasterId) {

    if (!queryMasterId) {
        showAlert('Warning', 'Query Master ID not found.');
        return;
    }

    const downloadUrl =
        '/DBConfiguration/DownloadFileOracle_ForSpool?fileId=' +
        encodeURIComponent(queryMasterId);

    const xhr = new XMLHttpRequest();

    xhr.open("GET", downloadUrl, true);
    xhr.responseType = "blob";

    xhr.onload = function () {

        if (xhr.status === 200) {

            const contentType =
                xhr.getResponseHeader("Content-Type") || "";

            // Handle JSON response
            if (contentType.includes("application/json")) {

                const reader = new FileReader();

                reader.onload = function () {

                    try {
                        const response = JSON.parse(reader.result);

                        showAlert(
                            'Download Failed',
                            response.message || 'Unable to download file.'
                        );

                    } catch (e) {
                        showAlert('Error', 'Invalid server response.');
                    }
                };

                reader.readAsText(xhr.response);
                return;
            }

            // Download file
            const blob = xhr.response;

            const blobUrl = window.URL.createObjectURL(blob);

            const a = document.createElement('a');

            a.href = blobUrl;
            a.download = 'ChildQuery_' + queryMasterId;

            document.body.appendChild(a);
            a.click();

            document.body.removeChild(a);

            window.URL.revokeObjectURL(blobUrl);

        }
        else if (xhr.status === 404) {

            showAlert('File Not Found', 'Requested file not found.');

        }
        else {

            showAlert('Download Error', 'Unable to download file.');

        }
    };

    xhr.onerror = function () {

        showAlert('Network Error', 'Unable to reach server.');

    };

    xhr.send();
}






function downloadMethod(g_id) {

    console.log("downloadMethod called:", g_id);

    if (!g_id) {
        showAlert('Warning', 'Unable to download.');
        return;
    }

    const downloadUrl = '/DBConfiguration/DownloadFileOracle_ForSpool?fileId=' + g_id;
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
