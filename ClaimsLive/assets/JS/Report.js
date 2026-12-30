
$(document).ready(function () {

    var bindUrl = $("#bindUrl").val();
    var bindGridUrl = $("#bindGridUrl").val();
    var bindDBUrl = $("#bindDBUrl").val();
    var bindGridDBUrl = $("#bindGridDBUrl").val();


    $('#btnSearch').on('click', function (e) {
        e.preventDefault(); // good practice

        var fromDate = $('#txtFromDate').val();
        var toDate = $('#txtToDate').val();

        // ? No dates selected
        if (!fromDate && !toDate) {
            Swal.fire({
                icon: 'warning',
                title: 'Missing Dates',
                text: 'Please select From Date and To Date',
                confirmButtonText: 'OK'
            }).then(() => {
                $('#txtFromDate').val('');
                $('#txtToDate').val('');
            });
            return;
        }

        // ? Only From Date selected
        if (fromDate && !toDate) {
            Swal.fire({
                icon: 'warning',
                title: 'Missing To Date',
                text: 'Please select To Date',
                confirmButtonText: 'OK'
            }).then(() => {
                $('#txtToDate').val('');
            });
            return;
        }

        // ? Only To Date selected
        if (!fromDate && toDate) {
            Swal.fire({
                icon: 'warning',
                title: 'Missing From Date',
                text: 'Please select From Date',
                confirmButtonText: 'OK'
            }).then(() => {
                $('#txtFromDate').val('');
            });
            return;
        }

        // ? Invalid range
        if (new Date(fromDate) > new Date(toDate)) {
            Swal.fire({
                icon: 'error',
                title: 'Invalid Date Range',
                text: 'From Date cannot be greater than To Date',
                confirmButtonText: 'OK'
            }).then(() => {
                $('#txtFromDate').val('');
                $('#txtToDate').val('');
            });
            return;
        }


        bindData(
            bindUrl,
            '#grdTableDatabaselanguage',
            '#grdTableDatabaselanguage_head',
            '#grdTableDatabaselanguage_body'
        );





    });




    function Bind() {
        var fromDate = $('#txtFromDate').val();
        var toDate = $('#txtToDate').val();
        $.ajax({
            type: "GET",
            url: '@Url.Action("Bind", "Report")',
            data: {
                fromDate: $('#txtFromDate').val(),
                toDate: $('#txtToDate').val()
            },
            contentType: "application/json;charset=utf-8",
            dataType: 'json',
            success: function (response) {

                if (response.status === "SessionExpired") {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Session Expired',
                        text: 'Your session has expired. Redirecting...',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        window.location.href = '/Login/ErrorMissingClaims';
                    });
                    return;
                }

                columnsdetails = [];
                var thHTML = '';
                const obj = JSON.parse(response);

                if (obj.length > 0) {
                    thHTML += '<tr>';
                    $.each(obj, function (i, item) {
                        thHTML += '<th class="nosort">' + $.trim(item[0]) +
                            '<input type="hidden" id="hdn' + $.trim(item[0]) +
                            '" value="' + $.trim(item[1]) + '"></th>';

                        columnsdetails.push({
                            data: $.trim(item[0]),
                            name: $.trim(item[0]),
                            title: $.trim(item[0]),
                            value: $.trim(item[1])
                        });
                    });
                }

                $('#grdTable_head').empty().append(thHTML);
                document.getElementById('tow').style.display = "block";

                BindTableUsingThead(columnsdetails);

            },
            error: function (jqXHR, exception) {
                Errormsg(jqXHR, exception);
            }

        });
    }







    function updateHeading() {

        var from = $('#txtFromDate').val();
        var to = $('#txtToDate').val();

        var tabName = "Database Language";
        if (from && to) {
            $('#lblDateContext').text(tabName + " - Details (" + from + " to " + to + ")");
            $('#lblLanguageTotals').text(
                "Database Wise  - Details  (" + from + " to " + to + ")"
            );
        } else {
            $('#lblDateContext').text(tabName + " - Details (Today)");

            $('#lblLanguageTotals').text(
                "Database Wise  - Totals (Today)"
            );
        }
    }

    //If All Time tab is active, hide date filters:

    $('#DatabasewsieTab').click(function () {
        $('#txtFromDate, #txtToDate').prop('disabled', true);
    });

    $('#DatabaselanguageTab').click(function () {
        $('#txtFromDate, #txtToDate').prop('disabled', false);
    });





    var today = new Date().toISOString().split('T')[0];
    //future dates NOT selectable
    $('#txtFromDate').attr('max', today);
    $('#txtToDate').attr('max', today);





    // ===========================
    // DEFAULT LOAD
    // ===========================
    $('#DatabaselanguageContent').show();
    $('#DatabasewsieTContent').hide();

    bindData(
        bindUrl,
        '#grdTableDatabaselanguage',
        '#grdTableDatabaselanguage_head',
        '#grdTableDatabaselanguage_body'
    );

    // ===========================
    // TAB CLICK – DATABASE LANGUAGE
    // ===========================
    $('#DatabaselanguageTab').on('click', function () {

        toggleTabContent(
            '#DatabaselanguageContent',
            '#DatabasewsieTContent',
            '#DatabaselanguageTab',
            '#DatabasewsieTab'
        );

        $(this).css({ "background-color": "#A70925", "color": "white" });
        $('#DatabasewsieTab').css({ "background-color": "#FCECEF", "color": "#8E1730" });

        bindData(
            bindUrl,
            '#grdTableDatabaselanguage',
            '#grdTableDatabaselanguage_head',
            '#grdTableDatabaselanguage_body'
        );
    });

    // ===========================
    // TAB CLICK – DATABASE WISE
    // ===========================
    $('#DatabasewsieTab').on('click', function () {

        toggleTabContent(
            '#DatabasewsieTContent',
            '#DatabaselanguageContent',
            '#DatabasewsieTab',
            '#DatabaselanguageTab'
        );

        $(this).css({ "background-color": "#A70925", "color": "white" });
        $('#DatabaselanguageTab').css({ "background-color": "#FCECEF", "color": "#8E1730" });

        bindDataAudit(
            bindDBUrl ,
            '#grdTableDatabasewsieT',
            '#grdTableDatabasewsieT_head',
            '#grdTableDatabasewsieT_body'
        );
    });

    // ===========================
    // TAB TOGGLE FUNCTION
    // ===========================
    function toggleTabContent(showContent, hideContent, activeTab, inactiveTab) {

        $(showContent).addClass('active show').show();
        $(hideContent).removeClass('active show').hide();

        $(activeTab).addClass('active');
        $(inactiveTab).removeClass('active');
    }












    var fromDate = $('#txtFromDate').val();
    var toDate = $('#txtToDate').val();


    // Function to bind data to a specified table
    function bindData(url, tableId, theadId, tbodyId) {
        $(theadId).empty();
        $(tbodyId).empty();
        $(tableId).empty();

        $.ajax({
            type: "GET",
            url: url,
            data: {
                fromDate: $('#txtFromDate').val(),
                toDate: $('#txtToDate').val()
            },
            contentType: "application/json;charset=utf-8",
            dataType: 'json',
            success: function (response) {
                if (response.status === "SessionExpired") {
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
                const obj = JSON.parse(response);

                if (obj.length > 0) {
                    thHTML += '<tr>';
                    $.each(obj, function (i, item) {
                        thHTML += '<th class="nosort">' + $.trim(item[0]) + ' <input type="hidden" id="hdn' + $.trim(item[0]) + '" name="hdn' + $.trim(item[0]) + '" value="' + $.trim(item[1]) + '"></th>';
                        columns.push({
                            data: $.trim(item[0]),
                            name: $.trim(item[0]),
                            title: $.trim(item[0]),
                            value: $.trim(item[1])
                        });
                    });


                }

                $(theadId).append(thHTML);
                $(theadId + ' tr').each(function () {
                    if (!$.trim($(this).text())) $(this).remove();
                });

                document.getElementById('tow').style.display = "block";

                bindTableUsingThead(bindGridUrl, columns, tableId, tbodyId);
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

        var table = $(tableId).DataTable({
            "destroy": true,
            paging: false,          // ? remove pagination
            searching: false,       // ? remove search box
            info: false,            // ? remove "Showing X entries"
            lengthChange: true,    // ? remove page length dropdown

            /*    dom: "Brt",               // ? render ONLY table*/

            "ordering": true,
            order: [[0, 'desc'], [6, 'desc']],

            //buttons: [
            //    {
            //        text: 'Export All',
            //        className: 'btn btn-primary  w-auto ml-1',
            //        action: function () {
            //            exportBothTables();
            //        }
            //    }
            //],


            columns: columns,
            columnDefs: [

                { searchable: false, orderable: false, targets: [-1] },

                { searchable: true, orderable: false, targets: "_all" },
                { className: "text-center", targets: "_all" },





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
                $(row).find('td').each(function () {
                    if (!$(this).is(':last-child')) {
                        $(this).attr('data-toggle', 'modal').attr('data-target', '#dataModal').attr('data-query', data_use.Query);
                    }
                });
            },
            processing: false,
            serverSide: true,
            ajax: {
                url: url,
                type: "POST",
                dataType: "JSON",
                data: function (d) {
                    d.fromDate = $('#txtFromDate').val();
                    d.toDate = $('#txtToDate').val();

                    console.log("Sending From:", d.fromDate);
                    console.log("Sending To:", d.toDate);
                },
                dataSrc: function (json) {
                    /* ? SAFE TOTALS GRID */
                    if (json.totals && Array.isArray(json.totals) && json.totals.length > 0) {
                        var totalsData = json.totals;

                        if ($.fn.DataTable.isDataTable('#grdTotals')) {
                            $('#grdTotals').DataTable().clear().destroy();
                        }

                        var columns = [];
                        var headerHTML = '<tr>';

                        Object.keys(totalsData[0]).forEach(function (key) {
                            headerHTML += '<th>' + key + '</th>';
                            columns.push({ data: key, title: key });
                        });

                        headerHTML += '</tr>';

                        $('#grdTotals thead').html(headerHTML);

                        $('#grdTotals').DataTable({
                            data: totalsData,
                            columns: columns,
                            paging: false,
                            searching: false,
                            info: false,
                            ordering: false,
                            dom: 'rt',

                            initComplete: function () {
                                applyTableCss('#grdTotals');
                            }
                        });

                        $('#grdTotals').show();   // ? SHOW ONLY WHEN DATA EXISTS
                    }
                    else {
                        /* ? HIDE GRID IF NO TOTALS */
                        if ($.fn.DataTable.isDataTable('#grdTotals')) {
                            $('#grdTotals').DataTable().clear().destroy();
                        }

                        $('#grdTotals thead').empty();
                        $('#grdTotals tbody').empty();
                        $('#grdTotals').hide();
                    }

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
            lengthMenu: [[25, 50, 100, 500], ['25', '50', '100', '500']],
            responsive: false,
            autoWidth: false,
            initComplete: function () {
                let y = $(tableId).find("[id^='td']");
                for (let j = 0; j < y.length; j++) {
                    $(y[j]).hide();
                    $(y[j]).find(".form-control").hide();
                }
                $(tableId + '_filter input[type="search"]').attr(
                    'placeholder',
                    '?? Q_ID or TicketID'
                );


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

                if (response.status === "SessionExpired") {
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
                const obj = JSON.parse(response);

                if (obj.length > 0) {
                    thHTML += '<tr>';
                    $.each(obj, function (i, item) {
                        thHTML += '<th class="nosort">' + $.trim(item[0]) + ' <input type="hidden" id="hdn' + $.trim(item[0]) + '" name="hdn' + $.trim(item[0]) + '" value="' + $.trim(item[1]) + '"></th>';
                        columns.push({
                            data: $.trim(item[0]),
                            name: $.trim(item[0]),
                            title: $.trim(item[0]),
                            value: $.trim(item[1])
                        });
                    });

                }

                $(theadId).append(thHTML);
                $(theadId + ' tr').each(function () {
                    if (!$.trim($(this).text())) $(this).remove();
                });

                document.getElementById('tow').style.display = "block";

                bindTableUsingTheadAudit(bindGridDBUrl, columns, tableId, tbodyId);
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
    function bindTableUsingTheadAudit(url, columns, tableId, tbodyId) {
        $("#Loader").show();

        if ($.fn.DataTable.isDataTable(tableId)) {
            $(tableId).DataTable().destroy();
            $(tbodyId).empty();
        }
        var table = $(tableId).DataTable({
            "destroy": true,
            paging: false,          // ? remove pagination
            searching: false,       // ? remove search box
            info: false,            // ? remove "Showing X entries"
            lengthChange: true,    // ? remove page length dropdown

            /*             dom: "Brt",               // ? render ONLY table*/

            "ordering": true,
            order: [[0, 'desc'], [6, 'desc']],
            //buttons: [
            //    {
            //        text: 'Export All',
            //        className: 'btn btn-primary  w-auto ml-1',
            //        action: function () {
            //            exportBothTables();
            //        }
            //    }
            //],

            columns: columns,
            columnDefs: [


                { searchable: false, orderable: false, targets: [-1] },
                { searchable: true, orderable: false, targets: "_all" },
                { className: "text-center", targets: "_all" },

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
                    /* ? SAFE TOTALS GRID */
                    if (json.totals && Array.isArray(json.totals) && json.totals.length > 0) {
                        var totalsData = json.totals;

                        if ($.fn.DataTable.isDataTable('#grdDatabaselanguageTotals')) {
                            $('#grdDatabaselanguageTotals').DataTable().clear().destroy();
                        }

                        var columns = [];
                        var headerHTML = '<tr>';

                        Object.keys(totalsData[0]).forEach(function (key) {
                            headerHTML += '<th>' + key + '</th>';
                            columns.push({ data: key, title: key });
                        });

                        headerHTML += '</tr>';

                        $('#grdDatabaselanguageTotals thead').html(headerHTML);

                        $('#grdDatabaselanguageTotals').DataTable({
                            data: totalsData,
                            columns: columns,
                            paging: false,
                            searching: false,
                            info: false,
                            ordering: false,
                            dom: 'rt',

                            initComplete: function () {
                                applyTableCss('#grdDatabaselanguageTotals');
                            }
                        });

                        $('#grdDatabaselanguageTotals').show();   // ? SHOW ONLY WHEN DATA EXISTS
                    }
                    else {
                        /* ? HIDE GRID IF NO TOTALS */
                        if ($.fn.DataTable.isDataTable('#grdDatabaselanguageTotals')) {
                            $('#grdDatabaselanguageTotals').DataTable().clear().destroy();
                        }

                        $('#grdDatabaselanguageTotals thead').empty();
                        $('#grdDatabaselanguageTotals tbody').empty();
                        $('#grdDatabaselanguageTotals').hide();
                    }

                    return json.data;
                },
                error: function (jqXHR, exception) {
                    $("#Loader").hide();
                    Errormsg(jqXHR, exception);
                },
                complete: function () {
                    TablecssgrdTableAudit();
                    $("#Loader").hide();
                }
            },
            lengthMenu: [[25, 50, 100, 500], ['25', '50', '100', '500']],
            responsive: false, // Disable auto-collapse for horizontal scrolling
            autoWidth: false, // Prevent auto-adjusting column widths

            initComplete: function () {
                let y = $(tableId).find("[id^='td']");
                for (let j = 0; j < y.length; j++) {
                    $(y[j]).hide();
                    $(y[j]).find(".form-control").hide();
                }
                $(tableId + '_filter input[type="search"]').attr(
                    'placeholder',
                    '?? Q_ID or TicketID'
                );


            },
            autoFill: true,
            bFilter: true
        });

        $(".newrow").attr("ID", "btnAddProd");
    }



    function TablecssgrdTableAudit() {

        $("#Table_wrapper").removeAttr("style");

        $("#grdTableDatabasewsieT").parent().css({
            "left": "1px",
            "overflow": "auto"
        });

        $("#grdTableDatabasewsieT").parent().parent().addClass("w-100 m-auto");

        $("#grdTableDatabasewsieT_length label select").css("width", "100px");

        $("#grdTableDatabasewsieT_info").css("color", "black");

        $("#grdTableDatabasewsieT_wrapper").removeClass("form-inline");

        $("#grdTableDatabasewsieT_paginate ul li a").addClass("page-link");

        $("#grdTableDatabasewsieT_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");

        $("#grdTableDatabasewsieT_wrapper .row .dt-buttons")
            .css("float", "right");
    }

    function TablecssgrdTableAudit() {

        $("#Table_wrapper").removeAttr("style");

        $("#grdTableDatabasewsieT").parent().css({
            "left": "1px",
            "overflow": "auto"
        });

        $("#grdTableDatabasewsieT").parent().parent().addClass("w-100 m-auto");

        $("#grdTableDatabasewsieT_length label select").css("width", "100px");

        $("#grdTableDatabasewsieT_info").css("color", "black");

        $("#grdTableDatabasewsieT_wrapper").removeClass("form-inline");

        $("#grdTableDatabasewsieT_paginate ul li a").addClass("page-link");

        $("#grdTableDatabasewsieT_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");

        $("#grdTableDatabasewsieT_wrapper .row .dt-buttons")
            .css("float", "right");
    }





    var columns = [];

    var t0;

    function Tablecss() {

        $("#Table_wrapper").removeAttr("style");

        $("#grdTableDatabaselanguage").parent().css({
            "left": "1px",
            "overflow": "auto"
        });

        $("#grdTableDatabaselanguage").parent().parent().addClass("w-100 m-auto");

        $("#grdTableDatabaselanguage_length label select").css("width", "100px");

        $("#grdTableDatabaselanguage_info").css("color", "black");

        $("#grdTableDatabaselanguage_wrapper").removeClass("form-inline");

        $("#grdTableDatabaselanguage_paginate ul li a").addClass("page-link");

        $("#grdTableDatabaselanguage_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");

        $("#grdTableDatabaselanguage_wrapper .row .dt-buttons")
            .css("float", "right");
    }


    function applyTableCss(tableId) {

        $(tableId).parent().css({
            "left": "1px",
            "overflow": "auto"
        });

        $(tableId).parent().parent().addClass("w-100 m-auto");

        $(tableId + "_wrapper").removeClass("form-inline");

        $(tableId + "_paginate ul li a").addClass("page-link");

        $(tableId + "_paginate ul li")
            .removeClass("paginate_button")
            .addClass("page-item");
    }


    $('#btnExport').click(function () {

        Swal.fire({
            title: "Preparing Excel...",
            allowOutsideClick: false,
            didOpen: () => Swal.showLoading()
        });

        setTimeout(function () {

            exportBothTables();   // direct export

            Swal.close();

        }, 500);

    });

    function exportBothTables() {

        var mainTableId, totalsTableId, fileName;

        // ?? Detect Active Tab
        if ($('#DatabaselanguageContent').is(':visible')) {

            mainTableId = '#grdTableDatabaselanguage';
            totalsTableId = '#grdTotals'; // or #grdDatabaselanguageTotals if renamed
            fileName = "Database Activity - Details (Today)_Report.xlsx";

        } else {

            mainTableId = '#grdTableDatabasewsieT';
            totalsTableId = '#grdDatabaselanguageTotals'; // change if different id
            fileName = "Database_ – Total Summary - all time_Report.xlsx";
        }

        var mainTable = $(mainTableId).DataTable();
        var mainData = mainTable.rows().data().toArray();

        var wb = XLSX.utils.book_new();

        // ?? MAIN SHEET
        var mainSheet = XLSX.utils.json_to_sheet(mainData);
        XLSX.utils.book_append_sheet(wb, mainSheet, "Data_1");

        // ?? TOTALS SHEET (if exists)
        if ($.fn.DataTable.isDataTable(totalsTableId)) {

            var totalsTable = $(totalsTableId).DataTable();
            var totalsData = totalsTable.rows().data().toArray();

            if (totalsData.length > 0) {
                var totalsSheet = XLSX.utils.json_to_sheet(totalsData);
                XLSX.utils.book_append_sheet(wb, totalsSheet, "Data_2");
            }
        }

        XLSX.writeFile(wb, fileName);
    }








});



function Errormsg(jqXHR, exception) {
    var dom_nodes = $($.parseHTML(jqXHR.responseText));


    try {
        var response = JSON.parse(jqXHR.responseText);
        if (response.status === "SessionExpired") {
            Swal.fire({
                icon: 'warning',
                title: 'Session Expired',
                text: response.message || 'Session expired. Please login again.',
                confirmButtonText: 'OK'
            }).then(() => {
                window.location.href = '/Login/Logout';
            });
            return;
        }
    } catch (e) { }


    var msg = '';

    if (jqXHR.status === 0) {
        msg = 'Not connected. Please verify your network.';
    } else if (jqXHR.status == 404) {
        msg = 'Requested page not found [404].';
    } else if (jqXHR.status == 500) {
        msg = 'Internal Server Error [500].';
    } else if (exception === 'parsererror') {
        msg = 'Requested JSON parse failed.';
    } else if (exception === 'timeout') {
        msg = 'Timeout error.';
    } else if (exception === 'abort') {
        msg = 'Ajax request aborted.';
    } else {
        msg = 'Uncaught Error: ' + jqXHR.responseText;
    }

    let pageTitle = dom_nodes.filter('title').text();
    if (pageTitle) {
        msg += "\n\nDetails: " + pageTitle;
    }

    Swal.fire({
        icon: 'error',
        title: 'Request Failed',
        html: msg.replace(/\n/g, '<br>'),
        confirmButtonText: 'OK'
    }).then(() => {
        // ? FORCE redirect for ANY error
        window.location.href = '/Login/Logout';
    });
}



