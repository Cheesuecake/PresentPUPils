
// FORGOT PASSWORD: PUP Webmail validation + success popup

const PUP_DOMAIN = "@iskolarngbayan.pup.edu.ph";

document.addEventListener("DOMContentLoaded", function () {
    const resetForm = document.querySelector(".reset-form");
    const resetEmail = document.getElementById("pup-webmail");
    const successPopup = document.getElementById("successPopup");
    const successOkay = document.getElementById("successOkay");

    if (resetForm && resetEmail) {
        resetForm.addEventListener("submit", function (event) {
            const email = resetEmail.value.trim().toLowerCase();

            resetEmail.classList.remove("invalid");

            if (email === "") {
                event.preventDefault();
                alert("Please enter your PUP webmail.");
                resetEmail.focus();
                return;
            }

            if (!email.endsWith(PUP_DOMAIN)) {
                event.preventDefault();
                alert("Use your PUP webmail (" + PUP_DOMAIN + ").");
                resetEmail.classList.add("invalid");
                resetEmail.focus();
                return;
            }
        });
    }

    if (successOkay && successPopup) {
        successOkay.addEventListener("click", function () {
            successPopup.style.display = "none";
        });
    }

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && successPopup) {
            successPopup.style.display = "none";
        }
    });
});
