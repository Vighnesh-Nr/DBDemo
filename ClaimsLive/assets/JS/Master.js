var isRedirecting = false;
var isLoading = false;

const logoutUrl = $("#logoutUrl").val();




//=========================================================
// SWEET ALERT
//=========================================================
function showAlert(type, title, message, redirectUrl = null) {

    Swal.fire({
        icon: type,
        title: title,
        text: message,
        confirmButtonText: "OK",
        allowOutsideClick: false,
        allowEscapeKey: false
    }).then(function () {

        if (redirectUrl) {
            window.location.href = redirectUrl;
        }

    });
}

//=========================================================
// BACK BUTTON HANDLER
//=========================================================
if (typeof logoutUrl !== "undefined" &&
    window.history &&
    window.history.pushState) {

    // Prevent going back to the previous page
    window.history.pushState(null, null, window.location.href);

    window.addEventListener("popstate", function () {

        // Push the current page again
        window.history.pushState(null, null, window.location.href);

        // Redirect to logout
        window.location.replace(logoutUrl);

    });
}



$(function () {

    $(".close").on("click", function () {
        $("#post").hide();
    });

 

});
//=========================================================
// SESSION HANDLE
//=========================================================
$(document).ajaxSuccess(function (event, xhr) {

    var res = xhr.responseJSON;

    if (!res)
        return;

    if (res.sessionExpired === true) {

   
            window.location.href = "/Login/LogOut?status=" + res.status;

     
    }

});