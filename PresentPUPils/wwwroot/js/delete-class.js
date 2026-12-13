
document.addEventListener("DOMContentLoaded", function () {
    const openButton = document.getElementById("delete-class");
    const modal = document.getElementById("delete-class-modal");

    const searchScreen = document.getElementById("delete-class-search-screen");
    const confirmScreen = document.getElementById("delete-class-confirm-screen");
    const successScreen = document.getElementById("delete-class-success-screen");

    const cancelButton = document.getElementById("delete-class-cancel");
    const backButton = document.getElementById("delete-class-back");
    const noButton = document.getElementById("delete-class-no");
    const yesButton = document.getElementById("delete-class-yes");
    const okayButton = document.getElementById("delete-class-okay");

    const searchInput = document.getElementById("delete-class-search");
    const results = document.getElementById("delete-class-results");
    const noResults = document.getElementById("delete-class-no-results");

    const removeButton = document.getElementById("delete-class-remove");
    const deleteForm = document.getElementById("delete-class-form");
    const classCodeInput = document.getElementById("delete-class-code");
    const selectedName = document.getElementById("delete-class-selected-name");

    if (!modal || !searchScreen || !confirmScreen || !searchInput ||
        !results || !noResults || !removeButton || !deleteForm ||
        !classCodeInput) {
        return;
    }

    let selectedItem = null;

    function showSearchScreen() {
        searchScreen.hidden = false;
        confirmScreen.hidden = true;

        searchInput.focus();
    }

    function closeModal() {
        modal.classList.remove("show");
        modal.setAttribute("aria-hidden", "true");

        searchScreen.hidden = true;
        confirmScreen.hidden = true;

        searchInput.value = "";
        classCodeInput.value = "";
        removeButton.disabled = true;
        selectedItem = null;

        results.querySelectorAll(".delete-class-item").forEach(function (item) {
            item.classList.remove("selected");
            item.hidden = false;
        });

        noResults.hidden = true;
    }

    // OPEN SEARCH SCREEN
    if (openButton) {
        openButton.addEventListener("click", function () {
            modal.classList.add("show");
            modal.setAttribute("aria-hidden", "false");

            showSearchScreen();
            searchInput.value = "";
        });
    }

    // CANCEL
    if (cancelButton) {
        cancelButton.addEventListener("click", closeModal);
    }

    // CLOSE WHEN CLICKING OUTSIDE
    modal.addEventListener("click", function (event) {
        if (event.target === modal) {
            closeModal();
        }
    });

    // SEARCH CLASSES
    searchInput.addEventListener("input", function () {
        const searchValue = searchInput.value.toLowerCase().trim();
        const items = results.querySelectorAll(".delete-class-item");
        let visibleCount = 0;

        items.forEach(function (item) {
            const matches = (item.textContent || "")
                .toLowerCase()
                .includes(searchValue);

            item.hidden = !matches;

            if (matches) visibleCount++;
        });

        if (selectedItem && selectedItem.hidden) {
            selectedItem.classList.remove("selected");
            selectedItem = null;
            classCodeInput.value = "";
            removeButton.disabled = true;
        }

        noResults.hidden = visibleCount > 0;
    });

    // SELECT A CLASS
    results.addEventListener("click", function (event) {
        if (!(event.target instanceof Element)) return;

        const item = event.target.closest(".delete-class-item");

        if (!item) return;

        if (selectedItem) {
            selectedItem.classList.remove("selected");
        }

        selectedItem = item;
        selectedItem.classList.add("selected");

        classCodeInput.value = item.dataset.code || "";
        removeButton.disabled = !classCodeInput.value;
    });

    // SHOW CUSTOM CONFIRMATION
    removeButton.addEventListener("click", function () {
        if (!classCodeInput.value || !selectedItem) {
            return;
        }

        selectedName.textContent = selectedItem.dataset.name || "";

        searchScreen.hidden = true;
        confirmScreen.hidden = false;
    });

    // RETURN TO SEARCH
    function returnToSearch() {
        confirmScreen.hidden = true;
        searchScreen.hidden = false;
    }

    if (backButton) {
        backButton.addEventListener("click", returnToSearch);
    }

    if (noButton) {
        noButton.addEventListener("click", returnToSearch);
    }

    // CONFIRM DELETION
    if (yesButton) {
        yesButton.addEventListener("click", function () {
            if (classCodeInput.value) {
                deleteForm.requestSubmit();
            }
        });
    }

    // CLOSE SUCCESS POPUP
    if (okayButton) {
        okayButton.addEventListener("click", closeModal);
    }

    // CLOSE WITH ESCAPE
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && modal.classList.contains("show")) {
            closeModal();
        }
    });

    // SHOW SUCCESS SCREEN AFTER REDIRECT
    if (successScreen) {
        modal.classList.add("show");
        modal.setAttribute("aria-hidden", "false");
        searchScreen.hidden = true;
        confirmScreen.hidden = true;
    }
});
