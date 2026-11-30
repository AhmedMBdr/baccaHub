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

// البحث والتصفية في صفحة الكورسات
const searchInput = document.querySelector("#courseSearch");
const categorySelect = document.querySelector("#courseCategory");
const courseCards = document.querySelectorAll("#courseList .course-card");
const noCourses = document.querySelector("#noCourses");

function filterCourses() {
    if (!searchInput || !categorySelect) return;

    const searchText = searchInput.value.trim().toLowerCase();
    const selectedCategory = categorySelect.value;
    let visibleCount = 0;

    courseCards.forEach(function (card) {
        const title = card.dataset.title.toLowerCase();
        const category = card.dataset.category;
        const matchesText = title.includes(searchText);
        const matchesCategory = selectedCategory === "all" || category === selectedCategory;
        const isVisible = matchesText && matchesCategory;

        card.hidden = !isVisible;
        if (isVisible) visibleCount++;
    });

    if (noCourses) noCourses.hidden = visibleCount !== 0;
}

if (searchInput) searchInput.addEventListener("input", filterCourses);
if (categorySelect) categorySelect.addEventListener("change", filterCourses);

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








