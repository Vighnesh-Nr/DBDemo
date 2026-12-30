$(document).ready(function () {
    function showLoader() {
        $("#Loader").removeClass("d-none").show();
    }

    $(document).ready(function () {
        $("#Loader").addClass("d-none").hide();
    });

    function hideLoader() {
        $("#Loader").addClass("d-none").hide();
    }

    hideLoader();

    // Do not allow any step to execute before Start succeeds.
    $(".btnExecute").prop("disabled", true);

    let isExecuting = false;
    let isStopped = false;
    let currentStep = 0;
    let completed = false;
    let transactionPending = false;
    let pendingDecisionStep = null;

    const totalSteps = 12;
    const completedSteps = new Set();
    const summary = {};

    const stepNames = {
        1: "Disable Trigger",
        2: "Backup CS",
        3: "Validate CS Backup Count",
        4: "Backup GS",
        5: "Validate GS Backup Count",
        6: "Backup DA",
        7: "Validate DA Backup Count",
        8: "Update CS",
        9: "Update GS",
        10: "Delete Temporary DA Data",
        11: "Insert TM Records",
        12: "Insert Records into DA"
    };

    const $form = $("#brahmastraForm");

    function token() {
        return $form
            .find('input[name="__RequestVerificationToken"]')
            .val();
    }

    // SQL is generated only by the Controller.
    function clearBackendQueries() {
        for (let step = 1; step <= totalSteps; step++) {
            $("#txtareaQuery" + step).val("");
        }
    }

    function bindBackendQueries(serverQueries) {
        if (!Array.isArray(serverQueries)) {
            showGlobalError("Backend did not return the SQL query list.");
            return false;
        }

        clearBackendQueries();

        serverQueries.forEach(function (item) {
            if (!item) return;

            const step = Number(item.step || item.Step);
            const query = item.query || item.Query || "";

            if (Number.isInteger(step) && step >= 1 && step <= totalSteps) {
                $("#txtareaQuery" + step).val(query);
            }
        });

        const missingQuery = [];

        for (let step = 1; step <= totalSteps; step++) {
            if (!String($("#txtareaQuery" + step).val() || "").trim()) {
                missingQuery.push(step);
            }
        }

        if (missingQuery.length) {
            showGlobalError(
                "Backend query missing for step(s): " +
                missingQuery.join(", ") + "."
            );
            return false;
        }

        return true;
    }

    function showGlobalError(message) {
        $("#globalError").removeClass("d-none").text(message);
    }

    function hideGlobalError() {
        $("#globalError").addClass("d-none").text("");
    }

    // Show Restart beside the current step's Execute button.
    function showRestartButton() {
        const $execute = $(".btnExecute[data-step='" + currentStep + "']");
        if (!$execute.length) return;

        let $restart = $("#btnRestartStep" + currentStep);

        if (!$restart.length) {
            $restart = $(
                '<button type="button" id="btnRestartStep' + currentStep +
                '" class="btn btn-warning btnRestartStep ms-2">Restart</button>'
            );

            $execute.after($restart);
        }

        $restart.removeClass("d-none").prop("disabled", false);
    }

    // Ask for explicit confirmation before resetting and starting over.
    function confirmRestart() {
        const warning =
            "Restarting resets the page/workflow state only. SQL changes " +
            "already made in the database may remain and will not automatically " +
            "be rolled back. Have you checked the database state?";

        function doRestart() {
            $("#btnRestart").addClass("d-none").prop("disabled", true);

            resetForRestart(
                "Execution reset. Review the database state, then click Start to begin from Step 1."
            );

            location.reload();
        }

        if (window.Swal && typeof window.Swal.fire === "function") {
            window.Swal.fire({
                title: "Restart execution?",
                text: warning,
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes, Restart",
                cancelButtonText: "No, Cancel",
                reverseButtons: true,
                focusCancel: true
            }).then(function (result) {
                if (result && result.isConfirmed) {
                    doRestart();
                }
            });
        } else if (
            window.confirm(
                warning +
                "\n\nPress OK to restart or Cancel to continue without restarting."
            )
        ) {
            doRestart();
        }
    }

    function getError(xhr) {
        return xhr.responseJSON && xhr.responseJSON.message
            ? xhr.responseJSON.message
            : "Request failed. HTTP status: " + xhr.status;
    }

    function setStatus(step, status, message, error) {
        $("#status" + step)
            .removeClass(
                "bg-secondary bg-warning bg-success bg-danger"
            )
            .addClass(
                status === "Success" ? "bg-success" :
                    status === "Processing" ? "bg-warning" :
                        status === "Error" ? "bg-danger" :
                            "bg-secondary"
            )
            .text(status);

        $("#result" + step).text(message || "");

        if (error) {
            $("#errorBox" + step).removeClass("d-none");
            $("#error" + step).text(error);
        } else {
            $("#errorBox" + step).addClass("d-none");
            $("#error" + step).text("");
        }
    }

    function showCount(step, response) {
        const originalValue = response.originalCount;
        const backupValue = response.backupCount;

        if (originalValue == null || backupValue == null) {
            setStatus(
                step,
                "Error",
                "Count validation result missing.",
                "Controller must return originalCount and backupCount."
            );

            return false;
        }

        const original = Number(originalValue);
        const backup = Number(backupValue);

        if (!Number.isFinite(original) || !Number.isFinite(backup)) {
            setStatus(
                step,
                "Error",
                "Invalid count returned.",
                "Check the Oracle Controller response."
            );

            return false;
        }

        $("#countBox" + step).removeClass("d-none");
        $("#originalCount" + step).text(original.toLocaleString());
        $("#backupCount" + step).text(backup.toLocaleString());

        const matched = original === backup;

        $("#countDifference" + step)
            .removeClass("text-success text-danger")
            .addClass(matched ? "text-success" : "text-danger")
            .text(
                matched
                    ? "✓ Original and Backup Count Matched"
                    : "✗ Mismatch: " +
                    Math.abs(original - backup).toLocaleString() +
                    " rows"
            );

        return matched;
    } function renderRows(step, rows) {
        const $head = $("#tableHead" + step);
        const $body = $("#tableBody" + step);

        $head.empty();
        $body.empty();

        if (!Array.isArray(rows) || rows.length === 0) {
            $("#rowsBox" + step).addClass("d-none");
            return;
        }

        const columns = Object.keys(rows[0]);
        const $header = $("<tr>");

        columns.forEach(function (column) {
            $("<th>").text(column).appendTo($header);
        });

        $head.append($header);

        rows.forEach(function (row) {
            const $tr = $("<tr>");

            columns.forEach(function (column) {
                $("<td>")
                    .text(row[column] == null ? "" : row[column])
                    .appendTo($tr);
            });

            $body.append($tr);
        });

        $("#rowsBox" + step).removeClass("d-none");
    }

    function updateTransaction(response) {
        if (response.transactionPending !== undefined) {
            transactionPending = response.transactionPending === true;
        }

        $("#transactionMessage").text(
            transactionPending
                ? "DML changes are pending. Commit or Rollback explicitly."
                : "No pending DML transaction."
        );
    }

    function showTransactionModal(step, response) {
        pendingDecisionStep = step;

        const affectedRows =
            response && response.affectedRows != null
                ? Number(response.affectedRows).toLocaleString()
                : "Not provided";

        $("#transactionPrompt").text(
            "Step " + step + " (" +
            (stepNames[step] || "SQL step") +
            ") has pending database changes. Commit to continue to the next step, or Rollback to stop the workflow."
        );

        $("#affectedRowsList").text("Affected rows: " + affectedRows);
        $("#transactionError").addClass("d-none").text("");

        $("#confirmTransaction, #rollbackTransaction")
            .prop("disabled", false);

        const $modal = $("#confirmationModal");

        if ($modal.length && typeof $modal.modal === "function") {
            $modal.modal({ backdrop: "static", keyboard: false });
            $modal.modal("show");
        } else {
            showGlobalError(
                "Transaction confirmation modal #confirmationModal was not found in the Razor view."
            );
        }
    }

    function hideTransactionModal() {
        const $modal = $("#confirmationModal");

        if ($modal.length && typeof $modal.modal === "function") {
            $modal.modal("hide");
        }
    }

    function resetStepDisplay(step) {
        $("#countBox" + step).addClass("d-none");
        $("#affectedBox" + step).addClass("d-none");
        $("#rowsBox" + step).addClass("d-none");
        $("#countDifference" + step).text("");
        $("#tableHead" + step).empty();
        $("#tableBody" + step).empty();

        setStatus(step, "Pending", "Ready to execute.");
    }

    function showStep(step) {
        currentStep = step;

        $("#executionSteps").removeClass("d-none");
        $(".execution-step").addClass("d-none");
        $("#stepCard" + step).removeClass("d-none");

        resetStepDisplay(step);

        $(".btnExecute").prop("disabled", true);

        $(".btnExecute[data-step='" + step + "']")
            .prop("disabled", false)
            .removeClass("d-none");

        $("[id^='nextStep'], [id^='btnRetry'], .btnRestartStep")
            .addClass("d-none");

        $("#finalSummary").addClass("d-none");

        hideGlobalError();
    }

    function resetForRestart(message) {
        isExecuting = false;
        isStopped = false;
        currentStep = 0;
        completed = false;
        transactionPending = false;
        pendingDecisionStep = null;

        completedSteps.clear();

        Object.keys(summary).forEach(function (key) {
            delete summary[key];
        });

        $(".execution-step").addClass("d-none");

        $(".btnExecute, [id^='nextStep'], [id^='btnRetry'], .btnRestartStep")
            .prop("disabled", true)
            .addClass("d-none");

        $("#btnStart").prop("disabled", false);
        $("#btnStop").prop("disabled", true);
        $("#btnRestart").addClass("d-none").prop("disabled", true);

        $("#BackupDate, #CsBackupTable, #GsBackupTable, #DaBackupTable")
            .prop("disabled", false);

        $("#finalSummary").addClass("d-none");

        hideLoader();
        hideGlobalError();

        $("#globalExecutionStatus")
            .removeClass("d-none")
            .text(
                message ||
                "Execution reset. Click Start and begin from Step 1."
            );

        updateTransaction({ transactionPending: false });
    }

    function executeStep(step) {
        if (isExecuting || isStopped || completed || transactionPending) {
            return;
        }

        if (step !== currentStep) {
            showGlobalError("Please execute steps in sequence.");
            return;
        }

        const $query = $("#txtareaQuery" + step);

        if ($query.length === 0) {
            setStatus(
                step,
                "Error",
                "SQL query field not found.",
                "Textarea #txtareaQuery" + step + " does not exist."
            );

            return;
        }

        const query = String($query.val() || "").trim();

        if (!query) {
            setStatus(
                step,
                "Error",
                "SQL query is empty.",
                "Enter a SQL query."
            );

            return;
        }

        isExecuting = true;
        hideGlobalError();

        setStatus(step, "Processing", "Execution in progress.");

        $(".btnExecute").prop("disabled", true);
        $("#btnStop").prop("disabled", true);
        $("#process" + step).removeClass("d-none");

        showLoader();

        $.ajax({
            url: $form.attr("action"),
            type: "POST",
            dataType: "json",
            data: $form.serialize() +
                "&step=" + encodeURIComponent(step) +
                "&query=" + encodeURIComponent(query),

            success: function (response) {
                if (!response || response.success !== true) {
                    const message = response && response.message
                        ? response.message
                        : "Execution failed.";

                    setStatus(
                        step,
                        "Error",
                        message,
                        response.error || message
                    );

                    summary[step] = {
                        status: "Error",
                        result: response.error || message
                    };

                    $("#globalExecutionStatus")
                        .removeClass("d-none")
                        .text(message);

                    if (response.restartRequired === true) {
                        showRestartButton();
                    } else {
                        $("#btnRetry" + step).removeClass("d-none");
                        showRestartButton();
                    }

                    return;
                }

                if ([3, 5, 7].includes(step)) {
                    if (!showCount(step, response)) {
                        const message =
                            "Backup count validation failed.";

                        setStatus(step, "Error", message, message);

                        summary[step] = {
                            status: "Error",
                            result: message
                        };

                        $("#globalExecutionStatus")
                            .removeClass("d-none")
                            .text(message);

                        showRestartButton();
                        return;
                    }
                } setStatus(
                    step,
                    "Success",
                    response.message || "Executed successfully."
                );

                if (response.affectedRows != null) {
                    $("#affectedRows" + step).text(
                        Number(response.affectedRows).toLocaleString()
                    );

                    $("#affectedBox" + step).removeClass("d-none");
                }

                renderRows(step, response.rows);

                summary[step] = {
                    status: "Success",
                    result: response.message || "Success"
                };

                completedSteps.add(step);

                // Successful step: hide and disable its Execute button.
                $(".btnExecute[data-step='" + step + "']")
                    .prop("disabled", true)
                    .addClass("d-none");

                transactionPending = response.transactionPending === true;

                if (transactionPending) {
                    // Wait for Commit/Rollback before revealing Next Step.
                    $("#nextStep" + step)
                        .addClass("d-none")
                        .prop("disabled", true);

                    showTransactionModal(step, response);
                } else if (step < totalSteps) {
                    $("#nextStep" + step)
                        .removeClass("d-none")
                        .prop("disabled", false);
                } else {
                    completed = true;

                    $("#globalExecutionStatus")
                        .removeClass("d-none alert-danger")
                        .addClass("alert-success")
                        .text(
                            "All 12 steps completed successfully! " +
                            "Brahmastra workflow execution finished."
                        );

                    if (window.Swal &&
                        typeof window.Swal.fire === "function") {
                        window.Swal.fire({
                            icon: "success",
                            title: "Complete!",
                            text:
                                "All 12 steps completed successfully. " +
                                "Brahmastra workflow is complete.",
                            confirmButtonText: "OK"
                        });
                    }

                    showFinalSummary();
                }

                updateTransaction(response);
            },

            error: function (xhr, textStatus, errorThrown) {
                const message = getError(xhr);

                console.log("HTTP Status:", xhr.status);
                console.log("textStatus:", textStatus);
                console.log("errorThrown:", errorThrown);
                console.log("Response:", xhr.responseText);

                setStatus(
                    step,
                    "Error",
                    "Execution failed.",
                    message + " | " + textStatus +
                    (errorThrown ? " | " + errorThrown : "")
                );

                summary[step] = {
                    status: "Error",
                    result: message
                };

                const displayMessage =
                    "Request failed: " + message +
                    ". Check the database state before restarting.";

                $("#globalExecutionStatus")
                    .removeClass("d-none")
                    .text(displayMessage);

                showRestartButton();
            },

            complete: function () {
                isExecuting = false;

                // Disable all Execute buttons by default.
                $(".btnExecute").prop("disabled", true);

                // Re-enable/show only the current step if it has not completed.
                if (
                    !isStopped &&
                    !completed &&
                    !transactionPending &&
                    !completedSteps.has(currentStep)
                ) {
                    $(".btnExecute[data-step='" + currentStep + "']")
                        .prop("disabled", false)
                        .removeClass("d-none");
                }

                $("#process" + step).addClass("d-none");
                hideLoader();

                $("#btnStop").prop(
                    "disabled",
                    isStopped || completed || transactionPending
                );

                updateTransaction({});
            }
        });
    }

    // RESTART: confirmation is required before resetting the workflow.
    $(document).on("click", "#btnRestart", function () {
        if (isExecuting) return;
        confirmRestart();
    });

    $(document).on("click", ".btnRestartStep", function () {
        if (isExecuting) return;
        confirmRestart();
    });

    // START: initialize the server-side workflow before allowing Step 1.
    $("#btnStart").on("click", function () {
        if (isExecuting || isStopped) return;

        const backupDate = String($("#BackupDate").val() || "").trim();

        if (
            !/^\d{4}-\d{2}-\d{2}$/.test(backupDate) ||
            Number.isNaN(Date.parse(backupDate))
        ) {
            $("#backupDateError")
                .removeClass("d-none")
                .text("Please select a valid Backup Date.");

            $("#BackupDate")
                .addClass("is-invalid")
                .trigger("focus");

            showGlobalError("Please select a valid Backup Date.");
            return;
        }

        $("#backupDateError").addClass("d-none").text("");
        $("#BackupDate").removeClass("is-invalid");

        isExecuting = true;
        hideGlobalError();

        $("#btnStart").prop("disabled", true);
        showLoader();

        $.ajax({
            url: $form.data("start-url") ||
                "/Brahmastra/StartBrahmastra",
            type: "POST",
            dataType: "json",
            data: {
                __RequestVerificationToken: token(),
                BackupDate: $("#BackupDate").val(),
                CsBackupTable: $("#CsBackupTable").val(),
                GsBackupTable: $("#GsBackupTable").val(),
                DaBackupTable: $("#DaBackupTable").val()
            }
        })
            .done(function (response) {
                if (!response || response.success !== true) {
                    const message = response && response.message
                        ? response.message
                        : "Unable to start Brahmastra.";

                    resetForRestart(message);

                    if (
                        (response && response.field === "BackupDate") ||
                        /backup date/i.test(message)
                    ) {
                        $("#backupDateError")
                            .removeClass("d-none")
                            .text(message);

                        $("#BackupDate")
                            .addClass("is-invalid")
                            .trigger("focus");
                    }

                    showGlobalError(message);
                    return;
                }

                isStopped = false;
                completed = false;
                currentStep = 1;
                transactionPending = false;
                pendingDecisionStep = null;

                completedSteps.clear();

                Object.keys(summary).forEach(function (key) {
                    delete summary[key];
                });

                const serverQueries = response.queries || response.Queries;

                if (!bindBackendQueries(serverQueries)) {
                    resetForRestart(
                        "Backend queries could not be loaded. Please check the Controller response."
                    );
                    return;
                }

                $("#BackupDate, #CsBackupTable, #GsBackupTable, #DaBackupTable")
                    .prop("disabled", true);

                showStep(1);

                $("#btnStart").prop("disabled", true);
                $("#btnStop").prop("disabled", false);

                $("#globalExecutionStatus")
                    .removeClass("d-none")
                    .text(
                        response.message ||
                        "Started. Click Execute Step 1."
                    );

                updateTransaction({ transactionPending: false });
            })
            .fail(function (xhr) {
                resetForRestart(getError(xhr));
            })
            .always(function () {
                isExecuting = false;
                hideLoader();
            });
    });    // EXECUTE
    $(document).on("click", ".btnExecute", function () {
        const step = Number($(this).attr("data-step"));

        if (Number.isInteger(step) && step >= 1 && step <= totalSteps) {
            executeStep(step);
        }
    });

    // RETRY
    $(document).on("click", "[id^='btnRetry']", function () {
        const step = Number(this.id.replace("btnRetry", ""));

        if (step === currentStep) {
            executeStep(step);
        }
    });

    // NEXT STEP
    $(document).on("click", "[id^='nextStep']", function () {
        if (isExecuting || isStopped || transactionPending) return;

        const previousStep = Number(this.id.replace("nextStep", ""));

        if (
            previousStep !== currentStep ||
            !completedSteps.has(previousStep)
        ) {
            return;
        }

        if (previousStep >= totalSteps) return;

        showStep(previousStep + 1);
    });

    // STOP: UI stop only.
    // Server-side cancellation/rollback must be implemented by the Controller.
    $("#btnStop").on("click", function () {
        if (isExecuting || isStopped || completed) return;

        isStopped = true;

        $(".btnExecute, [id^='nextStep'], [id^='btnRetry']")
            .prop("disabled", true);

        $("#globalExecutionStatus")
            .removeClass("d-none")
            .text(
                "Stopped in the UI. Click Start to reset the server workflow."
            );

        $("#btnStop").prop("disabled", true);
        $("#btnStart").prop("disabled", false);
    });

    function showFinalSummary() {
        $("#finalSummary").removeClass("d-none");

        $("#finalSummaryMessage").text(
            "All 12 steps completed. Review pending DML changes and commit or rollback as appropriate."
        );

        const $body = $("#finalSummaryBody").empty();

        for (let step = 1; step <= totalSteps; step++) {
            const item = summary[step] || {
                status: "Not executed",
                result: "-"
            };

            const $row = $("<tr>");

            $("<td>").text(step).appendTo($row);
            $("<td>").text(stepNames[step]).appendTo($row);
            $("<td>").text(item.status).appendTo($row);
            $("<td>").text(item.result).appendTo($row);

            $body.append($row);
        }
    }
    function transactionAction(url, action) {
        if (isExecuting || !transactionPending) return;

        if (
            pendingDecisionStep == null ||
            pendingDecisionStep !== currentStep
        ) {
            showGlobalError(
                "Transaction decision is not associated with the current step. " +
                "Please restart after checking the database state."
            );

            showRestartButton();
            return;
        }

        const step = pendingDecisionStep;
        const isCommit = action === "commit";

        const transactionResult = isCommit
            ? "Transaction committed successfully."
            : "Transaction rolled back successfully.";

        isExecuting = true;

        $("#confirmTransaction, #rollbackTransaction, #btnCommit, #btnRollback")
            .prop("disabled", true);

        $("#transactionError").addClass("d-none").text("");
        hideGlobalError();

        $.ajax({
            url: url,
            type: "POST",
            dataType: "json",
            data: {
                __RequestVerificationToken: token()
            }
        })
            .done(function (response) {
                if (!response || response.success !== true) {
                    const message = response && response.message
                        ? response.message
                        : "Transaction operation failed.";

                    $("#transactionError")
                        .removeClass("d-none")
                        .text(message);

                    return;
                }

                updateTransaction(response);

                $("#transactionMessage").text(
                    response.message || transactionResult
                );

                transactionPending = response.transactionPending === true;

                if (isCommit) {
                    hideTransactionModal();
                    pendingDecisionStep = null;

                    // Display the Commit result for the current step.
                    $("#result" + step).text(transactionResult);

                    $("#globalExecutionStatus")
                        .removeClass("d-none alert-danger alert-warning")
                        .addClass("alert-success")
                        .text(transactionResult);

                    if (step < totalSteps) {
                        $("#nextStep" + step)
                            .removeClass("d-none")
                            .prop("disabled", false);
                    } else {
                        completed = true;
                        showFinalSummary();

                        const finalMessage =
                            "All 12 steps completed and the final transaction was committed successfully.";

                        $("#globalExecutionStatus").text(finalMessage);

                        if (
                            window.Swal &&
                            typeof window.Swal.fire === "function"
                        ) {
                            window.Swal.fire({
                                icon: "success",
                                title: "Complete!",
                                text: finalMessage,
                                confirmButtonText: "OK"
                            });
                        }
                    }
                } else {
                    hideTransactionModal();

                    pendingDecisionStep = null;
                    isStopped = true;
                    completed = false;

                    // Display the Rollback result for the current step.
                    $("#result" + step).text(transactionResult);

                    $(".btnExecute, [id^='nextStep'], [id^='btnRetry'], .btnRestartStep")
                        .prop("disabled", true)
                        .addClass("d-none");

                    $("#btnStop, #btnStart").prop("disabled", true);

                    $("#globalExecutionStatus")
                        .removeClass("d-none alert-success")
                        .addClass("alert-warning")
                        .text(
                            response.message ||
                            ("Step " + step +
                                " rolled back. Workflow stopped; no next step will run.")
                        );

                    showRestartButton();
                }
            })
            .fail(function (xhr) {
                const message = getError(xhr);

                $("#transactionError")
                    .removeClass("d-none")
                    .text(message);
            })
            .always(function () {
                isExecuting = false;

                $("#confirmTransaction, #rollbackTransaction")
                    .prop("disabled", !transactionPending);

                updateTransaction({});
            });
    }
    const commitUrl =
        $form.data("commit-url") || "/Brahmastra/Commit";

    const rollbackUrl =
        $form.data("rollback-url") || "/Brahmastra/Rollback";

    $("#confirmTransaction, #btnCommit").on("click", function () {
        transactionAction(commitUrl, "commit");
    });

    $("#rollbackTransaction, #btnRollback").on("click", function () {
        transactionAction(rollbackUrl, "rollback");
    });

    hideLoader();
});