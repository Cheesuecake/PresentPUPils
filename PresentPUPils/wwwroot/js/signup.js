
document.addEventListener("DOMContentLoaded", function () {

    const signupForm = document.getElementById("signup-form");

    console.log("Signup JS loaded:", !!signupForm);

    if (!signupForm) {
        console.error("ERROR: Signup form not found!");
        return;
    }

    signupForm.addEventListener("submit", function (event) {

        const password = document.getElementById("password").value;
        const confirmPassword = document.getElementById("confirm-password").value;

        // CHECK IF PASSWORDS MATCH
        if (password !== confirmPassword) {
            event.preventDefault();
            alert("Passwords do not match!");
            return;
        }

        // CHECK PUP WEBMAIL
        const webmail = document.getElementById("webmail").value.trim().toLowerCase();

        const pupDomain = "@iskolarngbayan.pup.edu.ph";

        if (!webmail.endsWith(pupDomain)) {
            event.preventDefault();
            alert("Please use your PUP Webmail.");
            return;
        }

        // ALL CHECKS PASSED
        // Allow the form to submit to AccountController.
        console.log("Submitting registration form...");

    });

});
