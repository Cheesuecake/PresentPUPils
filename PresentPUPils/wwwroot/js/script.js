// SETTINGS 

const PUP_DOMAIN = "@iskolarngbayan.pup.edu.ph";

// MAIN SITE: PAGES, NAVIGATION, DOTS, ARROWS 

const pages = document.querySelectorAll(".page");
const navigationLinks = document.querySelectorAll(".navigation a");
const dots = document.querySelectorAll(".slider-dots button");
const arrows = document.querySelectorAll(".page-arrow");

let currentPage = 0;

function showPage(pageIndex) {
    if (!pages.length) return;

    currentPage = (pageIndex + pages.length) % pages.length;

    pages.forEach((page, index) => {
        page.classList.toggle("active", index === currentPage);
    });

    navigationLinks.forEach((link, index) => {
        link.classList.toggle("active", index === currentPage);
    });

    dots.forEach(dot => {
        dot.classList.toggle(
            "active",
            Number(dot.dataset.page) === currentPage
        );
    });
}

navigationLinks.forEach(link => {
    link.addEventListener("click", function (event) {
        event.preventDefault();
        showPage(Number(this.dataset.page));
    });
});

dots.forEach(dot => {
    dot.addEventListener("click", function () {
        showPage(Number(this.dataset.page));
    });
});

arrows.forEach(arrow => {
    arrow.addEventListener("click", function () {
        if (this.classList.contains("right-arrow")) {
            showPage(currentPage + 1);
        } else {
            showPage(currentPage - 1);
        }
    });
});

// SIGN UP PLACEHOLDER

const signup = document.querySelector(".signup");

if (signup) {
    signup.addEventListener("click", function (event) {
        event.preventDefault();
    });
}

// CONTACT FORM DEMO 

const contactForm = document.getElementById("contactForm");

if (contactForm) {
    contactForm.addEventListener("submit", function (event) {
        event.preventDefault();
        alert("Your message has been submitted!");
        contactForm.reset();
    });
}

// SHARED FORM HELPERS 

function setError(errorBox, message, field) {
    errorBox.textContent = message;

    if (field) {
        field.classList.add("invalid");
        field.focus();
    }
}

function checkWebmail(value) {
    const email = value.trim().toLowerCase();

    if (email === "") {
        return "Please enter your PUP webmail.";
    }

    if (!email.endsWith(PUP_DOMAIN)) {
        return "Use your PUP webmail (" + PUP_DOMAIN + ").";
    }

    return "";
}

function clearOnInput(field, errorBox) {
    if (!field || !errorBox) return;

    field.addEventListener("input", function () {
        field.classList.remove("invalid");
        errorBox.textContent = "";
    });
}

// LOG IN 

const loginForm = document.getElementById("loginForm");

if (loginForm) {
    const webmail = document.getElementById("webmail");
    const password = document.getElementById("password");
    const loginError = document.getElementById("loginError");

    loginForm.addEventListener("submit", function (event) {
        event.preventDefault();

        webmail.classList.remove("invalid");
        password.classList.remove("invalid");
        loginError.textContent = "";

        const emailProblem = checkWebmail(webmail.value);

        if (emailProblem) {
            setError(loginError, emailProblem, webmail);
            return;
        }

        if (password.value === "") {
            setError(loginError, "Please enter your password.", password);
            return;
        }

        
        alert("Logged in successfully!");
        loginForm.reset();
    });

    clearOnInput(webmail, loginError);
    clearOnInput(password, loginError);
}

  // FORGOT PASSWORD + POPUP
   
const resetForm = document.getElementById("resetForm");

if (resetForm) {
    const resetEmail = document.getElementById("resetEmail");
    const resetError = document.getElementById("resetError");
    const linkModal = document.getElementById("linkModal");
    const okayBtn = document.getElementById("okayBtn");

    resetForm.addEventListener("submit", function (event) {
        event.preventDefault();

        resetEmail.classList.remove("invalid");
        resetError.textContent = "";

        const emailProblem = checkWebmail(resetEmail.value);

        if (emailProblem) {
            setError(resetError, emailProblem, resetEmail);
            return;
        }

        // DEMO ONLY: replace with actual password reset request
        linkModal.hidden = false;
        okayBtn.focus();
    });

    clearOnInput(resetEmail, resetError);

    function closeModal() {
        linkModal.hidden = true;
        resetForm.reset();
        window.location.href = "/Account/Login";
    }

    okayBtn.addEventListener("click", closeModal);

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && !linkModal.hidden) {
            closeModal();
        }
    });
}
