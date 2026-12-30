document.addEventListener('DOMContentLoaded', function () {

    const error = document.getElementById("errorMessage");
    if (error && error.value) {
        alert(error.value);
    }

    const passwordInput = document.getElementById("password");
    const toggleIcon = document.getElementById("toggleIcon");

    if (toggleIcon && passwordInput) {
        toggleIcon.addEventListener("click", function () {
            passwordInput.type =
                passwordInput.type === "password" ? "text" : "password";
        });
    }

    const inputs = document.querySelectorAll('.input');

    function addcl() {
        const parent = this.parentNode.parentNode;
        parent.classList.add("focus");
    }

    function remcl() {
        const parent = this.parentNode.parentNode;

        if (this.value === "") {
            parent.classList.remove("focus");
        }
    }

    inputs.forEach(input => {
        input.addEventListener('focus', addcl);
        input.addEventListener('blur', remcl);
    });
});