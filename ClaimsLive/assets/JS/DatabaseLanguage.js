



// =======================================
// Master Database Language.js
// =======================================

$(document).ready(function () {

    // ================= SAVE BUTTON =================

    $('#btnSave').click(function (e) {

        e.preventDefault();

        var dbId = $('#DBID').val();
        var dbLanguage = $('#DBLanguage').val().trim();
        var status = $('#Status').val();
        var actionType = $('#ActionType').val();

        //================ VALIDATION =================

        if (dbLanguage === "") {
            Swal.fire("Validation", "Database Language is required.", "warning");
            $('#DBLanguage').focus();
            return;
        }

        if (dbLanguage.length > 100) {
            Swal.fire("Validation", "Database Language cannot exceed 100 characters.", "warning");
            $('#DBLanguage').focus();
            return;
        }

        // HTML Injection
        if (/<[^>]*>/.test(dbLanguage)) {
            Swal.fire("Validation", "HTML tags are not allowed.", "warning");
            $('#DBLanguage').focus();
            return;
        }

        // SQL Injection Keywords
        var sqlPattern = /\b(select|insert|update|delete|drop|truncate|alter|create|exec|execute|union|script)\b/i;

        if (sqlPattern.test(dbLanguage)) {
            Swal.fire("Validation", "Invalid Database Language.", "warning");
            $('#DBLanguage').focus();
            return;
        }

        // Special Characters
        var languagePattern = /^[A-Za-z0-9\s.+#-]+$/;

        if (!languagePattern.test(dbLanguage)) {
            Swal.fire("Validation", "Only letters, numbers, space, '.', '+', '#', '-' are allowed.", "warning");
            $('#DBLanguage').focus();
            return;
        }

        if (status === "") {
            Swal.fire("Validation", "Please select Status.", "warning");
            $('#Status').focus();
            return;
        }

        if (actionType === "UPDATE") {

            if (dbId === "" || parseInt(dbId) <= 0) {

                Swal.fire("Validation", "Invalid Database ID.", "warning");

                return;
            }
        }

        //================ CONFIRM =================

        Swal.fire({
            title: "Are you sure?",
            text: actionType === "INSERT"
                ? "Do you want to save this Database Language?"
                : "Do you want to update this Database Language?",
            icon: "question",
            showCancelButton: true,
            confirmButtonText: actionType === "INSERT" ? "Save" : "Update",
            cancelButtonText: "Cancel"
        }).then(function (result) {

            if (!result.isConfirmed)
                return;

            $('#btnSave').prop('disabled', true);

            var token = $('input[name="__RequestVerificationToken"]').val();

            $.ajax({

                url: "/Database/SaveOrUpdateDatabase",

                type: "POST",

                data: {
                    __RequestVerificationToken: token,
                    DBID: dbId,
                    DBLanguage: dbLanguage,
                    Status: status,
                    ActionType: actionType
                },

                beforeSend: function () {

                    Swal.fire({
                        title: "Processing...",
                        text: "Please wait...",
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
                                .getOrCreateInstance(document.getElementById("addDatabaseModal"))
                                .hide();

                            clearDatabaseForm();

                            if ($.fn.DataTable.isDataTable("#grdTable")) {
                                $("#grdTable").DataTable().ajax.reload(null, false);
                            } else {
                                location.reload();
                            }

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

                    Swal.fire({
                        icon: "error",
                        title: "Error",
                        text: res.message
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

                    $('#btnSave').prop('disabled', false);

                }

            });

        });

    });


});


// =======================================
// Open Add Modal
// =======================================

function openAddModal() {

    clearDatabaseForm();

    $("#DBID").val("");
    $("#ActionType").val("INSERT");

    $("#Status").val("1"); // Default Active

    $("#addDatabaseModalLabel").text("Add Master Database Language");
    $("#btnSave").text("Save");

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("addDatabaseModal"))
        .show();
}

// =======================================
// Open Edit Modal
// =======================================

function openEditModal(index) {

    var row = $("#grdTable tbody tr").eq(index);

    var dbId = row.find("td:eq(0)").text().trim();
    var dbLanguage = row.find("td:eq(1)").text().trim();
    var statusText = row.find("td:eq(2)").text().trim();

    $('#DBID').val(dbId);
    $('#DBLanguage').val(dbLanguage);

    // Bind Status
    if (statusText.toUpperCase() === "ACTIVE") {
        $('#Status').val("1");
    }
    else if (statusText.toUpperCase() === "INACTIVE") {
        $('#Status').val("0");
    }
    else {
        $('#Status').val("");
    }

    $('#ActionType').val("UPDATE");

    $('#addDatabaseModalLabel').text("Edit Master Database Language");

    $('#btnSave').text("Update");

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("addDatabaseModal"))
        .show();
}

// =======================================
// Clear Form
// =======================================

function clearDatabaseForm() {

    $('#DBID').val('');

    $('#DBLanguage').val('');

    $('#Status').val('Active');

    $('#ActionType').val('INSERT');

}


// =======================================
// Cancel Button
// =======================================

$(document).on('click', '[data-dismiss="modal"]', function () {

    clearDatabaseForm();

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("addDatabaseModal"))
        .hide();

});


// =======================================
// Reset Form On Modal Close
// =======================================

$('#addDatabaseModal').on('hidden.bs.modal', function () {

    clearDatabaseForm();

});







// ======================================
// databaselanguages.js - Part 2
// Grid & DataTable
// ======================================

var t0;
var columnsdetails = [];
var errorflag = false;
var count = 1;

$(document).ready(function () {

    t0 = performance.now();
    $(document).on("click", ".btnEdit", function () {

        var row = $(this).closest("tr");

        $("#DBID").val(row.find("td:eq(0)").text().trim());
        $("#DBLanguage").val(row.find("td:eq(1)").text().trim());

        var status = row.find("td:eq(2)").text().trim();

        if (status === "Active") {
            $("#Status").val("1");
        } else {
            $("#Status").val("0");
        }

        $("#ActionType").val("UPDATE");

        $("#addDatabaseModalLabel").text("Edit Master Database Language");
        $("#btnSave").text("Update");

        bootstrap.Modal.getOrCreateInstance(
            document.getElementById("addDatabaseModal")
        ).show();
    });
    loadGridColumns();

});

function loadGridColumns() {

    $("#Loader").show();

    $.ajax({

        type: "GET",
        url: "/Database/BindDBDatabaseOracle",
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
                text: '<i class="fa fa-plus"></i> Add Database Language',
                className: 'btn btn-primary',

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



                    return '<button type="button" class="btnEdit btn btn-link p-0 border-0" data-id="' + full.DBID + '">' +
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
                $('td', row).css('background-color', '#E9ECEF');
            }
        },

        ajax: {

            url: "/Database/BindDBDatabaseGridOracle",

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
//  Master Database Languag.js - Part 3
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
// End of                             Master Database Languag.js
// ======================================