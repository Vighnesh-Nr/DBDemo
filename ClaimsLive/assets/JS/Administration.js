(function () {

    const loader = $("#Loader");

    function showLoader() {
        if (loader.length) loader.show();
    }

    function hideLoader() {
        if (loader.length) loader.hide();
    }

    $(function () {

        hideLoader();

        $(".admin-card").on("click", function (e) {

            if ($(e.target).closest(".btn-axis").length)
                return;

            const url = $(this).data("url");

            if (url) {
                showLoader();
                window.location.href = url;
            }
        });

        $(".btn-axis").on("click", function (e) {

            e.preventDefault();
            e.stopPropagation();

            const url = $(this).closest(".admin-card").data("url");

            if (url) {
                showLoader();
                window.location.href = url;
            }
        });

    });

})();