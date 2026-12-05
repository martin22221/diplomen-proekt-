{
    const header = document.querySelector(".site-header");
    const toggle = header.querySelector(".site-nav-toggle");
    const navigation = document.getElementById(toggle.getAttribute("aria-controls"));
    const mobile = window.matchMedia("(width < 64rem)");

    toggle.addEventListener("click", () => {
        const expanded = toggle.getAttribute("aria-expanded") === "true";
        toggle.setAttribute("aria-expanded", String(!expanded));
    });

    header.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && mobile.matches && toggle.getAttribute("aria-expanded") === "true") {
            toggle.setAttribute("aria-expanded", "false");
            toggle.focus();
        }
    });

    mobile.addEventListener("change", (event) => {
        toggle.setAttribute("aria-expanded", "false");

        if (event.matches && navigation.contains(document.activeElement)) {
            toggle.focus();
        }
    });

    header.dataset.menuReady = "";
}
