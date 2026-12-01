// BaccaHub - JavaScript بسيط للوظائف الأساسية فقط

// فتح وإغلاق قائمة الهاتف
const menuButton = document.querySelector(".menu-toggle");
const mainNav = document.querySelector(".main-nav");

if (menuButton && mainNav) {
    menuButton.addEventListener("click", function () {
        const isOpen = mainNav.classList.toggle("show");
        menuButton.setAttribute("aria-expanded", isOpen);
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








