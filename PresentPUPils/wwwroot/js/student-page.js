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

// SELECT A CLASS CARD
let selectedCard = null;
const cards = document.querySelectorAll(".class-card");

function selectCard(card) {
    cards.forEach(c => c.classList.remove("selected"));
    card.classList.add("selected");
    selectedCard = card;
}

cards.forEach(card => {
    card.addEventListener("click", () => selectCard(card));
    card.addEventListener("keydown", event => {
        if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            selectCard(card);
        }
    });
});

// UNENROLL
function unenroll() {
    if (!selectedCard) {
        alert("Please click a class first.");
        return;
    }
    if (!confirm("Unenroll from " + selectedCard.dataset.className + "?")) {
        return;
    }
    document.getElementById("unenrollClassId").value = selectedCard.dataset.classId;
    document.getElementById("unenrollForm").submit();
}

document.getElementById("unenrollBtn").addEventListener("click", unenroll);
document.getElementById("unenrollText").addEventListener("click", unenroll);
// The trash icon sits on top of the button
document.querySelector(".student-page .delete").addEventListener("click", unenroll);
document.querySelector(".student-page .plus").addEventListener("click", openJoin);

// SEARCH
document.getElementById("classSearch").addEventListener("input", event => {
    const term = event.target.value.trim().toLowerCase();
    cards.forEach(card => {
        card.hidden = !card.textContent.toLowerCase().includes(term);
    });
});
