// Menus that open with a button: every button marked with data-menu-button.
// The script only changes aria-expanded on the button. site.css shows the panel next to a button
// that has aria-expanded="true".
(function () {
    document.querySelectorAll("[data-menu-button]").forEach(function (button) {
        const panel = document.getElementById(button.getAttribute("aria-controls"));

        function isOpen() {
            return button.getAttribute("aria-expanded") === "true";
        }

        function setOpen(open) {
            button.setAttribute("aria-expanded", open ? "true" : "false");
        }

        button.addEventListener("click", function () {
            setOpen(!isOpen());
        });

        // A click outside the button and the panel closes the menu.
        document.addEventListener("click", function (event) {
            if (!button.contains(event.target) && !panel.contains(event.target)) {
                setOpen(false);
            }
        });

        // Escape closes the menu, and the focus goes back to the button.
        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && isOpen()) {
                setOpen(false);
                button.focus();
            }
        });
    });
})();
