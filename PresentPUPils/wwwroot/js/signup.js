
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

        const email = document.getElementById("webmail").value.trim();

        // CHECK IF EMAIL IS VALID
        if (!email || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
            event.preventDefault();
            alert("Please enter a valid Email Address.");
            return;
        }

        // CHECK IF PASSWORDS MATCH
        if (password !== confirmPassword) {
            event.preventDefault();
            alert("Passwords do not match!");
            return;
        }

        // ALL CHECKS PASSED
        // Allow the form to submit to AccountController.
        console.log("Submitting registration form...");

    });

});
