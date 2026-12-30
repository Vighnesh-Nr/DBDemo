
$(document).ready(function () {
    $("#SID").closest(".form-group").hide();

    $("#app_database_id").change(function () {
        var selectedText = $("#app_database_id option:selected").text().toLowerCase();

        if (selectedText.includes("oracle")) {
            $("#SID").closest(".form-group").slideDown(300);
        } else {
            $("#SID").closest(".form-group").slideUp(300);

            $("#SID").val('');
        }
    });


    $(document).on("click", ".btnEditProd", function () {
        editRowProductData($(this).data("id"));
    });

    $(document).on("click", ".btnUpdateProd", function () {
        updateProdData($(this).data("id"));
    });

    $(document).on("click", ".btnCancelProd", function () {
        removeProdData($(this).data("id"));
    });



    $(document).on("click", ".btnTestConnection", function (e) {
        e.preventDefault();

        var masterId = $(this).data("id");
        testConnection(masterId);
    });

    $(document).on("click", "#btnClose, .btnCloseBulkModal", function () {
        $("#bulkUploadModal").modal("hide");
    });


    $(document).on("click", ".btnCloseModal", function () {
        $(this).closest(".modal").modal("hide");
    });

});



var bindGridUrl = $("#BindGridUrl").val();
var bindGridOracleUrl = $("#BindGridOracleUrl").val();
var indexUrl = $("#IndexUrl").val();
var dbType = $("#DbType").val();




var t0;
var columnsdetails = [];
var errorflag = false;
var count = 1;




function fetchTableData(url, bindFunction) {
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
                    text: response.message || "Redirecting to login...",
                    confirmButtonText: 'OK'
                }).then(() => {
                    window.location.href = "/Login/Logout";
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
                        ' <input type="hidden" id="hdn' + $.trim(item[0]) +
                        '" name="hdn' + $.trim(item[0]) +
                        '" value="' + $.trim(item[1]) + '"></th>';

                    columnsdetails.push({
                        data: $.trim(item[0]),
                        name: $.trim(item[0]),
                        title: $.trim(item[0]),
                        value: $.trim(item[1])
                    });
                });
                thHTML += '<th>Action</th>';
                thHTML += '<th>Test Connection</th>';
                thHTML += '</tr>';

                columnsdetails.push({
                    data: "Action",
                    name: "Action",
                    title: "Action",
                    value: "String"
                });



                columnsdetails.push({
                    data: "Test",
                    name: "Test",
                    title: "Test Connection"
                });
            }
            $('#grdTable_head').append(thHTML);
            $('#grdTable_head tr').each(function () {
                if (!$.trim($(this).text())) $(this).remove();
            });
            document.getElementById('tow').style.display = "block";
        },
        error: function (jqXHR, exception) {
            $("#Loader").hide();
            Errormsg(jqXHR, exception);
        },
        complete: function () {
            bindFunction(columnsdetails);
            $("#Loader").hide();
        }
    });
}


// var dbType = '@ViewBag.DbType';

var dbType = window.dbType || "";

// fetchTableData('@Url.Action("BindGrid", "DataImport")', BindTableUsingTheadPostgrey);

fetchTableData(bindGridUrl, BindTableUsingTheadPostgrey);



function resetForm() {
    $(".form-control").val("").removeClass("error");
    $("#RoleName, #reportingManager, #status").val("");
}


$('#btnClose').on('click', function () {
    $('#addDatabaseModal').modal('hide');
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
        // ✅ FORCE redirect for ANY error
        window.location.href = '/Login/Logout';
    });
}



function Tablecsschanges() {
    $("#Table_wrapper").removeAttr("style");
    $("#grdTable").parent().addClass("table-responsive").css("left", "15px");
    $("#grdTable").parent().parent().addClass("w-100");
    $("#grdTable_length label select").css("width", "100px");
    $("#grdTable_info").css("color", "black");
    $("#grdTable_wrapper").removeClass("form-inline");
    $("#grdTable_paginate ul li a").addClass("page-link");
    $("#grdTable_paginate ul li").removeClass("paginate_button").addClass("page-item");
    $("#grdTable_wrapper .row .dt-buttons").css("float", "right");
    $("body").css("color", "black");
    $("label").css("color", "black");

    $("#grdTable thead th").css({
        "text-align": "center",
        "vertical-align": "middle"
    });

    // Center all cell values
    $("#grdTable tbody td").css({
        "text-align": "center",
        "vertical-align": "middle"
    });
}


function BindTableUsingTheadPostgrey(columnsdetails) {
    $("#Loader").show();

    var table = $('#grdTable').DataTable({
        "destory": true,
        "pagingType": 'full_numbers',
        "oLanguage": {
            oPaginate: {
                sNext: '<img src="/assets/icon/images/icons8-forward-14.png" alt="next" />',
                sPrevious: '<img src="/assets/icon/images/icons8-back-14.png" alt="prev"/>',
                sFirst: '<img src="/assets/icon/images/icons8-double-left-14.png" alt="first"/>',
                sLast: '<img src="/assets/icon/images/icons8-double-right-14.png" alt="last" />'
            },
            "search": "",
            "searchPlaceholder": "Search..."
        },
        "ordering": true,
        "order": [[0, "desc"]], // Order by EmployeeId descending
        "dom": "<'row'<'col-sm-3 m-auto'l><'col-sm-6 m-auto'f><'col-sm-3 m-auto'B>><'row'<'col-sm-12 m-aut'tr>><'row'<'col-sm-5'i><'col-sm-7'p>>",
        buttons: [
            {
                extend: 'excel',
                text: 'Export',
                className: 'btn btn-primary w-auto ml-1',
                exportOptions: {
                    columns: ':visible:not(:last-child)',
                    rows: ':visible'
                }
            },
            {
                text: 'Add DataBase',
                className: 'btn btn-primary w-auto ml-1',
                action: function (e, dt, node, config) {
                    // AddRowProductData();

                    openAddModal();  // call your modal-opening function for Add mode

                }
            },
            {
                text: 'Bulk Upload Excel',
                className: 'btn btn-primary w-auto ml-1',
                action: function () {
                    openBulkUploadModal();
                }
            }
        ],
        "columns": columnsdetails,
        "columnDefs": [
            { width: '20%', targets: 0 },
            { "searchable": false, "orderable": false, targets: [-1] },
            { "searchable": true, "orderable": true, targets: "_all" },
            // { "className": "text-center", targets: "_all" },
            {
                targets: "_all",
                className: "text-center align-middle"
            },

            {
                "render": function (data, type, full, meta) {
                    var i = meta.row;
                    return '<a id="btnEditProd_' + i + '" class="btnEditProd" data-id="' + i + '">' +
                        '<img src="/assets/icon/images/Editicon.png" alt="Edit" class="edit-icon" />' +
                        '</a>' +
                        '<div class="btn-group">' +
                        '<a id="btnUpdateProd_' + i + '" class="btnUpdateProd d-none" data-id="' + i + '">' +
                        '<img src="/assets/icon/images/approve1.png" alt="Approve" class="action-icon" />' +
                        '</a>' +
                        '<a id="btnCancelProd_' + i + '" class="btnCancelProd d-none" data-id="' + i + '">' +
                        '<img src="/assets/icon/images/reject1.png" alt="Reject" class="action-icon" />' +
                        '</a>' +
                        '</div>';



                },
                "data": null,
                "defaultContent": "",
                "targets": [7]
            },
            {
                "render": function (data, type, full, meta) {

                    return '<button type="button" class="btn btn-success btn-sm btnTestConnection" data-id="' + full.MASTERID + '">Test</button>';
                },
                "data": null,
                "defaultContent": "",
                "targets": [8]
            }
            // {
            //     "render": function (data, type, full, meta) {
            //         var i = meta.col;
            //         var disabled = (columnsdetails[i].IsIdentity == 1 || columnsdetails[i].IsPrimaryKey == 1) ? "disabled" : "";
            //         var nullable = columnsdetails[i].Is_Nullable == "NO" ? "verboten" : "permissive";

            //         var j = meta.row;
            //         var value = full[Object.keys(full)[i]];   // get value
            //         value = (value === null || value === undefined) ? "" : value;  // prevent null issues

            //         if (value.toString().length >= 30) {
            //             return '<label id="label' + Object.keys(full)[i] + '_' + j + '">' + value + '</label> ' +
            //                 '<textarea class="form-control ' + nullable + '" id="txt' + Object.keys(full)[i] + '_' + j + '" ' +
            //                 'style="display:none;" ' + disabled + '>' + value + '</textarea>';
            //         } else {
            //             return '<label id="label' + Object.keys(full)[i] + '_' + j + '">' + value + '</label> ' +
            //                 '<input type="text" class="form-control ' + nullable + '" id="txt' + Object.keys(full)[i] + '_' + j + '" ' +
            //                 'value="' + value + '" style="display:none;" ' + disabled + '/>';
            //         }
            //     },
            //     "targets": 'nosort'



            // }
        ],
        // Apply alternate row colors for better table readability
        createdRow: function (row, data, dataIndex) {

            // Even rows (0,2,4...) - White
            if (dataIndex % 2 === 0) {
                $('td', row).css('background-color', '#ffffff');
            }
            // Odd rows (1,3,5...) - Light Blue
            else {
                $('td', row).css('background-color', '#efe5e9');
            }
        },
        "processing": true,
        "serverSide": true,
        "ajax": {
            // "url": '@Url.Action("BindGridOracle", "DataImport")',
            "url": bindGridOracleUrl,
            "type": "POST",
            "dataType": "JSON",
            "dataSrc": function (json) {
                // Settings.
                // let jObj = json.data;

                $('#grdTable_body').empty();

                return json.data;
            },
            "error": function (jqXHR, exception) {
                Errormsg(jqXHR, exception);
                console.error("Server response:", jqXHR.responseText);
            },
            "complete": function (data) {
                Tablecsschanges();
                $("#Loader").hide();
            }
        },
        "lengthMenu": [[25, 50, 100, 500], ['25', '50', '100', "500"]],
        "initComplete": function () {
            console.log("Table loaded in " + (performance.now() - t0).toFixed(2) + " milliseconds.");
            var y = $("#grdTable").find("[id^='txt']");
            for (var j = 0; j < y.length; j++) {
                $(y[j]).hide();
            }



            // Limit the search input length
            $('#grdTable_filter input[type="search"]').on('input', function () {
                var input = $(this);
                var value = input.val();

                // Check for special characters using a regular expression
                var isValid = /^[a-zA-Z0-9 ]*$/.test(value); // Allows only alphanumeric characters and spaces

                if (!isValid) {
                    alert("Special characters are not allowed.");

                    // Clear the input field after the alert
                    input.val('');
                }
                if (input.val().length > 20) {
                    input.val(input.val().substring(0, 10));
                    alert("Search value cannot exceed 10 characters.");
                }
            });
        }
    });

    $(".newrow").attr("ID", "btnAddProd");
}

function openAddModal() {
    loadDatabases('#app_database_id');

    $('#app_database_id').prop('disabled', false);

    // $('#SID').val('');
    // $('#SID').closest('.form-group').hide();


    $('#DatabaseForm')[0].reset();
    $('#MasterId').val('');
    $('#submitButton').text('Submit').data('mode', 'add');
    $('#addDatabaseModalLabel').text('Add Database');
    $('#addDatabaseModal').modal('show');
}



function editRowProductData(i) {

    var table = $('#grdTable').DataTable();
    var data = table.row(i).data();

    $('#app_database_id').prop('disabled', true);

    openEditModal(data);
}

function openEditModal(data) {

    $('#DatabaseForm')[0].reset();

    function safe(val) {
        return val == null ? '' : val;
    }

    $('#MasterId').val(safe(data.MASTERID));

    $('#Name').val(safe(data.DATABASENAME));

    $('#IPAddressId').val(safe(data.IP));

    $('#port').val(safe(data.PORT));

    var status = safe(data.STATUS).toLowerCase();

    $('#status').val(status === "active" ? "1" : "0");


    $('#app_database_id').empty();

    $('#app_database_id').append(
        '<option selected>' + safe(data.DBLANGUAGE) + '</option>'
    );

    $('#app_database_id').prop('disabled', true);

    // SID
    if (safe(data.DBLANGUAGE).toUpperCase() === "ORACLE") {

        $('#SID').closest('.form-group').show();
        $('#SID').val(safe(data.SID));

    }
    else {

        $('#SID').val('');
        $('#SID').closest('.form-group').hide();

    }



    $('#submitButton')
        .text('Update')
        .data('mode', 'edit');

    $('#addDatabaseModalLabel').text('Update Database');

    $('#addDatabaseModal').modal('show');
}


$("#DatabaseForm").submit(function (e) {
    e.preventDefault();

    const isEdit = $('#submitButton').data('mode') === 'edit';
    const url = isEdit ? '/DataImport/UpdateDataMaster' : '/DataImport/saveDataMaster';

    const DatabaseData = {
        MasterId: $('#MasterId').val(),
        DBLanguage: $('#app_database_id').val(),
        IPAddressId: $('#IPAddressId').val(),
        DatabaseName: $('#Name').val(),
        SID: $('#SID').val(),
        Port: $('#port').val(),
        Status: $('#status').val()
    };

    // Validation (keep your same logic here)
    if (!DatabaseData.IPAddressId || !DatabaseData.DatabaseName || !DatabaseData.Port) {
        Swal.fire({ icon: 'warning', title: 'Missing Fields', text: 'Please fill all required fields.' });
        return;
    }


    if (!DatabaseData.status === "") {
        Swal.fire({
            icon: 'warning',
            title: 'Missing Status',
            text: 'Please select a status.'
        });
        return;
    }

    if (!DatabaseData.IPAddressId || !DatabaseData.DatabaseName || !DatabaseData.Port) {
        Swal.fire({
            icon: 'warning',
            title: 'Missing Fields',
            text: 'Please fill out all required fields.'
        });
        return;
    }

    const port = DatabaseData.Port;
    if (!port || isNaN(port) || port <= 0 || !Number.isInteger(parseFloat(port))) {
        Swal.fire({
            icon: 'error',
            title: 'Invalid Port',
            text: 'Please enter a valid integer for the port.'
        });
        return;
    }


    var sidFilled = DatabaseData.SID && DatabaseData.SID.length > 0;


    var selectedDatabase = $('#app_database_id option:selected').text().toLowerCase();



    if (selectedDatabase.includes("oracle")) {
        if (!sidFilled) {
            Swal.fire({
                icon: "warning",
                title: "Missing SID or Service Name",
                text: "For Oracle, please enter either SID or Service Name (exactly one)."
            });
            return;
        }
    }

    if (selectedDatabase.includes("MSSQL") || selectedDatabase.includes("PostgreSQL") || selectedDatabase.includes("MySQL") || selectedDatabase.includes("MongoDB")) {
        if (DatabaseData.SID || DatabaseData.ServiceName) {
            Swal.fire({
                icon: 'warning',
                title: 'Invalid Fields',
                text: 'For PostgreSQL , MySQL, MSSQL or  MongoDB SID should not be entered.'
            });
            return;
        }
    }

    $.ajax({
        url: url,
        type: 'POST',
        data: DatabaseData,
        success: function (res) {
            if (res.success || res.status === 'Success') {
                Swal.fire({
                    icon: 'success',
                    title: isEdit ? 'Updated' : 'Saved',
                    text: isEdit ? 'Data updated successfully.' : 'Data saved successfully.'
                }).then(() => {
                    $('#addDatabaseModal').modal('hide');
                    $('#DatabaseForm')[0].reset();

                    $('#grdTable').DataTable().ajax.reload();
                });
            } else {
                Swal.fire({ icon: 'error', title: 'Failed', text: res.message || 'An error occurred.' });
            }
        },
        error: function (err) {
            console.error(err);
            Swal.fire({ icon: 'error', title: 'Error', text: 'Something went wrong.' });
        }
    });
});


$(document).ready(function () {
    $("#closeModalButton").on("click", function () {
        resetForm();
        $('#DatabaseFormModal').modal('hide');
    });
});

function resetForm() {


    $('#DatabaseForm')[0].reset();
    var form = document.getElementById('DatabaseForm');
    if (form) {
        form.reset();
    }

    // Reset validation messages
    $(".text-danger").text(""); // Clear validation error messages

    // Remove error classes from form fields
    $(".form-control").removeClass('has-error');
    $(".form-group").removeClass('has-error');
}




function openBulkUploadModal() {

    resetExcelFile();

    loadDatabases('#ddlDBLanguage');


    $('#uploadSection').hide();

    $('#ddlDBLanguage').val("");

    $('#bulkUploadModal').modal('show');
}

function loadDatabases(dropdownId) {

    $.ajax({
        url: '/DataImport/GetDatabases',
        type: 'GET',
        dataType: 'json',
        success: function (result) {

            var ddl = $(dropdownId);

            ddl.empty();

            ddl.append('<option value="">-- Select Database Language --</option>');

            $.each(result, function (i, item) {

                ddl.append(
                    '<option value="' + item.Id + '">' +
                    item.DatabaseName +
                    '</option>'
                );

            });


            if (typeof callback === "function") {
                callback();
            }

        },
        error: function (xhr) {
            console.log(xhr.responseText);
        }
    });
}


$(document).ready(function () {

    // loadDatabases();

    $('#ddlDBLanguage').change(function () {

        if ($(this).val() == "") {

            $('#uploadSection').hide();

            $('#excelFile').val('');

        }
        else {

            $('#uploadSection').show();

        }

    });

    $('#btnUploadExcel').on('click', function () {

        var fileInput = $('#excelFile')[0];

        if (!fileInput || fileInput.files.length === 0) {
            Swal.fire({
                icon: 'warning',
                title: '',
                text: 'Please select an Excel file.'
            });
            return;
        }


        var databaseId = $('#ddlDBLanguage').val();

        if (databaseId == "") {
            Swal.fire({
                icon: 'warning',
                text: 'Please select a DBLanguage.'
            });
            return;
        }

        var formData = new FormData();
        // formData.append("DatabaseId", databaseId);

        formData.append("DatabaseId", $('#ddlDBLanguage').val());
        formData.append("DBLanguage", $('#ddlDBLanguage option:selected').text());
        formData.append("file", fileInput.files[0]);


        // var formData = new FormData();
        // formData.append("file", fileInput.files[0]);

        $.ajax({
            url: '/DataImport/BulkUploadExcel',
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,

            success: function (response) {

                if (response.success) {

                    Swal.fire({
                        icon: 'success',
                        title: 'Success',
                        text: response.message
                    }).then(() => {
                        resetExcelFile();
                        $('#bulkUploadModal').modal('hide');
                        // window.location.href = '@Url.Action("Index", "DataImport")';
                        window.location.href = indexUrl;
                        if ($.fn.DataTable.isDataTable('#grdTableAudit')) {
                            $('#grdTableAudit').DataTable().ajax.reload(null, false);
                        }
                    });

                } else {

                    // rollback / validation / DB error case
                    resetExcelFile();

                    Swal.fire({
                        icon: 'error',
                        title: 'Error',
                        text: response.message
                    }).then(() => {
                        $('#bulkUploadModal').modal('hide');
                        // window.location.href = '@Url.Action("Index", "DataImport")';
                        window.location.href = indexUrl;

                    });
                }
            },

            error: function () {

                resetExcelFile();

                Swal.fire({
                    icon: 'error',
                    title: 'Upload Failed',
                    text: 'Something went wrong'
                }).then(() => {
                    $('#bulkUploadModal').modal('hide');
                    // window.location.href = '@Url.Action("Index", "DataImport")';
                    window.location.href = indexUrl;
                });
            }
        });

    });

});


function resetExcelFile() {

    var $oldInput = $('#excelFile');

    $oldInput.val('');

    var $newInput = $oldInput.clone(false);
    $oldInput.replaceWith($newInput);

    $('#ddlDBLanguage').val('');

    $('#uploadSection').hide();
}


function DataTabledestroy() {
    if ($.fn.DataTable.isDataTable("#grdTable")) {
        $('#grdTable').DataTable().clear().destroy();
    }
}


function testConnection(masterId) {

    $.ajax({
        url: '/DataImport/CheckConnection',
        type: 'POST',
        data: { masterId: masterId },

        beforeSend: function () {
            $("#Loader").show();
        },

        success: function (res) {

            $("#Loader").hide();


            switch (res.status) {

                case "Success":
                    Swal.fire({
                        icon: res.status === "Success" ? "success" : "error",
                        title: res.status,
                        text: res.message,
                        confirmButtonText: "OK",
                        allowOutsideClick: false,
                        allowEscapeKey: false
                    });
                    break;

                case "Failure":
                    Swal.fire({
                        icon: 'error',
                        title: 'Connection Failed',
                        text: res.message
                    });
                    break;

                case "Warning":
                    Swal.fire({
                        icon: 'warning',
                        title: 'Warning',
                        text: res.message
                    });
                    break;

                case "Info":
                    Swal.fire({
                        icon: 'info',
                        title: 'Information',
                        text: res.message
                    });
                    break;

                default:
                    Swal.fire({
                        icon: 'question',
                        title: 'Unknown',
                        text: res.message || 'Unknown response from server.'
                    });
                    break;
            }
        },

        error: function (xhr) {


            $("#Loader").hide();
            Swal.fire({
                icon: 'error',
                title: 'Server Error',
                text: xhr.responseText || 'An unexpected error occurred.'
            });

        }
    });

}

