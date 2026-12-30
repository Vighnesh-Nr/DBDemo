
function getActionUrl(id) {
    var element = document.getElementById(id);
    if (!element || !element.value) {
        console.error("Missing MVC URL hidden input: #" + id);
        return "";
    }
    return element.value;
}



$(document).ready(function () {
    // Delegated handlers support DataTables rows recreated during paging/redraw.





    document.addEventListener('DOMContentLoaded', function () {

        const closeBtn = document.getElementById('closeQueryModal');

        closeBtn.addEventListener('click', function () {

            const modalElement = document.getElementById('dataModal');

            const modal = bootstrap.Modal.getInstance(modalElement);

            if (modal) {
                modal.hide();
            }

        });

    });
 






    $("#txtareaQuery").on("keypress", function () {
        var scrollHeight = 0;
        scrollHeight = parseInt(this.scrollHeight) + 2;
        $(this).attr("style", 'height: ' + scrollHeight + 'px !important');
        $(this).css("overflow", "hidden");
    });


    $('#txtareaQuery').keyup(function () {
        if ($('#txtareaQuery').val().trim().length > 0) {
            $('#DBTablesId').prop('disabled', true);
            $('#DBTablesId').val("");
            $('#grdTable thead').empty();
            $('#grdTable tbody').empty();
            $("#Table_wrapper").css('display', 'none');
            //$("body").addClass("hid_o");
            $('#post').removeClass("show").addClass("hide");
        }
        else {
            $('#DBTablesId').prop('disabled', false);
            $('#txtareaQuery').val("");
            $("#txtareaQuery").removeAttr("style");
        }
    });




    $("#grdTable_filter input").change(function () {
        if ($("#btnAddProd").attr("disabled")) {
            $("#btnAddProd").attr("disabled", false);
        }
    });





    function updateProdData(i) {
        var cellValue = $("#grdTable").find("tr").eq(i + 1).find("td").eq(2).text();

        // Create a form element dynamically
        var form = $("<form>", { action: getActionUrl("managerView"), method: "POST" });

        // Create a hidden input field for the query value
        var queryInput = $('<input type = "hidden" name = "query" value = "' + encodeURIComponent(cellValue) + '" > ');

        // Append the input field to the form
        form.append(queryInput);

        // Append the form to the body and submit it
        $('body').append(form);
        form.submit();
    }



    $(document).ready(function () {

        // Approval table cell click event
        $('#grdTableApproval').on('click', 'td', function (event) {
            if ($(event.target).closest('button, a').length) return;

            var table = $('#grdTableApproval').DataTable();
            var rowData = table.row($(this).closest('tr')).data();

            if (!rowData) {
                return;
            }

            var cellIndex = table.cell(this).index();
            if (!cellIndex) return;
            var colIndex = cellIndex.column;
            var columnName = String(table.settings()[0].aoColumns[colIndex].mData || '').toUpperCase();
            var queryId = rowData.Q_ID;
            var queryColumnIndex = columnName === 'QUERY' || columnName === 'QUERY_TEXT';
            var query_reason = columnName === 'QUERY_REASON';
            if (queryColumnIndex || query_reason) {
                $.ajax({
                    type: "POST",
                    url: getActionUrl("getApprovalDetails"),
                    data: JSON.stringify({
                        queryId: queryId
                    }),
                    dataType: "json",
                    contentType: "application/json; charset=utf-8",

                    success: function (response) {

                        if (response.success && response.query) {

                            if (queryColumnIndex) {

                                $('#queryDetails').text(response.query);
                                $('#dataModalLabel').text('Query Details');

                                $('#Remark').hide();
                                $('#ERRORMESSAGE').hide();
                                $('#query_reason').hide();

                                $('#queryDetails').show();

                            } else if (query_reason) {

                                $('#query_reason').text(
                                    response.query_reason
                                );

                                $('#dataModalLabel').text('Query Reason');

                                $('#queryDetails').hide();
                                $('#Remark').hide();
                                $('#ERRORMESSAGE').hide();

                                $('#query_reason').show();
                            }

                            $('#dataModal').modal('show');

                        } else {

                            $('#queryDetails').text(
                                response.message ||
                                "Query details not found."
                            );

                            $('#dataModal').modal('show');
                        }
                    },

                    error: function () {

                        $('#queryDetails').text(
                            "Error fetching query details."
                        );

                        $('#dataModal').modal('show');
                    }
                });
            }
        });


        // Audit table cell click event
        $('#grdTableAudit').on('click', 'td', function (event) {
            if ($(event.target).closest('button, a').length) return;

            var table = $('#grdTableAudit').DataTable();
            var rowData = table.row($(this).closest('tr')).data();

            if (!rowData) {
                return;
            }

            var cellIndex = table.cell(this).index();
            if (!cellIndex) return;
            var colIndex = cellIndex.column;
            var columnName = String(table.settings()[0].aoColumns[colIndex].mData || '').toUpperCase();
            var queryId = rowData.Q_ID;
            var queryColumnIndex = columnName === 'QUERY' || columnName === 'QUERY_TEXT';
            var query_reason = columnName === 'QUERY_REASON';
            var remarkColumnIndex = columnName === 'REMARK';
            var errormessageColumnIndex = columnName === 'ERRORMESSAGE' || columnName === 'ERROR_MESSAGE';
            if (queryColumnIndex || remarkColumnIndex || errormessageColumnIndex || query_reason) {
                $.ajax({
                    type: "POST",
                    url: getActionUrl("getAuditDetails"),
                    data: JSON.stringify({
                        queryId: queryId
                    }),
                    dataType: "json",
                    contentType: "application/json; charset=utf-8",

                    success: function (response) {

                        if (response.success) {

                            $('#queryDetails').hide();
                            $('#Remark').hide();
                            $('#ERRORMESSAGE').hide();
                            $('#query_reason').hide();

                            if (queryColumnIndex) {

                                $('#queryDetails').text(
                                    response.query || ""
                                );

                                $('#dataModalLabel').text(
                                    'Query Details'
                                );

                                $('#queryDetails').show();

                            } else if (
                                remarkColumnIndex
                            ) {

                                $('#Remark').text(
                                    response.remark || ""
                                );

                                $('#dataModalLabel').text(
                                    'Remark Details'
                                );

                                $('#Remark').show();

                            } else if (
                                errormessageColumnIndex
                            ) {

                                $('#ERRORMESSAGE').text(
                                    response.errormessage || ""
                                );

                                $('#dataModalLabel').text(
                                    'Error Message Details'
                                );

                                $('#ERRORMESSAGE').show();

                            } else if (query_reason) {

                                $('#query_reason').text(
                                    response.query_reason || ""
                                );

                                $('#dataModalLabel').text(
                                    'Query Reason'
                                );

                                $('#query_reason').show();
                            }

                            $('#dataModal').modal('show');

                        } else {

                            $('#queryDetails').text(
                                response.message ||
                                "Details not found."
                            );

                            $('#dataModal').modal('show');
                        }
                    },

                    error: function () {

                        $('#queryDetails').text(
                            "Error fetching audit details."
                        );

                        $('#dataModal').modal('show');
                    }
                });
            }
        });

    });        // Hide modal when clicking outside
        $(document).on('click', function (event) {
            if (
                !$(event.target).closest('#dataModal').length &&
                !$(event.target).is('#dataModal')
            ) {
                $('#dataModal').modal('hide');
            }
        });

}); // End outer document.ready




// Initialize Approval and Audit tabs
$(document).ready(function () {
    document.addEventListener('DOMContentLoaded', function () {
        const closeBtn = document.getElementById('closeQueryModal');
        if (closeBtn) {
            closeBtn.addEventListener('click', function () {
                const modalElement = document.getElementById('dataModal');
                const modal = bootstrap.Modal.getInstance(modalElement);
                if (modal) {
                    modal.hide();
                }
            });
        }
    });

    const tabs = document.querySelectorAll(".nav-link");
    tabs.forEach(tab => {
        tab.addEventListener("click", function () {
            tabs.forEach(t => {
                t.classList.remove("active");
                t.style.backgroundColor = "#FCECEF";
                t.style.color = "#8E1730";
            });
            this.classList.add("active");
            this.style.backgroundColor = "#A70925";
            this.style.color = "white";
        });
    });



    $("#txtareaQuery").on("keypress", function () {
        var scrollHeight = parseInt(this.scrollHeight) + 2;
        $(this).attr("style", 'height: ' + scrollHeight + 'px !important');
        $(this).css("overflow", "hidden");
    });

    $('#txtareaQuery').keyup(function () {
        if ($('#txtareaQuery').val().trim().length > 0) {
            $('#DBTablesId').prop('disabled', true);
            $('#DBTablesId').val("");
            $('#grdTable thead').empty();
            $('#grdTable tbody').empty();
            $("#Table_wrapper").css('display', 'none');
            $('#post').removeClass("show").addClass("hide");
        } else {
            $('#DBTablesId').prop('disabled', false);
            $('#txtareaQuery').val("");
            $("#txtareaQuery").removeAttr("style");
        }
    });

    $("#DBTablesId").change(function (e) {
        e.preventDefault();
        $('#grdTable_wrapper #btnAddProd').remove();
        $('#grdTable thead').empty();
        $('#grdTable tbody').empty();
        $("#Loader").show();
    });

    $("#grdTable_filter input").change(function () {
        if ($("#btnAddProd").attr("disabled")) {
            $("#btnAddProd").attr("disabled", false);
        }
    });

    function updateProdData(i) {
        var cellValue = $("#grdTable").find("tr").eq(i + 1).find("td").eq(2).text();
        var form = $("<form>", { action: getActionUrl("managerView"), method: "POST" });
        var queryInput = $('<input type="hidden" name="query" value="' + encodeURIComponent(cellValue) + '">');
        form.append(queryInput);
        $('body').append(form);
        form.submit();
    }

    // Hide modal when clicking outside
    $(document).on('click', function (event) {
        if (!$(event.target).closest('#dataModal').length && !$(event.target).is('#dataModal')) {
            $('#dataModal').modal('hide');
        }
    });

    $(document).on("click", ".oracle-download-spool", function (event) {
        event.preventDefault();
        event.stopPropagation();
        var queryId = $(this).attr("data-query-id");
        downloadMethod(queryId); // This triggers your function above
    });

    // Approve
    $(document).off("click", "#btnApprove");

    $(document).on("click", "#btnApprove", function (event) {

        event.preventDefault();

        if (!selectedQid) {
            Swal.fire("Error", "Query ID not found.", "error");
            return;
        }

        showUpdateModal(selectedQid);
    });


    // Reject
    $(document).off("click", "#btnReject");

    $(document).on("click", "#btnReject", function (event) {

        event.preventDefault();

        if (!selectedQid) {
            Swal.fire("Error", "Query ID not found.", "error");
            return;
        }

        removeProdData(selectedQid);
    });

    var columns = [];

    var t0;

    var count = 1;

    var table;

    // Initial cleanup & Setup Tabs
    $('#claimApprovalContent').show().removeClass('d-none').prop('hidden', false);
    $('#claimAuditContent').hide().addClass('d-none').prop('hidden', true);
    $('#grdTable').hide();

    $('#grdTableApproval_head, #grdTableAudit_head, #grdTable_head').empty();
    $('#grdTableApproval_body, #grdTableAudit_body, #grdTable_body').empty();

    function showManagerTab(isAudit) {
        var approval = $('#claimApprovalContent');
        var audit = $('#claimAuditContent');

        if (isAudit) {
            audit.removeClass('d-none').prop('hidden', false).show();
            approval.addClass('d-none').prop('hidden', true).hide();
        } else {
            approval.removeClass('d-none').prop('hidden', false).show();
            audit.addClass('d-none').prop('hidden', true).hide();
        }

        $('#claimApprovalTab').toggleClass('active oracle-tab-active', !isAudit).attr('aria-selected', String(!isAudit));
        $('#claimAuditTab').toggleClass('active oracle-tab-active', isAudit).attr('aria-selected', String(isAudit));

      
        if (isAudit) {
            $('#claimAuditTab').css({ 'background-color': '#A70925', 'padding': '2px 10px', 'border-radius': '0px' });
            $('#claimAuditTab')[0].style.setProperty('color', '#fff', 'important');

            $('#claimApprovalTab').css({ 'background-color': '#FCECEF', 'padding': '2px 10px' });
            $('#claimApprovalTab')[0].style.setProperty('color', '#8E1730', 'important');
        } else {
            $('#claimApprovalTab').css({ 'background-color': '#A70925', 'padding': '2px 10px', 'border-radius': '0px' });
            $('#claimApprovalTab')[0].style.setProperty('color', '#fff', 'important');

            $('#claimAuditTab').css({ 'background-color': '#FCECEF', 'padding': '2px 10px' });
            $('#claimAuditTab')[0].style.setProperty('color', '#8E1730', 'important');
        }

        setTimeout(function () {
            if ($.fn.DataTable) {
                $.fn.dataTable.tables({ visible: true, api: true }).columns.adjust();
            }
        }, 100);
    }

    showManagerTab(false);

    $('#claimApprovalTab').off('click.managerOracle').on('click.managerOracle', function (e) {
        e.preventDefault();
        showManagerTab(false);
        bindData(getActionUrl('bindApproval'), '#grdTableApproval', '#grdTableApproval_head', '#grdTableApproval_body');
    });

    $('#claimAuditTab').off('click.managerOracle').on('click.managerOracle', function (e) {
        e.preventDefault();
        showManagerTab(true);
        bindDataAudit(getActionUrl('bindAudit'), '#grdTableAudit', '#grdTableAudit_head', '#grdTableAudit_body');
    });
    

    // Function to bind data to a specified table
    function bindData(url, tableId, theadId, tbodyId) {
        $(theadId).empty();
        $(tbodyId).empty();
        $(tableId).empty();

        $.ajax({
            type: "GET",
            url: url,
            contentType: "application/json;charset=utf-8",
            dataType: 'json',
            success: function (response) {
                if (response.statuss === "SessionExpired") {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Session Expired',
                        text: 'Your session has expired. You will be redirected to the login page.',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        window.location.href = '/Login/Logout'; // Adjust as needed
                    });
                    return;
                }

                let columns = [];
                let thHTML = '';
                const obj = typeof response === "string" ? JSON.parse(response) : response;

                if (obj.length > 0) {
                    thHTML += '<tr>';
                    $.each(obj, function (i, item) {
                        thHTML += '<th class="nosort">' + $.trim(item[0]) + ' <input type="hidden" id="hdn' + $.trim(item[0]) + '" name="hdn' + $.trim(item[0]) + '" value="' + $.trim(item[1]) + '"></th>';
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
                                    //     'data-table="allocation">' +
                                    //     safeText +
                                    //     '</a>';

                                    return '<button type="button" class="qid-view-btn open-child-query" ' +
                                        'data-qid="' + encodeURIComponent(data == null ? "" : data) + '" ' +
                                        'data-table="Manger_allocation">' +
                                        safeText +
                                        '</button>';
                                }

                                return data == null ? "" : data;
                            }
                        });
                    });
                    // thHTML += '<th>Action</th>';
                    // thHTML += '</tr>';
                    // columns.push({
                    //     data: "Action",
                    //     name: "Action",
                    //     title: "Action",
                    //     value: "String"
                    // });
                }

                $(theadId).append(thHTML);
                $(theadId + ' tr').each(function () {
                    if (!$.trim($(this).text())) $(this).remove();
                });

                document.getElementById('tow').style.display = "block";

                bindTableUsingThead(getActionUrl("bindApprovalGrid"),
                    columns,
                    tableId,
                    tbodyId);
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

    // Function to bind data to a specified table using the columns and table IDs
    function bindTableUsingThead(url, columns, tableId, tbodyId) {
        $("#Loader").show();

        if ($.fn.DataTable.isDataTable(tableId)) {
            $(tbodyId).empty();
        }

        let table = $(tableId).DataTable({


            pagingType: 'full_numbers',
            destroy: true,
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
            dom: "<'row'<'col-lg-3 col-md-4 col-sm-12 text-center'l><'col-lg-6 col-md-4 col-sm-12 text-center'f><'col-lg-3 col-md-4 col-sm-12 text-center'B>>" +
                "<'row'<'col-12'tr>>" +
                "<'row'<'col-md-5 col-sm-12 text-center'i><'col-md-7 col-sm-12 text-center'p>>",


            buttons: [
                {
                    extend: 'excelHtml5',
                    text: 'Export',
                    className: 'btn btn--primary w-auto ml-1',
                    /* className: 'btn btn--primary',*/
                    exportOptions: {
                        columns: ':visible:not(:last-child)',
                        rows: ':visible'
                    }
                 },
                // {
                //     text: 'Execute Query',
                //     className: 'btn btn--primary  w-auto ml-1',
                //     /* className: 'btn btn--primary',*/
                //     action: function (e, dt, node, config) {

                //         AddRowProductData();
                //     }

                // }
            ],
            columns: columns,
            order: [[0, 'desc']],
            pagingType: 'full_numbers',

            columnDefs: [

                { searchable: false, orderable: false, targets: [-1] },
                { searchable: true, orderable: false, targets: "_all" },


                { className: "text-center", targets: "_all" },






                {
                    "render": function (data, type, full, meta) {
                        var i = meta.row;
                        var status = full.STATUS;
                        var actionButtons = '';
                        if (type !== 'display') return '';
                        var rowId = full.Q_ID || meta.row;


                        //                     if (status === 'Pending') {
                        //                         actionButtons = `
                        // <div class="btn-group">
                        //     <a class="action-btn edit-row-btn" data-row="${i}">
                        //         <img src="/assets/icon/images/approve1.png" class="approve-icon" />
                        //     </a>
                        //     <a class="action-btn delete-row-btn" data-row="${i}">
                        //         <img src="/assets/icon/images/delete.png" class="small-icon" />
                        //     </a>
                        // </div>`;
                        //                     } else {
                        //                         actionButtons = "";
                        //                     }
                        //                     return actionButtons;


                        // if (status === 'Pending') {
                        //     actionButtons = `
                        //     <div class="btn-group">
                        //         <a class="action-btn" approve-row-btn data-row="${i}">
                        //             <img src="/assets/icon/images/approve1.png" class="approve-icon" />
                        //         </a>
                        //         <a class="action-btn reject-row-btnn" data-row="${i}">
                        //             <img src="/assets/icon/images/reject1.png" class="small-icon" />
                        //         </a>
                        //     </div>`;
                        // }
                        // if (status === 'Pending') {
                        //     actionButtons = '<div class="btn-group oracle-action-group">' +
                        //         '<button type="button" class="action-btn approve-row-btn" data-id="' + rowId + '" data-row="' + meta.row + '" aria-label="Approve">' +
                        //         '<img src="/assets/icon/images/approve1.png" alt="Approve" class="small-icon"></button>' +
                        //         '<button type="button" class="action-btn reject-row-btn" data-id="' + rowId + '" data-row="' + meta.row + '" aria-label="Reject">' +
                        //         '<img src="/assets/icon/images/reject1.png" alt="Reject" class="small-icon"></button></div>';
                        // }
                        // //else if (status === 'approved') 
                        // //  {
                        // //                     actionbuttons = `
                        // // <div class="btn-group">
                        // //     <a class="action-btn edit-row-btn" data-row="${i}">
                        // //         <img src="/assets/icon/images/approve1.png" class="approve-icon" />
                        // //     </a>
                        // // </div>`;
                        // //  
                        // //}
                        // else {
                        //     actionButtons = "";
                        // }

                        return actionButtons = "";



                    },
                    "data": null,
                    "defaultContent": "",
                    "targets": [-1]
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
                },
                {
                    targets: [1], // Target the Q_ID column
                    visible: false // Hide Q_ID column by default
                }
            ],
            createdRow: function (row, data_use, dataIndex, cells) {


                // Even rows (0,2,4...) - White
                if (dataIndex % 2 === 0) {
                    $('td', row).css('background-color', '#ffffff');
                }
                // Odd rows (1,3,5...) - Light Grey
                else {
                    $('td', row).css('background-color', '#E9ECEF');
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
                    let jsonObj = json.data;

                    $(tbodyId).empty();
                    return json.data;
                },
                error: function (jqXHR, exception) {
                    $("#Loader").hide();
                    Errormsg(jqXHR, exception);
                },
                complete: function () {
                    Tablecss();
                    $("#Loader").hide();
                }

            },
            preDrawCallback: function () {
                $("#Loader").show(); // ✅ Show before DataTable draws (pagination/sort/search)
            },
            drawCallback: function () {
                $("#Loader").hide(); // ✅ Hide after DataTable render completes
            },
            pageLength: 50,
            lengthMenu: [[50, 200, 500, 1000], ['50', '200', '500', '1000']],
            responsive: false,
            autoWidth: false,
            initComplete: function () {
                let y = $(tableId).find("[id^='td']");
                for (let j = 0; j < y.length; j++) {
                    $(y[j]).hide();
                    $(y[j]).find(".form-control").hide();
                }




                $('#grdTableApproval input[type="search"]').on('input', function () {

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


                $(tableId).on('click', '.edit-row-btn', function () {
                    var row = $(this).data('row');
                    editRowProductData(row);
                });

                $(tableId).on('click', '.delete-row-btn', function () {
                    var row = $(this).data('row');
                    deleteMethod(row);
                });
            },
            autoFill: true,
            bFilter: true
        });

        $(".newrow").attr("ID", "btnAddProd");
    }


    // Function to bind data to a specified table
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
                        thHTML += '<th class="nosort">' + $.trim(item[0]) + ' <input type="hidden" id="hdn' + $.trim(item[0]) + '" name="hdn' + $.trim(item[0]) + '" value="' + $.trim(item[1]) + '"></th>';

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






                    thHTML += '<th>Action</th>';
                    thHTML += '</tr>';
                    columns.push({
                        data: "Action",
                        name: "Action",
                        title: "Action",
                        value: "String"
                    });





                }

                $(theadId).append(thHTML);
                $(theadId + ' tr').each(function () {
                    if (!$.trim($(this).text())) $(this).remove();
                });

                document.getElementById('tow').style.display = "block";


                bindTableUsingTheadAudit(getActionUrl("bindAuditGrid") ,
                    columns,
                    tableId,
                    tbodyId);
            },
            error: function (xhr, status, error, xhr) {
                $("#Loader").hide();
                console.log(status); // parsererror
                Errormsg(jqXHR, exception);
            },
            complete: function () {
                $("#Loader").hide();
            }
        });
    }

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
                            return `
                            <a href="#" class="download-btn" data-id="${Q_ID}">
                                <img src="/assets/icon/images/download.png" alt="Download" class="download-icon" />
                            </a>
                        `;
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

                },

                //{
                //  targets: , // Target the Q_ID column
                //  visible: false // Hide Q_ID column by default
                //}
            ],
            createdRow: function (row, data_use, dataIndex, cells) {




                // Even rows (0,2,4...) - White
                if (dataIndex % 2 === 0) {
                    $('td', row).css('background-color', '#ffffff');
                }
                // Odd rows (1,3,5...) - Light Blue
                else {
                    $('td', row).css('background-color', '#E9ECEF');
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

                    var qid = $(this).data('id');
                    downloadMethod(qid);
                });
            },
            autoFill: true,
            bFilter: true
        });

        $(".newrow").attr("ID", "btnAddProd");
    }



    // Approval table styling
    function Tablecss() {

        $("#Table_wrapper").removeAttr("style");

        if (count === 1) {
            count = 2;
        }

        $("#grdTableApproval")
            .parent()
            .addClass("oracle-table-scroll");

        $("#grdTableApproval")
            .parent()
            .parent()
            .addClass("w-100 m-auto");

        $("#grdTableApproval_info")
            .addClass("oracle-info-text");

        $("#grdTableApproval_wrapper")
            .removeClass("form-inline");

        $("#grdTableApproval_paginate ul li a")
            .addClass("page-link");

        $("#grdTableApproval_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");
    }


    // Audit table styling
    function TablecssgrdTableAudit() {

        $("#Table_wrapper").removeAttr("style");

        if (count === 1) {
            count = 2;
        }

        $("#grdTableAudit")
            .parent()
            .addClass("oracle-table-scroll");

        $("#grdTableAudit")
            .parent()
            .parent()
            .addClass("w-100 m-auto");

        $("#grdTableAudit_info")
            .addClass("oracle-info-text");

        $("#grdTableAudit_wrapper")
            .removeClass("form-inline");

        $("#grdTableAudit_paginate ul li a")
            .addClass("page-link");

        $("#grdTableAudit_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");
    }


    // Load Approval table on initial page load
    bindData(
        getActionUrl("bindApproval"),
        "#grdTableApproval",
        "#grdTableApproval_head",
        "#grdTableApproval_body"
    );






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
            tableTitle = "User Audit";
        }

        $("#childQueryModalLabel").text(
            tableTitle + " | Query Activity Details - Q_ID: " + qid
        );

        var modal = bootstrap.Modal.getOrCreateInstance(
            document.getElementById("childQueryModal")
        );

        modal.show();
        if (tableName === 'Manger_allocation') {
            $('#managerActionButtons').show();
        } else {
            $('#managerActionButtons').hide();
        }

        loadChildQueryGrid(qid, tableName);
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

      //   if (statusNorm === 'approved') {
      //       return `
      //     <div class="btn-group">
      //         <a href="javascript:void(0);" class="action-btn edit-row-btn" data-row="${rowIndex}" title="Approved">
      //             <img src="/assets/icon/images/approve1.png" class="approve-icon" alt="Approved" />
      //         </a>
      //     </div>
      // `;
      //   }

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

    var selectedQid = null;
    function loadChildQueryGrid(qid, tableName) {

        var tableId = '#grdChildQuery';

        selectedQid = qid;

        // Show / Hide Footer buttons
        if (tableName === 'Manger_allocation') {
            $('#managerActionButtons').show();
        } else {
            $('#managerActionButtons').hide();
        }

        if ($.fn.DataTable.isDataTable(tableId)) {
            $(tableId).DataTable().clear().destroy();
        }

        $(tableId + ' thead').empty();
        $(tableId + ' tbody').empty();

        $.ajax({
            url: '/DBManager/GetChildQueryColumns',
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

                                if (type !== 'display') return data;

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

                // ACTION column
                columns.push({
                    data: null,
                    name: 'ACTION',
                    orderable: false,
                    searchable: false,
                    defaultContent: '',

                    render: function (data, type, row) {

                        if (type !== 'display') return '';

                        var actionHtml = '';

                        if (tableName === 'audit') {
                            actionHtml = buildDownloadActionHtml(row) || '';
                        }

                        return `
                        <div class="action-cell-wrapper d-flex gap-2">
                            ${actionHtml}
                        </div>
                    `;
                    }
                });

                $(tableId + ' thead').html(header);

                // Initialize DataTable
                var childTable = $(tableId).DataTable({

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
                        url: '/DBManager/GetChildQueryHistory',
                        type: 'POST',

                        data: function (d) {
                            d.qid = qid;
                        }
                    },

                    language: {
                        emptyTable: 'No Child Query Records Found'
                    }
                });

                // ==================================
                // GRID ROW SELECTION
                // ==================================

                $(tableId + ' tbody')
                    .off('click', 'tr')
                    .on('click', 'tr', function (e) {

                        if ($(e.target).closest('a, button').length) {
                            return;
                        }

                        var rowData = childTable.row(this).data();

                        if (!rowData) return;

                        if (tableName !== 'Manger_allocation') return;

                        var status = String(rowData.STATUS || '')
                            .trim()
                            .toUpperCase();

                        if (status !== 'PENDING') {
                            selectedQid = null;

                            $(tableId + ' tbody tr').removeClass('selected');
                            return;
                        }

                        // Get Q_ID
                        selectedQid = rowData.Q_ID;

                        $(tableId + ' tbody tr').removeClass('selected');
                        $(this).addClass('selected');

                    });

                // Bind existing grid events
                bindChildGridEvents(tableId, tableName);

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

}); // End inner document.ready


// ==========================================
// APPROVE REQUEST
// ==========================================
function showUpdateModal(Q_ID) {

    if (!Q_ID) {
        Swal.fire("Error", "Query ID not found.", "error");
        return;
    }

    var form = $("<form>", {
        action: getActionUrl("managerView"),
        method: "POST"
    });

    form.append($("<input>", {
        type: "hidden",
        name: "queryId",
        value: Q_ID
    }));

    form.append($("<input>", {
        type: "hidden",
        name: "actionType",
        value: "update"
    }));

    $("body").append(form);

    form.trigger("submit");
}


// ==========================================
// REJECT REQUEST
// ==========================================
function removeProdData(Q_ID) {

    if (!Q_ID) {
        Swal.fire("Error", "Query ID not found.", "error");
        return;
    }

    var form = $("<form>", {
        action: getActionUrl("managerView"),
        method: "POST"
    });

    form.append($("<input>", {
        type: "hidden",
        name: "queryId",
        value: Q_ID
    }));

    form.append($("<input>", {
        type: "hidden",
        name: "actionType",
        value: "reject"
    }));

    $("body").append(form);

    form.trigger("submit");
}



// Download by redirecting to a file stream (XHR pre-check)
function downloadMethod(g_id) {
    if (!g_id) {
        Swal.fire({
            icon: 'warning',
            title: 'Invalid ID',
            text: 'Unable to download.'
        });
        return;
    }

    const downloadUrl = `/DBManager/DownloadFileOracle_ForSpool?fileId=${g_id}`;
    const xhr = new XMLHttpRequest();
    xhr.open("GET", downloadUrl, true);
    xhr.responseType = 'text';

    xhr.onload = function () {
        if (xhr.status === 200) {
            let responseText = xhr.responseText;

            try {
                const json = JSON.parse(responseText);

                if (json.success === false && json.message) {
                    Swal.fire({
                        icon: 'error',
                        title: 'Download Failed',
                        text: json.message
                    });
                    return;
                }
            } catch (e) {
                // Not a JSON response, continue to download
            }

            // Proceed to download
            window.location.href = downloadUrl;

        } else if (xhr.status === 404) {
            Swal.fire({
                icon: 'error',
                title: 'File Not Found',
                text: 'The requested file could not be found.'
            });
        } else {
            Swal.fire({
                icon: 'error',
                title: 'Download Error',
                text: 'An error occurred while downloading the file. Please try again.'
            });
        }
    };

    xhr.onerror = function () {
        Swal.fire({
            icon: 'error',
            title: 'Network Error',
            text: 'Unable to reach the server.'
        });
    };

    xhr.send();


}



// ==========================================
// COMMON AJAX ERROR HANDLING
// ==========================================
function Errormsg(jqXHR, exception) {

    $("#Loader").hide();

    var msg = "";

    if (jqXHR.status === 0) {

        msg = "Not connected. Please verify your network.";

    } else if (jqXHR.status === 401) {

        msg = "Unauthorized request. Please log in again.";

    } else if (jqXHR.status === 403) {

        msg = "You do not have permission to perform this action.";

    } else if (jqXHR.status === 404) {

        msg = "Requested page not found [404].";

    } else if (jqXHR.status === 500) {

        msg = "Internal Server Error [500].";

    } else if (exception === "parsererror") {

        msg = "Requested JSON parse failed.";

    } else if (exception === "timeout") {

        msg = "Timeout error.";

    } else if (exception === "abort") {

        msg = "AJAX request aborted.";

    } else {

        msg = "An unexpected server error occurred.";
    }

    Swal.fire({
        icon: "error",
        title: "Error",
        text: msg,
        confirmButtonText: "OK"
    });

    $("#post div.text")
        .empty()
        .text(msg);

    $("#post")
        .addClass("alert-warning")
        .show();
}