
document.addEventListener("DOMContentLoaded", function () {

    // Hide message on page load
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

    window.open('', '_self');
    window.close();

    setTimeout(function () {

        if (!window.closed) {
            Swal.fire({
                icon: 'warning',
                title: 'Unable to Close Tab',
                text: 'This browser tab cannot be closed automatically due to browser security restrictions. Please close it manually.',
                confirmButtonText: 'OK'
            });
        }

    }, 300);
}



