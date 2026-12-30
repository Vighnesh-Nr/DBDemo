document.addEventListener("DOMContentLoaded", function () {

    const msg = document.getElementById("closeMessage");

    if (msg) {
        msg.style.display = "none";
    }

    const btn = document.getElementById("btnCloseTab");

    if (btn) {
        btn.addEventListener("click", closeCurrentTab);
    }

});


function closeCurrentTab() {

    /*
     * SUCCESS
     *
     * If this page was opened from another tab/window,
     * redirect the original window to Login/Index
     * and close this current tab.
     */

    if (window.opener && !window.opener.closed) {

        // Redirect original Login window
        window.opener.location.href = "/Login/Index";

        // Close current tab
        window.close();

        return;
    }


    /*
     * If there is no opener, browser security may
     * prevent window.close().
     *
     * In that case show SweetAlert and redirect
     * this page to Login/Index.
     */

    Swal.fire({
        icon: "warning",
        title: "Unable to Close Tab",
        text: "This browser tab cannot be closed automatically. You will be redirected to Login.",
        confirmButtonText: "OK"
    }).then(function () {

        window.location.replace("/Login/Index");

    });

}