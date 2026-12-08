
/* =====================================================
   SETTINGS
   ===================================================== */

// PUP Webmail domain
const PUP_DOMAIN = "@iskolarngbayan.pup.edu.ph";
/* =====================================================
   MAIN SITE: PAGES, NAVIGATION, DOTS, ARROWS
   ===================================================== */
const siteView = document.getElementById("siteView");

if (siteView) {
    const pages = siteView.querySelectorAll(".page");
    const navigationLinks = siteView.querySelectorAll(".navigation a");
    const dots = siteView.querySelectorAll(".slider-dots button");
    const arrows = siteView.querySelectorAll(".page-arrow");
    let currentPage = 0;
    // CHANGE PAGE function showPage(pageIndex)

{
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


// NAVIGATION LINKS
navigationLinks.forEach(link => {

        link.addEventListener("click", function (event) {

            event.preventDefault();

            showPage(Number(this.dataset.page));

        });

    });


// SLIDER DOTS
dots.forEach(dot => {

        dot.addEventListener("click", function () {

            showPage(Number(this.dataset.page));

        });

    });


// LEFT AND RIGHT ARROWS
arrows.forEach(arrow => {

        arrow.addEventListener("click", function () {

            if (this.classList.contains("right-arrow")) {
                showPage(currentPage + 1);
            } else {
                showPage(currentPage - 1);
            }

        });

    });
}


/* =====================================================
   CONTACT FORM DEMO
   ===================================================== */

const contactForm = document.getElementById("contactForm");

if (contactForm) {

    contactForm.addEventListener("submit", function (event) {

        event.preventDefault();

        alert("Your message has been submitted!");

        contactForm.reset();

    });
}


/* =====================================================
   SHARED FORM HELPERS
   ===================================================== */

// Shows an error message and highlights the field
function setError(errorBox, message, field) {
    errorBox .textContent = message;

    if (field) {
        field .classList.add("invalid");
        field .focus();
    }
}


// Returns an error message, or "" if the webmail is valid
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


// Remove error styling while typing
function clearOnInput(field, errorBox) {

    field.addEventListener("input", function () {

        field.classList.remove("invalid");

        errorBox.textContent = "";

    });
}


/* =====================================================
   LOG IN
   ===================================================== */

const loginForm = document.getElementById("loginForm");

if (loginForm) {
    const webmail = document.getElementById("webmail");
    const password = document.getElementById("password");
    const loginError = document.getElementById("loginError");

    if (webmail && password && loginError) {

        loginForm.addEventListener("submit", function (event) {

            webmail.classList.remove("invalid");
            password.classList.remove("invalid");

            loginError.textContent = "";

            const emailProblem = checkWebmail(webmail.value);

            if (emailProblem) {

                event.preventDefault();

                setError(loginError, emailProblem, webmail);

                return;

            }

            if (password.value === "") {

                event.preventDefault();

                setError(
                    loginError,
                    "Please enter your password.",
                    password
                );

            }

        });

        clearOnInput(webmail, loginError);
        clearOnInput(password, loginError);
    }
}


/* =====================================================
   SIGN UP
   ===================================================== */

const registerForm = document.getElementById("registerForm");

if (registerForm) {
    const registerEmail = document.getElementById("registerEmail");
    const registerPassword = document.getElementById("registerPassword");
    const confirmPassword = document.getElementById("confirmPassword");
    const registerError = document.getElementById("registerError");

    if (
        registerEmail &&
        registerPassword &&
        confirmPassword &&
        registerError
    ) {

        registerForm.addEventListener("submit", function (event) {

            registerEmail.classList.remove("invalid");
            registerPassword.classList.remove("invalid");
            confirmPassword.classList.remove("invalid");

            registerError.textContent = "";

            const emailProblem = checkWebmail(registerEmail.value);

            if (emailProblem) {

                event.preventDefault();

                setError(registerError, emailProblem, registerEmail);

                return;

            }

            if (registerPassword.value.length < 8) {

                event.preventDefault();

                setError(
                    registerError,
                    "Password must be at least 8 characters.",
                    registerPassword
                );

                return;

            }

            if (registerPassword.value !== confirmPassword.value) {

                event.preventDefault();

                setError(
                    registerError,
                    "Passwords do not match.",
                    confirmPassword
                );

            }

        });

        clearOnInput(registerEmail, registerError);
        clearOnInput(registerPassword, registerError);
        clearOnInput(confirmPassword, registerError);
    }
}


/* =====================================================
   FORGOT PASSWORD + SUCCESS POPUP
   ===================================================== */

const resetForm = document.getElementById("resetForm");

if (resetForm) {
    const resetEmail = document.getElementById("resetEmail");
    const resetError = document.getElementById("resetError");
    const linkModal = document.getElementById("linkModal");
    const okayBtn = document.getElementById("okayBtn");

    if (resetEmail && resetError && linkModal && okayBtn) {
        // FORM SUBMISSION resetForm.addEventListener("submit", function (event) {

            event.preventDefault();

            resetEmail.classList.remove("invalid");

            resetError.textContent = "";

            const emailProblem = checkWebmail(resetEmail.value);

            if (emailProblem) {

                setError(resetError, emailProblem, resetEmail);

                return;

            }

            // DEMO ONLY
            linkModal.hidden = false;

            okayBtn.focus();

        });
        // CLEAR ERROR WHILE TYPING clearOnInput(resetEmail, resetError);
        // CLOSE SUCCESS POPUP function closeModal()

{
    linkModal .hidden = true;
    resetForm .reset();
    resetError .textContent = "";
    resetEmail .classList.remove("invalid");
    // Return to Login page const redirectUrl = okayBtn.dataset.redirect;

    if (redirectUrl) {
        window .location.href = redirectUrl;
    }
}


// OKAY BUTTON
okayBtn.addEventListener("click", closeModal);


// CLOSE USING ESCAPE KEY
document.addEventListener("keydown", function (event) {

            if (event.key === "Escape" && !linkModal.hidden) {

                closeModal();

            }

        });
}
}
