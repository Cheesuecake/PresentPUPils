// Shared by the class list and secretary pages
const on = (selector, event, handler) =>
    document.querySelectorAll(selector).forEach(el => el.addEventListener(event, e => handler(el, e)));

on("[data-href]", "click", el => window.location.href = el.dataset.href);
on("[data-open]", "click", el => document.getElementById(el.dataset.open).showModal());
on("[data-close]", "click", el => el.closest("dialog").close());
on("[data-print]", "click", () => window.print());
on("[data-copy]", "click", el => {
    navigator.clipboard.writeText(el.dataset.copy);
    el.textContent = "Copied!";
});
on("form[data-confirm]", "submit", (form, event) => {
    if (!confirm(form.dataset.confirm)) {
        event.preventDefault();
    }
});

// Unlock the attendance dropdowns
on("[data-edit]", "click", () => {
    document.querySelectorAll("select[disabled]").forEach(select => select.disabled = false);
    document.getElementById("saveAttendance").hidden = false;
});

// Search
on("#pageSearch", "input", input => {
    const term = input.value.trim().toLowerCase();
    document.querySelectorAll("[data-search]").forEach(item => {
        const label = item.querySelector("td") || item;
        item.style.display = label.textContent.toLowerCase().includes(term) ? "" : "none";
    });
});
