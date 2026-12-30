$(document).ready(function () {

    console.log("Home.js loaded");

    $("#Loader").hide();

    const tabs = document.querySelectorAll(".nav-link");

    tabs.forEach(tab => {
        tab.addEventListener("click", function () {
            // Remove active styles from all tabs
            tabs.forEach(t => {
                t.classList.remove("active");
                t.style.backgroundColor = "2f8718";
                t.style.color = "black";
            });

            // Add active styles to the clicked tab
            this.classList.add("active");
            this.style.backgroundColor = "#2f8718 "; // Active tab background
            this.style.color = "white"; // Active tab text color
        });
    });

    $('#grdTableUserAllocation').off('click', 'td');

    $('#grdTableUserAllocation').on('click', 'td', function () {

        var table = $('#grdTableUserAllocation').DataTable();
        var rowData = table.row($(this).closest('tr')).data();

        var columnIndex = table.cell(this).index().column;
        var columnName = table.settings()[0].aoColumns[columnIndex].data;

        var queryId = rowData.Q_ID;
        var status = rowData.STATUS;

        // var nonTriggeringColumns = [
        //     "Q_ID",
        //     "IP",
        //     "DB_NAME",
        //     "SID",
        //     "TICKETID",
        //     "STATUS",
        //     "CREATED_DATE",
        //     "EXECUTED_DATE"
        // ];

        // if (nonTriggeringColumns.includes(columnName))
        //     return false;

        // Edit Manager
        if (columnName === "ACTION") {

            if (status === "Pending") {
                editReportingData(table.row($(this).closest('tr')).index());
            }

            return false;
        }

        if (columnName === "QUERY" || columnName === "QUERY_REASON") {

            $.ajax({
                type: "POST",
                url: "/DBConfiguration/GetQueryDetailsOracle",
                data: JSON.stringify({ queryId: queryId }),
                contentType: "application/json; charset=utf-8",
                dataType: "json",

                success: function (response) {

                    if (response.success) {

                        if (columnName === "QUERY") {

                            $('#queryDetails').text(response.query);
                            $('#dataModalLabel').text('Query Details');
                            $('#queryDetails').show();
                            $('#query_reason,#ERRORMESSAGE,#Remark').hide();

                        }
                        else if (columnName === "QUERY_REASON") {

                            $('#query_reason').text(response.query_reason);
                            $('#dataModalLabel').text('Query Reason');
                            $('#query_reason').show();
                            $('#queryDetails,#ERRORMESSAGE,#Remark').hide();
                        }

                        $('#dataModal').modal('show');
                    }
                }
            });
        }

    });




    $('#grdTableAudit').off('click', 'td');

    $('#grdTableAudit').on('click', 'td', function () {

        var table = $('#grdTableAudit').DataTable();
        var rowData = table.row($(this).closest('tr')).data();

        var columnIndex = table.cell(this).index().column;
        var columnName = table.settings()[0].aoColumns[columnIndex].data;

        var queryId = rowData.Q_ID;

        // var nonTriggeringColumns = [
        //     "Q_ID",
        //     "IP",
        //     "DB_NAME",
        //     "SID",
        //     "TICKETID",
        //     "SENDER",
        //     "QUERY_TYPE",
        //     "CREATED_DATE",
        //     "STATUS",
        //     "EXECUTED_DATE",
        //     "ACTION"
        // ];

        // if (nonTriggeringColumns.includes(columnName))
        //     return false;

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

                    if (response.success) {

                        if (columnName === "QUERY") {

                            $('#queryDetails').text(response.query);
                            $('#dataModalLabel').text("Query Details");
                            $('#queryDetails').show();
                            $('#query_reason,#ERRORMESSAGE,#Remark').hide();

                        }
                        else if (columnName === "QUERY_REASON") {

                            $('#query_reason').text(response.query_reason);
                            $('#dataModalLabel').text("Query Reason");
                            $('#query_reason').show();
                            $('#queryDetails,#ERRORMESSAGE,#Remark').hide();

                        }
                        else if (columnName === "ERROR") {

                            $('#ERRORMESSAGE').text(response.errormessage);
                            $('#dataModalLabel').text("Error Details");
                            $('#ERRORMESSAGE').show();
                            $('#queryDetails,#query_reason,#Remark').hide();
                        }

                        $('#dataModal').modal('show');
                    }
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


    var columns = [];

    var t0;
    // Show the claim approval table by default
    $('#UserAllocationContent').show();
    $('#UserAuditContent').hide();
    $('#grdTable').hide();
    $('#grdTableUserAllocation_head').empty();
    $('#grdTableAudit_head').empty();
    $('#grdTableUserAllocation_body').empty();
    $('#grdTableAudit_body').empty();
    $('#grdTable_head').empty();
    $('#grdTable_body').empty();

   $('#UserAllocationTab').on('click', function () {

    toggleTabContent('#UserAllocationContent', '#UserAuditContent', '#UserAllocationTab', '#UserAuditTab');

       document.getElementById("UserAllocationTab").style.setProperty("background-color", "#A70925", "important");
    document.getElementById("UserAllocationTab").style.setProperty("color", "white", "important");
    document.getElementById("UserAllocationTab").style.setProperty("padding", "2px 10px", "important");
       document.getElementById("UserAllocationTab").style.setProperty("border-radius", "0px", "important");

       document.getElementById("UserAuditTab").style.setProperty("background-color", "#FCECEF", "important");
       document.getElementById("UserAuditTab").style.setProperty("color", "#8E1730", "important");
    document.getElementById("UserAuditTab").style.setProperty("padding", "2px 10px", "important");
});

$('#UserAuditTab').on('click', function () {

    toggleTabContent('#UserAuditContent', '#UserAllocationContent', '#UserAuditTab', '#UserAllocationTab');

    document.getElementById("UserAuditTab").style.setProperty("background-color", "#A70925", "important");
    document.getElementById("UserAuditTab").style.setProperty("color", "white", "important");
    document.getElementById("UserAuditTab").style.setProperty("padding", "2px 10px", "important");
    document.getElementById("UserAuditTab").style.setProperty("border-radius", "0px", "important");

    document.getElementById("UserAllocationTab").style.setProperty("background-color", "#FCECEF", "important");
    document.getElementById("UserAllocationTab").style.setProperty("color", "#8E1730", "important");
    document.getElementById("UserAllocationTab").style.setProperty("padding", "2px 10px", "important");
});

    $('#UserAllocationTab').on('click', function () {
        bindData('/DBConfiguration/BindOracle',
            '#grdTableUserAllocation',
            '#grdTableUserAllocation_head',
            '#grdTableUserAllocation_body');
    });

    $('#UserAuditTab').on('click', function () {
        bindDataAudit('/DBConfiguration/BindAuditOracle',
            '#grdTableAudit',
            '#grdTableAudit_head',
            '#grdTableAudit_body');
    });

    // Function to toggle tab content
    function toggleTabContent(showContent, hideContent, activeTab, inactiveTab) {
        $(showContent).show();
        $(hideContent).hide();
        $('#grdTable').hide();
        $(activeTab).addClass('active');
        $(inactiveTab).addClass('active');
    }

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
                                        'data-table="allocation">' +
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

                bindTableUsingThead('/DBConfiguration/BindGridOracle',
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
                {
                    text: 'Execute Query',
                    className: 'btn btn--primary  w-auto ml-1',
                    /* className: 'btn btn--primary',*/
                    action: function (e, dt, node, config) {

                        AddRowProductData();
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
                    "render": function (data, type, full, meta) {
                        var i = meta.row;
                        var status = full.STATUS;
                        var actionButtons = '';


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


                        if (status === 'Pending')
                        {
                            actionButtons = `
                            <div class="btn-group">
                                <a class="action-btn" data-row="${i}">
                                    <img src="/assets/icon/images/Pending2.png" class="approve-icon" />
                                </a>
                                <a class="action-btn delete-row-btn" data-row="${i}">
                                    <img src="/assets/icon/images/delete.png" class="small-icon" />
                                </a>
                            </div>`;
                         } 
                        //else if (status === 'Approved') 
                        //  {
                                    //                     actionButtons = `
                                    // <div class="btn-group">
                                    //     <a class="action-btn edit-row-btn" data-row="${i}">
                                    //         <img src="/assets/icon/images/approve1.png" class="approve-icon" />
                                    //     </a>
                                    // </div>`;
                          //  
                         //}
                        else
                        {
                            actionButtons = "";
                        }

                        return actionButtons;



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

   


                $('#UserAllocationContent input[type="search"]').on('input', function () {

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

               
                bindTableUsingTheadAudit('/DBConfiguration/BindGridviewAuditOracle',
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





    function Tablecss() {
        //$("body").removeClass("hid_o");
        //$("#Table_wrapper").removeAttr("style");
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
        //$("#grdTable").parent().addClass("table-responsive").css("left", "15px");
        $("#grdTableUserAllocation").parent().css({ "left": "1px", "overflow": "auto" });

        $("#grdTableUserAllocation").parent().parent().addClass("w-100 m-auto");
        //$("#grdTable_length").css("float", "left");
        $("#grdTableUserAllocation label select").css("width", "100px");
        //$("#grdTable_filter").css("float", "left");
        $("#grdTableUserAllocation_info").css("color", "black");
        $("#grdTableUserAllocation_wrapper").removeClass("form-inline");
        $("#grdTableUserAllocation_paginate ul li a").addClass("page-link");
        $("#grdTableUserAllocation_paginate ul li").removeClass("paginate_button").addClass("page-item");
        $("#grdTableUserAllocation_wrapper .row .dt-buttons").css("float", "right");

        if (!$("#grdTableUserAllocation_wrapper").find('#btnAddProd').length) {
            //$("#grdTable_wrapper").prepend('<input type="button" class="btn btn-primary w-auto float-right ml-1" id="btnAddProd" value="Add New Row" onclick="AddRowProductData();" />');
        }
    }

    bindData('/DBConfiguration/BindOracle',
        '#grdTableUserAllocation',
        '#grdTableUserAllocation_head',
        '#grdTableUserAllocation_body');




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

    function loadChildQueryGrid(qid, tableName) {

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

                                if (type !== 'display') return data;
                                // btn
                                // return `<button type="button"
                                // class="btn btn-success btn-sm view-child-text"
                                // data-id="${escapeHtml(row.QUERYMASTERID)}"
                                // data-type="QUERY"
                                // data-content="${encodeURIComponent(String(data))}">
                                // View
                                // </button>`;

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

                                //     return `<button type="button"
                                //     class="btn btn-danger btn-sm view-child-text"
                                //     data-id="${escapeHtml(row.QUERYMASTERID)}"
                                //     data-type="ERRORMESSAGE"
                                //     data-content="${encodeURIComponent(String(data))}">
                                //     View
                                // </button>`;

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

                // ACTION column - table-based rendering
                columns.push({
                    data: null,
                    name: 'ACTION',
                    orderable: false,
                    searchable: false,
                    defaultContent: '',
                    // render: function (data, type, row, meta) {
                    //     if (type !== 'display') return '';

                    //     var statusHtml = buildStatusActionHtml(row, meta.row);
                    //     var downloadHtml = buildDownloadActionHtml(row);

                    //     if (!statusHtml && !downloadHtml) return '';

                    //     return `<div class="action-cell-wrapper">${statusHtml}${downloadHtml}</div>`;
                    // }
                    render: function (data, type, row, meta) {

                        if (type !== 'display') return '';

                        var actionHtml = '';
                        const currentTable = typeof tableName !== "undefined" && tableName != null
                            ? String(tableName).trim().toLowerCase()
                            : "";
                        // User Allocation: Pending / Approved actions only
                        if (tableName === 'allocation') {

                            var statusHtml = buildStatusActionHtml(row, meta.row) || '';
                            var downloadHtml = buildDownloadActionHtml(row) || '';

                            if (!statusHtml && !downloadHtml) return '';

                            actionHtml = statusHtml + downloadHtml;

                        }

                        // Audit: Download action only
                        else if (tableName === 'audit') {

                            actionHtml = buildDownloadActionHtml(row);
                        }

                        if (!actionHtml) return '';

                        return `<div class="action-cell-wrapper">
                              ${actionHtml}
                          </div>`;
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

                // Pass tableName so event binding can be table-specific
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



function AddRowProductData() {
    window.location.href = "/DBManualConfiguration/IndexoracleManual";
}



function editRowProductData(i) {
    var table = $('#grdTableUserAllocation').DataTable();
    var rowData = table.row(i).data(); // Get data for the row index i

    var cellValue3 = rowData.Q_ID; // Q_ID
    var cellValue4 = rowData.FILEID; // FILEID
    var cellValue2 = rowData.STATUS; // STATUS

    /*  var hasFileId = cellValue4 !== null && cellValue4.trim() !== '';*/

    var hasFileId = cellValue4 != null && String(cellValue4).trim() !== '';

    function submitForm(action, params) {
        var form = $('<form action="' + action + '" method="POST"></form>');
        for (const [key, value] of Object.entries(params)) {
            form.append($('<input type="hidden" name="' + key + '" value="' + encodeURIComponent(value) + '">'));
        }
        $('body').append(form);
        form.submit();
    }

    // Main logic to determine action based on FILEID and STATUS
    if (hasFileId) {
        if (cellValue2 === "Rejected") {
            // If FILEID exists and status is "Rejected", redirect to UploadOracle view
            submitForm('/DBConfiguration/UploadOracle', {
                query2: cellValue2,
                queryId: cellValue3,
                FILEID: cellValue4
            });
        } else if (cellValue2 === "Pending") {
            // If FILEID exists and status is "Approved", submit to IndexOracle method
            submitForm('/DBManualConfiguration/IndexoracleManual', {
                query2: cellValue2,
                queryId: cellValue3,
                FILEID: cellValue4
            });
        }
    } else {
        // If FILEID is null, submit to IndexOracle method (default case)
        submitForm('/DBManualConfiguration/IndexoracleManual', {
            query2: cellValue2,
            queryId: cellValue3
        });
    }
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

    const downloadUrl = `/DBConfiguration/DownloadFileOracle_ForSpool?fileId=${g_id}`;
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

            var table = $('#grdTableUserAllocation').DataTable();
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








function Errormsg(jqXHR, exception) {

    $("#Loader").hide();

    let titleText = "";

    if (jqXHR.responseText) {
        var dom_nodes = $($.parseHTML(jqXHR.responseText));
        titleText = dom_nodes.filter("title").text();
    }

    var msg = "";

    switch (jqXHR.status) {
        case 0:
            msg = "Network connection failed.";
            break;

        case 404:
            msg = "Requested page not found.";
            break;

        case 500:
            msg = "Internal Server Error.";
            break;

        default:

            if (exception === "parsererror")
                msg = "Invalid JSON received from server.";

            else if (exception === "timeout")
                msg = "Request timed out.";

            else if (exception === "abort")
                msg = "Request aborted.";

            else
                msg = jqXHR.responseText || "Unknown error.";
    }

    Swal.fire({
        icon: "error",
        title: "Error",
        html: "<b>" + msg + "</b><br>" + titleText
    });

}