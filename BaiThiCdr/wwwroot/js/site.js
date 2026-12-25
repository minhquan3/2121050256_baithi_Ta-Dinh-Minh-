(() => {
    const sidebar = document.getElementById("appSidebar");
    const toggle = document.getElementById("sidebarToggle");
    const backdrop = document.getElementById("sidebarBackdrop");

    if (!sidebar || !toggle || !backdrop) {
        return;
    }

    const mobileViewport = window.matchMedia("(max-width: 991.98px)");

    const setSidebarOpen = (isOpen) => {
        document.body.classList.toggle("sidebar-open", isOpen);
        toggle.setAttribute("aria-expanded", String(isOpen));
        toggle.setAttribute("aria-label", isOpen ? "Đóng menu điều hướng" : "Mở menu điều hướng");
    };

    toggle.addEventListener("click", () => {
        setSidebarOpen(!document.body.classList.contains("sidebar-open"));
    });

    backdrop.addEventListener("click", () => setSidebarOpen(false));

    sidebar.addEventListener("click", (event) => {
        if (mobileViewport.matches && event.target instanceof Element && event.target.closest("a")) {
            setSidebarOpen(false);
        }
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && document.body.classList.contains("sidebar-open")) {
            setSidebarOpen(false);
            toggle.focus();
        }
    });

    mobileViewport.addEventListener("change", (event) => {
        if (!event.matches) {
            setSidebarOpen(false);
        }
    });
})();
