const joinModal = document.getElementById("joinModal");
const classCodeInput = document.getElementById("classCode");

function openJoin() {
    joinModal.style.display = "flex";
    classCodeInput.focus();
}

function closeJoin() {
    joinModal.style.display = "none";
    classCodeInput.value = "";
}

document.getElementById("joinBtn").addEventListener("click", openJoin);
document.getElementById("joinText").addEventListener("click", openJoin);
document.getElementById("cancelJoin").addEventListener("click", closeJoin);

document.getElementById("submitJoin").addEventListener("click", () => {
    const code = classCodeInput.value.trim();
    if (!code) {
        alert("Please enter a class code.");
        return;
    }
    // TODO: connect to backend
    console.log("Joining class:", code);
    closeJoin();
});