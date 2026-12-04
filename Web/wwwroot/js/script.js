// BaccaHub - JavaScript بسيط للوظائف الأساسية فقط

// فتح وإغلاق قائمة الهاتف
const menuButton = document.querySelector(".menu-toggle");
const mainNav = document.querySelector(".main-nav");

if (menuButton && mainNav) {
    const navActions = document.querySelector(".nav-actions");

    function setMenuOpen(open) {
        mainNav.classList.toggle("show", open);
        menuButton.setAttribute("aria-expanded", String(open));
        menuButton.setAttribute("aria-label", open ? "إغلاق القائمة" : "فتح القائمة");
        menuButton.textContent = open ? "✕" : "☰";

        if (!navActions) return;
        if (open) {
            navActions.style.setProperty("--mobile-nav-height", mainNav.getBoundingClientRect().height + "px");
            navActions.classList.add("show");
        } else {
            navActions.classList.remove("show");
        }
    }

    menuButton.addEventListener("click", function () {
        setMenuOpen(!mainNav.classList.contains("show"));
    });

    mainNav.addEventListener("click", function (event) {
        if (!(event.target instanceof Element) || !event.target.closest("a")) return;
        setMenuOpen(false);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key !== "Escape") return;
        setMenuOpen(false);
    });
}


// نماذج تجريبية: تحقق من المدخلات فقط، ولا يتم إرسال بيانات إلى خادم
document.querySelectorAll(".demo-form:not([action])").forEach(function (form) {
    form.addEventListener("submit", function (event) {
        event.preventDefault();

        const message = form.querySelector(".form-message");
        const password = form.querySelector('[name="password"]');
        const confirmPassword = form.querySelector('[name="confirmPassword"]');

        if (password && confirmPassword && password.value !== confirmPassword.value) {
            message.textContent = "كلمتا المرور غير متطابقتين.";
            message.className = "form-message error";
            return;
        }

        message.textContent = "تم التحقق من البيانات تجريبيًا. اربط النموذج بالـ Backend لإتمام العملية.";
        message.className = "form-message success";
    });
});








