// ===============================
// employee master.js - Part 1
// Password Functions
// ===============================

$(document).ready(function () {

   
    // Save Button

    $(document).ready(function () {

        // ================= SAVE BUTTON =================
        $('#btnSaveEmployee').click(function (e) {

            e.preventDefault();

            var employeeId = $('#EmployeeID').val();
            var employeeCode = $('#txtEmployeeCode').val().trim();
            var employeeName = $('#txtEmployeeName').val().trim();
            var emailId = $('#txtEmailId').val().trim();
            var role = $('#ddlRole').val();
            var dbLanguage = $('#ddlDatabaseLanguage').val();
            var status = $('#ddlStatus').val();
            var actionType = $('#actionType').val();

            // ================= VALIDATION =================

            // Employee Code
            var employeeCode = $('#txtEmployeeCode').val().trim();

            if (employeeCode == "") {
                Swal.fire("Validation", "Employee Code is required.", "warning");
                $('#txtEmployeeCode').focus();
                return;
            }

            if (employeeCode.length > 20) {
                Swal.fire("Validation", "Employee Code cannot exceed 20 characters.", "warning");
                $('#txtEmployeeCode').focus();
                return;
            }

            if (!/^[A-Za-z0-9]+$/.test(employeeCode)) {
                Swal.fire("Validation", "Employee Code can contain only letters and numbers.", "warning");
                $('#txtEmployeeCode').focus();
                return;
            }

            // Employee Name
            var employeeName = $('#txtEmployeeName').val().trim();

            if (employeeName == "") {
                Swal.fire("Validation", "Employee Name is required.", "warning");
                $('#txtEmployeeName').focus();
                return;
            }

            if (employeeName.length > 200) {
                Swal.fire("Validation", "Employee Name cannot exceed 200 characters.", "warning");
                $('#txtEmployeeName').focus();
                return;
            }

            if (!/^[A-Za-z ]+$/.test(employeeName)) {
                Swal.fire("Validation", "Employee Name can contain only letters and spaces.", "warning");
                $('#txtEmployeeName').focus();
                return;
            }

            // Email
            var emailId = $('#txtEmailId').val().trim();

            if (emailId == "") {
                Swal.fire("Validation", "Email ID is required.", "warning");
                $('#txtEmailId').focus();
                return;
            }

            var emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

            if (!emailRegex.test(emailId)) {
                Swal.fire("Validation", "Please enter a valid Email ID.", "warning");
                $('#txtEmailId').focus();
                return;
            }

            if (emailId.length > 200) {
                Swal.fire("Validation", "Email ID cannot exceed 200 characters.", "warning");
                $('#txtEmailId').focus();
                return;
            }

            // Role
            var role = $('#ddlRole').val();

            if (role == "") {
                Swal.fire("Validation", "Please select Role.", "warning");
                $('#ddlRole').focus();
                return;
            }

           
            if (role === "User" && dbLanguage === "") {
                Swal.fire({
                    icon: "warning",
                    title: "Validation",
                    text: "Please select Database Language."
                });

                $('#ddlDatabaseLanguage').focus();
                return;
            }

            if (role === "Admin") {
                dbLanguageId = "NA";
            }

            // Status
            var status = $('#ddlStatus').val();

            if (status == "") {
                Swal.fire("Validation", "Please select Status.", "warning");
                $('#ddlStatus').focus();
                return;
            }

            // ================= CONFIRM =================

            Swal.fire({
                title: "Are you sure?",
                text: "Do you want to save this employee?",
                icon: "question",
                showCancelButton: true,
                confirmButtonText: "Save",
                cancelButtonText: "Cancel"

            }).then(function (result) {

                if (!result.isConfirmed)
                    return;

                $('#btnSaveEmployee').prop('disabled', true);

                var token = $('input[name="__RequestVerificationToken"]').val();

                $.ajax({

                    url: '/Employee/SaveEmployee',

                    type: 'POST',

                    data: {

                        __RequestVerificationToken: token,

                        employeeId: employeeId,

                        employeeCode: employeeCode,

                        employeeName: employeeName,

                        emailId: emailId,

                        role: role,

                        dbLanguageId: dbLanguage,

                        status: status,

                        actionType: actionType
                    },

                    beforeSend: function () {

                        Swal.fire({
                            title: "Processing...",
                            text: "Please wait.",
                            allowOutsideClick: false,
                            didOpen: function () {
                                Swal.showLoading();
                            }
                        });

                    },

                    success: function (res) {

                        Swal.close();

                        if (res.status === "SUCCESS") {

                            Swal.fire({
                                icon: "success",
                                title: "Success",
                                text: res.message

                            }).then(function () {

                                bootstrap.Modal
                                    .getOrCreateInstance(document.getElementById("employeeModal"))
                                    .hide();

                                location.reload();

                            });

                            return;
                        }

                        if (res.status === "VALIDATION_ERROR") {

                            Swal.fire({
                                icon: "warning",
                                title: "Validation",
                                text: res.message
                            });

                            return;
                        }

                        if (res.status === "ERROR") {

                            Swal.fire({
                                icon: "error",
                                title: "Error",
                                text: res.message
                            });

                            return;
                        }

                        if (res.status === "SESSION_EXPIRED") {

                            Swal.fire({
                                icon: "warning",
                                title: "Session Expired",
                                text: res.message

                            }).then(function () {

                                window.location.href = "/Login"; 

                            });

                            return;
                        }

                        Swal.fire({
                            icon: "error",
                            title: "Error",
                            text: "Unexpected response received."
                        });

                    },

                    error: function (xhr) {

                        Swal.close();

                        var message = "Unable to connect to server.";

                        if (xhr.responseJSON && xhr.responseJSON.message) {
                            message = xhr.responseJSON.message;
                        }

                        Swal.fire({
                            icon: "error",
                            title: "Server Error",
                            text: message
                        });

                    },

                    complete: function () {

                        $('#btnSaveEmployee').prop('disabled', false);

                    }

                });

            });

        });

    });
    $(document).on('change', '#ddlRole', function () {

        var role = $(this).val();

        if (role === "User") {

            $('#divDatabaseLanguage').show();

        }
        else if (role === "Admin") {

            $('#ddlDatabaseLanguage').val('');
            $('#divDatabaseLanguage').hide();

        }
        else {

            $('#ddlDatabaseLanguage').val('');
            $('#divDatabaseLanguage').hide();

        }

    });
 

});

// =====================================
// Open Add Employee Modal
// =====================================
function openAddModal() {

    clearEmployeeForm();

    $('#EmployeeID').val('');
    $('#txtEmployeeCode').val('');
    $('#txtEmployeeCode').prop('readonly', false); // Editable
    $('#actionType').val('INSERT');

    $('#actionType').val('INSERT');
    $('#btnSaveEmployee').text('INSERT');

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("employeeModal"))
        .show();
}



// =====================================
// Edit Employee
// =====================================
function editEmployee(id) {

    $.ajax({

        url: '/Employee/GetEmployee',

        type: 'GET',

        data: {
            id: id
        },

        beforeSend: function () {

            Swal.fire({
                title: 'Loading...',
                text: 'Please wait.',
                allowOutsideClick: false,
                didOpen: function () {
                    Swal.showLoading();
                }
            });

        },

        success: function (res) {

            Swal.close();

            if (res.status !== "SUCCESS") {

                Swal.fire({
                    icon: "error",
                    title: "Error",
                    text: res.message
                });

                return;
            }

            $('#EmployeeID').val(res.employeeId);
            $('#txtEmployeeCode').val(res.employeeCode);
            $('#txtEmployeeCode').prop('readonly', true);

            $('#txtEmployeeName').val(res.employeeName);
            $('#txtEmailId').val(res.emailId);
            $('#ddlRole').val(res.role);
            $('#ddlDatabaseLanguage').val(res.dbLanguageId);
            $('#ddlStatus').val(res.statusValue);

            $('#actionType').val('UPDATE');
            $('#btnSaveEmployee').text('Update');

            if (res.role === "User") {
                $('#divDatabaseLanguage').show();
            } else {
                $('#divDatabaseLanguage').hide();
            }

            $('#employeeModal').modal('show');


        },

        error: function () {

            Swal.close();

            Swal.fire({
                icon: "error",
                title: "Error",
                text: "Unable to load employee details."
            });

        }

    });

}

// =====================================
// Clear Form
// =====================================
function clearEmployeeForm() {

    $('#EmployeeID').val('');
    $('#txtEmployeeCode').val('');
    $('#txtEmployeeName').val('');
    $('#txtEmailId').val('');
    $('#ddlRole').val('');
    $('#ddlDatabaseLanguage').val('');
    $('#ddlStatus').val('1');
    $('#actionType').val('INSERT');

    // Hide Database Language initially
    $('#divDatabaseLanguage').hide();
}

// =====================================
// Cancel Button
// =====================================
$(document).on('click', '#btnCancelEmployee', function () {

    clearEmployeeForm();

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("employeeModal"))
        .hide();

});

// =====================================
// Reset Modal On Close
// =====================================
$('#employeeModal').on('hidden.bs.modal', function () {

    clearEmployeeForm();

});

// =====================================
// Add Employee Button
// =====================================
$(document).on('click', '#btnAddEmployee', function () {

    openAddModal();

});

// ======================================
// ChangePassword.js - Part 2
// Grid & DataTable
// ======================================

var t0;
var columnsdetails = [];
var errorflag = false;
var count = 1;

$(document).ready(function () {

    t0 = performance.now();
    $(document).on("click", ".editEmployee", function () {

        var id = $(this).data("id");
        editEmployee(id);

    });
    loadGridColumns();

});

function loadGridColumns() {

    $("#Loader").show();

    $.ajax({

        type: "GET",
        url: "/Employee/Bind",
        contentType: "application/json;charset=utf-8",
        dataType: "json",

        success: function (response) {

            columnsdetails = [];

            $("#grdTable_head").empty();

            var thHTML = "";
            const obj = JSON.parse(response);

            if (obj.length > 0) {

                thHTML += "<tr>";

                $.each(obj, function (i, item) {

                    thHTML +=
                        '<th class="nosort">' +
                        $.trim(item[0]) +
                        '<input type="hidden" id="hdn' +
                        $.trim(item[0]) +
                        '" name="hdn' +
                        $.trim(item[0]) +
                        '" value="' +
                        $.trim(item[1]) +
                        '">' +
                        "</th>";

                    columnsdetails.push({

                        data: $.trim(item[0]),
                        name: $.trim(item[0]),
                        title: $.trim(item[0]),
                        value: $.trim(item[1])

                    });

                });

                thHTML += "<th>Action</th></tr>";

                columnsdetails.push({

                    data: "Action",
                    name: "Action",
                    title: "Action",
                    value: "String"

                });

            }

            $("#grdTable_head").append(thHTML);

            $("#grdTable_head tr").each(function () {

                if (!$.trim($(this).text())) {

                    $(this).remove();

                }

            });

            $("#tow").show();

        },

        error: function (jqXHR, exception) {

            $("#Loader").hide();
            Errormsg(jqXHR, exception);

        },

        complete: function () {

            BindTableUsingThead(columnsdetails);
            $("#Loader").hide();

        }

    });

}

function BindTableUsingThead(columnsdetails) {

    $("#Loader").show();

    if ($.fn.DataTable.isDataTable("#grdTable")) {

        $("#grdTable").DataTable().destroy();
        $("#grdTable tbody").empty();

    }

    $("#grdTable").DataTable({

        destroy: true,

        pagingType: "full_numbers",

        ordering: false,

        order: [[0, "desc"]],

        processing: true,

        serverSide: true,

        oLanguage: {

            oPaginate: {

                sNext: '<img src="/assets/icon/images/icons8-forward-14.png">',
                sPrevious: '<img src="/assets/icon/images/icons8-back-14.png">',
                sFirst: '<img src="/assets/icon/images/icons8-double-left-14.png">',
                sLast: '<img src="/assets/icon/images/icons8-double-right-14.png">'

            },

            search: "",
            searchPlaceholder: "Search..."

        },

        dom:
            "<'row'<'col-sm-3 m-auto'l><'col-sm-6 m-auto'f><'col-sm-3 m-auto'B>>" +
            "<'row'<'col-sm-12'tr>>" +
            "<'row'<'col-sm-5'i><'col-sm-7'p>>",

        buttons: [

            {

                extend: "excel",

                text: "Export",

                className: "btn btn--primary w-auto ml-1",

                exportOptions: {

                    columns: ":visible:not(:last-child)",
                    rows: ":visible"

                }

            },

            {
                text: '<i class="fa fa-plus"></i> Add Employee',
                className: 'btn btn-primary',

                action: function () {

                    clearEmployeeForm();
                    openAddModal();

                }
            }

        ],

        columns: columnsdetails,

        columnDefs: [

            {

                width: "20%",
                targets: 0

            },

            {

                searchable: false,
                orderable: false,
                targets: [-1]

            },

            {

                searchable: true,
                orderable: true,
                targets: "_all"

            },

            {

                className: "text-center",
                targets: "_all"

            },

            {

                data: null,

                defaultContent: "",

                targets: [-1],

                render: function (data, type, full, meta) {



                    return '<button type="button" class="editEmployee btn btn-link p-0 border-0" data-id="' + full.EMPLOYEEID + '">' +
                        '<img src="/assets/icon/images/Editicon.png" class="edit-icon" alt="Edit" />' +
                        '</button>';
                }

            }
            // {
            //     targets: "nosort",

            //     render: function (data, type, full, meta) {

            //         var i = meta.col;

            //         // Readonly for Identity or Primary Key columns
            //         var readOnly = (columnsdetails[i].IsIdentity == 1 ||
            //             columnsdetails[i].IsPrimaryKey == 1)
            //             ? "readonly"
            //             : "";

            //         var nullable = columnsdetails[i].Is_Nullable === "NO"
            //             ? "verboten"
            //             : "permissive";

            //         var row = meta.row;
            //         var columnName = Object.keys(full)[i];

            //         var value = full[columnName] == null ? "" : full[columnName].toString();

            //         // Encode HTML characters
            //         value = $("<div/>").text(value).html();

            //         if (value.length >= 30) {

            //             return '<label id="label' + columnName + '_' + row + '">' +
            //                 value +
            //                 '</label>' +

            //                 '<textarea class="form-control hidden-control ' + nullable +
            //                 '" id="txt' + columnName + '_' + row + '" ' + readOnly + '>' +
            //                 value +
            //                 '</textarea>';
            //         }

            //         return '<label id="label' + columnName + '_' + row + '">' +
            //             value +
            //             '</label>' +

            //             '<input type="text" ' +
            //             'class="form-control hidden-control ' + nullable + '" ' +
            //             'id="txt' + columnName + '_' + row + '" ' +
            //             'value="' + value + '" ' +
            //             readOnly +
            //             ' />';
            //     }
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
                $('td', row).css('background-color', '#E9ECEF');
            }
        },

        ajax: {

            url: "/Employee/BindGrid",

            type: "POST",

            dataType: "json",

            dataSrc: function (json) {

                $("#grdTable_body").empty();

                return $.parseJSON(json.data);

            },

            error: function (jqXHR, exception) {

                Errormsg(jqXHR, exception);

            },

            complete: function () {

                Tablecsschanges();
                $("#Loader").hide();

            }

        },

        lengthMenu: [

            [25, 50, 100, 500, -1],
            ["25", "50", "100", "500", "All"]

        ],

        initComplete: function () {



            console.log(
                "Table loaded in " +
                (performance.now() - t0).toFixed(2) +
                " milliseconds."
            );

            $("#grdTable")
                .find("[id^='txt']")
                .hide();

            $("#grdTable_filter input[type='search']")
                .on("input", function () {

                    var input = $(this);

                    var value = input.val();

                    if (!/^[a-zA-Z0-9 ]*$/.test(value)) {

                        alert("Special characters are not allowed.");
                        input.val("");

                    }

                    if (value.length > 20) {

                        input.val(value.substring(0, 10));
                        alert("Search value cannot exceed 10 characters.");

                    }

                });

        }

    });

    $(".newrow").attr("id", "btnAddProd");

}

// ======================================
// .// employee master.js - Part 3
// Helper Functions
// ======================================

function Tablecsschanges() {

    $("#Table_wrapper").removeAttr("style");

    // Make DataTable responsive
    $("#grdTable")
        .parent()
        .parent()
        .addClass("w-100");

    $("#grdTable_length label select")
        .css("width", "100px");

    $("#grdTable_info")
        .css("color", "black");

    $("#grdTable_wrapper")
        .removeClass("form-inline");


    $("#grdTable_wrapper .row .dt-buttons")
        .css("float", "right");

    $("body").css("color", "black");
    $("label").css("color", "black");
}

// ======================================
// Ajax Error Handler
// ======================================

function Errormsg(jqXHR, exception) {

    $("#Loader").hide();

    var dom_nodes = $($.parseHTML(jqXHR.responseText));
    var titleText = dom_nodes.filter("title").text();

    var msg = "";

    if (jqXHR.status === 0) {

        msg = "Not connected. Please verify your network.";

    }
    else if (jqXHR.status === 404) {

        msg = "Requested page not found [404].";

    }
    else if (jqXHR.status === 500) {

        msg = "Internal Server Error [500].";

    }
    else if (exception === "parsererror") {

        msg = "Requested JSON parse failed.";

    }
    else if (exception === "timeout") {

        msg = "Timeout error.";

    }
    else if (exception === "abort") {

        msg = "Ajax request aborted.";

    }
    else {

        msg = "Uncaught Error: " +
            (jqXHR.responseText || "Unknown error");

    }

    Swal.fire({

        icon: "error",
        title: "Error",
        html:
            "<strong>" +
            msg +
            "</strong><br/><small>" +
            (titleText || "") +
            "</small>",
        confirmButtonText: "OK"

    });

    var completeMsg =
        "<div><strong>" +
        msg +
        "</strong><br/><small>" +
        titleText +
        "</small></div>";

    $("#post div.text")
        .empty()
        .prepend(completeMsg);

    $("#post")
        .addClass("alert-warning")
        .show();
}

// ======================================
// End of .// employee master.js
// ======================================