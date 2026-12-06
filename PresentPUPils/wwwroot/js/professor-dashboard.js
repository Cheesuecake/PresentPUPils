
document.addEventListener("DOMContentLoaded", function () {

    // CLASS SEARCH
    const searchInput = document.querySelector("#class-search");
    const cards = document.querySelectorAll(".class-card");
    const emptyMessage = document.querySelector(".empty-message");

    if (searchInput) {
        searchInput.addEventListener("input", function () {

            const query = this.value.trim().toLowerCase();
            let visibleCards = 0;

            cards.forEach(function (card) {

                const isVisible = card.textContent
                    .toLowerCase()
                    .includes(query);

                card.hidden = !isVisible;

                if (isVisible) {
                    visibleCards++;
                }
            });

            if (emptyMessage) {
                emptyMessage.hidden = visibleCards !== 0;
            }

        });
    }

    // ADD CLASS
    const addClassButton = document.querySelector("#add-class");

    if (addClassButton) {
        addClassButton.addEventListener("click", function () {
            alert("Add Class feature is not connected yet.");
        });
    }

    // DELETE CLASS
    const deleteClassButton = document.querySelector("#delete-class");

    if (deleteClassButton) {
        deleteClassButton.addEventListener("click", function () {
            alert("Delete Class feature is not connected yet.");
        });
    }

    // LOG OUT
    const logoutButton = document.querySelector(".logout");

    if (logoutButton) {
        logoutButton.addEventListener("click", function () {
            alert("Logout feature is not connected yet.");
        });
    }

});
