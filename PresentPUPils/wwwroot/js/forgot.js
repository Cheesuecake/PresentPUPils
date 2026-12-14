
/* =====================================================
   FORGOT PASSWORD: EMAIL VALIDATION + SUCCESS POPUP
   ===================================================== */

document.addEventListener("DOMContentLoaded", function () {

    const resetForm = document.querySelector(".reset-form");
    const resetEmail = document.getElementById("pup-webmail");
    const successPopup = document.getElementById("successPopup");
    const successOkay = document.getElementById("successOkay");


    // EMAIL VALIDATION
    if (resetForm && resetEmail) {

        resetForm.addEventListener("submit", function (event) {

            const email = resetEmail.value.trim();

            resetEmail.classList.remove("invalid");

            if (!email || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {

                event.preventDefault();

                alert("Please enter a valid Email Address.");

                resetEmail.classList.add("invalid");
                resetEmail.focus();

                return;
            }

        });

    }


    // CLOSE SUCCESS POPUP
    if (successOkay && successPopup) {

        successOkay.addEventListener("click", function () {

            successPopup.style.display = "none";

        });

    }


    // CLOSE POPUP USING ESCAPE KEY
    document.addEventListener("keydown", function (event) {

        if (
            event.key === "Escape" &&
            successPopup &&
            successPopup.style.display !== "none"
        ) {

            successPopup.style.display = "none";

        }

    });

});
