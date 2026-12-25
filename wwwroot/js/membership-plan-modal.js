document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".mp-page");

    if (!page) return;

    let selectedType = "all";
    let selectedView = "cards";

    const search = page.querySelector("[data-mp-search]");
    const statusFilter = page.querySelector("[data-mp-status-filter]");

    const cards = page.querySelector("[data-mp-cards]");
    const table = page.querySelector("[data-mp-table]");

    const empty = page.querySelector("[data-mp-empty]");
    const count = page.querySelector("[data-mp-count]");

    const items = page.querySelectorAll("[data-mp-item]");

    function applyFilters() {

        const keyword = search.value.trim().toLowerCase();
        const status = statusFilter.value;

        let visibleCount = 0;

        items.forEach(function (item) {

            const name = item.dataset.name.toLowerCase();
            const type = item.dataset.type;
            const itemStatus = item.dataset.status;

            const matchesName = name.includes(keyword);

            const matchesType =
                selectedType === "all" ||
                type === selectedType;

            const matchesStatus =
                status === "all" ||
                status === itemStatus;

            const visible =
                matchesName &&
                matchesType &&
                matchesStatus;

            item.hidden = !visible;

            if (visible && cards.contains(item)) {
                visibleCount++;
            }
        });

        cards.hidden = selectedView !== "cards";
        table.hidden = selectedView !== "table";

        empty.hidden = visibleCount !== 0;

        if (visibleCount === 0) {
            cards.hidden = true;
            table.hidden = true;
        }

        count.textContent =
            `Showing ${visibleCount} of ${items.length / 2} membership plans`;
    }

    page.querySelectorAll("[data-mp-type]")
        .forEach(function (button) {

            button.addEventListener("click", function () {

                selectedType = button.dataset.mpType;

                page.querySelectorAll("[data-mp-type]")
                    .forEach(x =>
                        x.classList.remove("selected"));

                button.classList.add("selected");

                applyFilters();
            });
        });

    page.querySelectorAll("[data-mp-view]")
        .forEach(function (button) {

            button.addEventListener("click", function () {

                selectedView = button.dataset.mpView;

                page.querySelectorAll("[data-mp-view]")
                    .forEach(x =>
                        x.classList.remove("selected"));

                button.classList.add("selected");

                applyFilters();
            });
        });

    search.addEventListener("input", applyFilters);

    statusFilter.addEventListener("change", applyFilters);

    applyFilters();

    // Create and Edit Modals

    page.querySelectorAll("[data-mp-form]")
        .forEach(function (form) {

            const dialog = form.closest("dialog");

            const typeValue =
                form.querySelector("[data-mp-type-value]");

            const durationValue =
                form.querySelector("[data-mp-duration-value]");

            const errorBox =
                form.querySelector("[data-mp-error]");

            const submitButton =
                form.querySelector("[type='submit']");

            const closeButtons =
                dialog.querySelectorAll("[data-m3-close]");

            const originalText = submitButton.textContent;

            let isSubmitting = false;

            form.querySelectorAll("[data-mp-pick-type]")
                .forEach(function (button) {

                    button.addEventListener("click", function () {

                        typeValue.value =
                            button.dataset.mpPickType;

                        form.querySelectorAll("[data-mp-pick-type]")
                            .forEach(x =>
                                x.classList.remove("selected"));

                        button.classList.add("selected");
                    });
                });

            form.querySelectorAll("[data-mp-pick-duration]")
                .forEach(function (button) {

                    button.addEventListener("click", function () {

                        durationValue.value =
                            button.dataset.mpPickDuration;

                        form.querySelectorAll("[data-mp-pick-duration]")
                            .forEach(x =>
                                x.classList.remove("selected"));

                        button.classList.add("selected");
                    });
                });

            form.addEventListener("submit", async function (event) {

                event.preventDefault();

                if (isSubmitting) return;

                if (!form.checkValidity()) {
                    form.reportValidity();
                    return;
                }

                errorBox.hidden = true;

                isSubmitting = true;
                dialog.setAttribute("aria-busy", "true");
                let saved = false;

                submitButton.disabled = true;
                submitButton.textContent = "Saving...";

                closeButtons.forEach(x => x.disabled = true);

                try {

                    const response = await fetch(form.action, {
                        method: "POST",

                        body: new FormData(form),

                        headers: {
                            "X-Requested-With": "XMLHttpRequest"
                        }
                    });

                    if (!response.ok || response.redirected) {
                        throw new Error("Request failed.");
                    }

                    const result = await response.json();

                    if (result.success === true) {

                        saved = true;
                        window.location.reload();
                        return;
                    }

                    errorBox.textContent =
                        result.message || "Unable to save membership plan.";

                    errorBox.hidden = false;

                } catch {

                    errorBox.textContent =
                        "Unable to confirm the result. Refresh the page before trying again.";

                    errorBox.hidden = false;

                } finally {

                    if (!saved) {
                    isSubmitting = false;
                    dialog.removeAttribute("aria-busy");

                    submitButton.disabled = false;
                    submitButton.textContent = originalText;

                    closeButtons.forEach(x => x.disabled = false);
                    }
                }
            });

            dialog.addEventListener("cancel", function (event) {

                if (isSubmitting) {
                    event.preventDefault();
                }
            });

            dialog.addEventListener("close", function () {

                if (isSubmitting) return;

                form.reset();

                errorBox.hidden = true;

                form.querySelectorAll("[data-mp-pick-type]")
                    .forEach(function (button) {

                        button.classList.toggle(
                            "selected",
                            button.dataset.mpPickType === typeValue.value
                        );
                    });

                form.querySelectorAll("[data-mp-pick-duration]")
                    .forEach(function (button) {

                        button.classList.toggle(
                            "selected",
                            button.dataset.mpPickDuration === durationValue.value
                        );
                    });
            });
        });
});