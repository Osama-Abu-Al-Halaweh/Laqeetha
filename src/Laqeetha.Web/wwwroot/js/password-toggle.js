// Shows and hides a password (login and registration pages).
// It works for every button marked with data-password-toggle (Views/Shared/_PasswordToggle.cshtml).
// The button and its input are in the same <div class="password-field">.
(function () {
    document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
        const input = button.parentElement.querySelector("input");

        function setVisible(visible) {
            input.type = visible ? "text" : "password";
            button.setAttribute("aria-label", visible ? "Hide password" : "Show password");
            button.classList.toggle("password-shown", visible); // site.css changes the icon
        }

        button.addEventListener("click", function () {
            setVisible(input.type === "password");
        });

        // The password is always hidden again when the form is sent.
        button.form.addEventListener("submit", function () {
            setVisible(false);
        });
    });
})();
