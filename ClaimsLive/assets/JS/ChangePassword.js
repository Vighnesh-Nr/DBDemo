// ===============================
// ChangePassword.js - Part 1
// Password Functions
// ===============================

$(document).ready(function () {

    // Store actual password while typing
    $('#txtPassword').on('input', function () {
        let value = $(this).val();
        $(this).attr('data-real', value);
    });

    // Save Button

    // ================= SAVE BUTTON =================
    $('#btnSubmitUser').click(function (e) {

        e.preventDefault();

        let dbLanguage = $('#ddlDatabaseLanguage').val();
        let input = $('#txtPassword');
        let password = input.val().trim();
        let realPassword = input.attr('data-real');
        let status = $('#ddlStatus').val();
        let actionType = $('#actionType').val();

        // If password is masked (Edit mode)
        if (password === "******") {
            password = realPassword;
        }

        // ================= VALIDATION =================

        if (dbLanguage === "") {
            Swal.fire({
                icon: 'warning',
                title: 'Validation Error',
                text: 'Please select Database Language.'
            });
            return;
        }

        if (password === "") {
            Swal.fire({
                icon: 'warning',
                title: 'Validation Error',
                text: 'Password is required.'
            });
            return;
        }

        if (password.length < 8) {
            Swal.fire({
                icon: 'warning',
                title: 'Weak Password',
                text: 'Password must be at least 8 characters.'
            });
            return;
        }

        if (password.length > 50) {
            Swal.fire({
                icon: 'warning',
                title: 'Validation Error',
                text: 'Password cannot exceed 50 characters.'
            });
            return;
        }

        if (!/[A-Z]/.test(password)) {
            Swal.fire({
                icon: 'warning',
                title: 'Weak Password',
                text: 'Password must contain at least one uppercase letter.'
            });
            return;
        }

        if (!/[a-z]/.test(password)) {
            Swal.fire({
                icon: 'warning',
                title: 'Weak Password',
                text: 'Password must contain at least one lowercase letter.'
            });
            return;
        }

        if (!/[0-9]/.test(password)) {
            Swal.fire({
                icon: 'warning',
                title: 'Weak Password',
                text: 'Password must contain at least one number.'
            });
            return;
        }

        if (!/[!@@#$%^&*()_\-+=\[\]{};':"\\|,.<>\/?]/.test(password)) {
            Swal.fire({
                icon: 'warning',
                title: 'Weak Password',
                text: 'Password must contain at least one special character.'
            });
            return;
        }

        if (/\s/.test(password)) {
            Swal.fire({
                icon: 'warning',
                title: 'Validation Error',
                text: 'Password cannot contain spaces.'
            });
            return;
        }

        // ================= CONFIRM =================

        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to save this password?',
            icon: 'question',
            showCancelButton: true,
            confirmButtonText: 'Save',
            cancelButtonText: 'Cancel'
        }).then(function (result) {

            if (!result.isConfirmed)
                return;

            // Prevent multiple clicks
            $('#btnSubmitUser').prop('disabled', true);

            var token = $('input[name="__RequestVerificationToken"]').val();

            var id = $("#id").val();

            $.ajax({

                url: '/Database/SavePassword',
                type: 'POST',
                data: {
                    __RequestVerificationToken: token,
                    id: id,
                    dbLanguageId: dbLanguage,
                    password: password,
                    status: status,
                    actionType: actionType
                },

                beforeSend: function () {

                    Swal.fire({
                        title: 'Processing...',
                        text: 'Please wait.',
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
                            text: res.message,
                            confirmButtonText: "OK"
                        }).then(function () {

                            bootstrap.Modal
                                .getOrCreateInstance(document.getElementById("passwordModal"))
                                .hide();

                            location.reload();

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

                    if (res.status === "VALIDATION_ERROR") {

                        Swal.fire({
                            icon: "warning",
                            title: "Validation",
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

                    if (res.status === "BLOCKED") {

                        Swal.fire({
                            icon: "error",
                            title: "Access Blocked",
                            text: res.message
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

                    var message = "Unable to connect to the server.";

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

                    $("#btnSubmitUser").prop("disabled", false);

                },

                error: function () {

                    Swal.close();

                    Swal.fire({
                        icon: 'error',
                        title: 'Server Error',
                        text: 'Unable to connect to the server.'
                    });

                },

                complete: function () {

                    $('#btnSubmitUser').prop('disabled', false);

                }

            });

        });

    });




    // Show / Hide Password
    $(document).on("click", ".toggle-password", function () {

        let input = $("#txtPassword");
        let real = input.attr("data-real");

        if (!real) {
            real = input.val();
        }

        if (input.attr("type") === "password") {

            input.attr("type", "text");
            input.val(real);
            $(this).text("🙈");   // Hide icon

        } else {

            input.attr("type", "password");

            if (real && real !== input.val()) {
                input.val("******");
            }

            $(this).text("👁");   // Show icon
        }

    });

    $(document).on("click", "#btnCancelPassword", function () {

        document.activeElement.blur();

        bootstrap.Modal
            .getOrCreateInstance(document.getElementById("passwordModal"))
            .hide();

    });

});


// =====================================
// Show / Hide Password
// =====================================

function togglePassword() {

    let input = document.getElementById("txtPassword");
    let real = input.getAttribute("data-real");

    if (!real) {
        real = input.value;
    }

    if (input.type === "password") {

        input.type = "text";
        input.value = real;

    }
    else {

        input.type = "password";

        if (real && real !== input.value) {
            input.value = "******";
        }

    }

}

// =====================================
// Open Add Modal
// =====================================

function openAddModal() {

    $('#txtPassword').val('');
    $('#txtPassword').attr('data-real', '');
    $('#txtPassword').attr('type', 'password');

    $('#ddlStatus').val('1');
    $('#actionType').val('INSERT');

    $('#passwordModal').modal('show');

}

// =====================================
// Edit Password
// =====================================



function editPassword(id) {

    $.ajax({
        url: '/Database/GetPassword',
        type: 'GET',
        data: { id: id },

        success: function (res) {

            if (res.status !== "SUCCESS") {
                Swal.fire("Error", res.message, "error");
                return;
            }

            $('#id').val(res.id);
            $('#ddlDatabaseLanguage').val(res.dbLanguageId);
            $('#ddlDatabaseLanguage').val(res.dbLanguageId);
            $('#ddlDatabaseLanguage').prop('disabled', true);

            $('#txtPassword').attr('data-real', res.password);
            $('#txtPassword').val('******');
            $('#ddlStatus').val(res.passwordStatus);
            $('#actionType').val('UPDATE');

            $('#passwordModal').modal('show');
        },

        error: function () {
            Swal.fire("Error", "Unable to load password.", "error");
        }
    });
}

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
    $(document).on("click", ".btnEditPassword", function () {

        var id = $(this).data("id");
        editPassword(id);

    });
    loadGridColumns();

});

function loadGridColumns() {

    $("#Loader").show();

    $.ajax({

        type: "GET",
        url: "/Database/Bind",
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

                text: "Set Password",

                className: "btn btn--primary",

                action: function () {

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

                 

                    return '<button type="button" class="btnEditPassword btn btn-link p-0 border-0" data-id="' + full.ID + '">' +
                        '<img src="/assets/icon/images/Editicon.png" class="edit-icon" alt="Edit" />' +
                        '</button>';
                }

            },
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
                $('td', row).css('background-color', '#efe5e9');
            }
        },
        ajax: {

            url: "/Database/BindGrid",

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
// ChangePassword.js - Part 3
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
// End of ChangePassword.js
// ======================================