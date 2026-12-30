
document.addEventListener("DOMContentLoaded", function () {

    initializeSpotForms();
    initializeSpotTable();

});


// 1. Create and Edit Modal Forms

function initializeSpotForms() {

    const forms = document.querySelectorAll(
        ".m3-page [data-spot-modal-form]"
    );

    forms.forEach(function (form) {

        const dialog = form.closest("dialog");

        const errorBox = form.querySelector(
            "[data-spot-error]"
        );

        const submitButton = form.querySelector(
            'button[type="submit"]'
        );

        const closeButtons = form.querySelectorAll(
            "[data-m3-close]"
        );

        if (!dialog || !errorBox || !submitButton) return;

        const originalText = submitButton.textContent.trim();

        let isSubmitting = false;


        function showError(message) {

            errorBox.textContent = message;
            errorBox.hidden = false;

        }


        function clearError() {

            errorBox.textContent = "";
            errorBox.hidden = true;

        }


        function setBusy(busy) {

            isSubmitting = busy;
            if (busy) dialog.setAttribute("aria-busy", "true");
            else dialog.removeAttribute("aria-busy");

            submitButton.disabled = busy;

            submitButton.textContent = busy
                ? "Saving..."
                : originalText;

            closeButtons.forEach(function (button) {

                button.disabled = busy;

            });

        }


        form.addEventListener("submit", async function (event) {

            event.preventDefault();

            if (isSubmitting) {
                return;
            }

            clearError();

            if (!form.checkValidity()) {

                form.reportValidity();
                return;

            }

            setBusy(true);

            let saved = false;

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

                }
                else {

                    showError(
                        result.message ||
                        "Unable to save parking spot."
                    );

                }

            }
            catch (error) {

                showError(
                    "Unable to confirm the result. " +
                    "Refresh the parking spot list before trying again."
                );

            }
            finally {

                if (!saved) {

                    setBusy(false);

                }

            }

        });


        // Prevent Escape while saving

        dialog.addEventListener("cancel", function (event) {

            if (isSubmitting) {

                event.preventDefault();

            }

        });


        // Prevent backdrop click while saving

        dialog.addEventListener("click", function (event) {

            if (isSubmitting && event.target === dialog) {

                event.stopPropagation();

            }

        });


        // Reset form after closing

        dialog.addEventListener("close", function () {

            if (!isSubmitting) {

                form.reset();

                clearError();

            }

        });

    });

}


// 2. Parking Spot Search and Filters

function initializeSpotTable() {

    const section = document.querySelector(
        ".m3-page [data-spot-table]"
    );

    if (!section) {
        return;
    }

    const page = section.closest(".m3-page");

    const typeFilter = section.querySelector(
        "[data-spot-type]"
    );

    const statusFilter = section.querySelector(
        "[data-spot-status]"
    );

    const floorFilter = section.querySelector(
        "[data-spot-floor]"
    );

    const countLabel = section.querySelector(
        "[data-spot-count]"
    );

    const emptyRow = section.querySelector(
        "[data-spot-empty]"
    );

    const rows = Array.from(
        section.querySelectorAll("[data-spot-row].parking-slot")
    );


    // Availability by Type buttons

    const typeCards = page.querySelectorAll(
        "[data-spot-type-card]"
    );

    const resetTypeButton = page.querySelector(
        "[data-spot-type-reset]"
    );


    // Highlight selected parking type

    function updateTypeCards() {

        typeCards.forEach(function (card) {

            const cardType = card.dataset.spotTypeCard;

            const isSelected =
                cardType === typeFilter.value;

            card.classList.toggle(
                "is-selected",
                isSelected
            );

            card.setAttribute(
                "aria-pressed",
                String(isSelected)
            );

        });

    }


    // Filter parking spot table

    function filterTable() {

        const selectedType = typeFilter.value;

        const selectedStatus = statusFilter.value;
        const selectedFloor = floorFilter ? floorFilter.value : "";

        let visibleCount = 0;


        rows.forEach(function (row) {

            const rowType = row.dataset.type;

            const rowStatus = row.dataset.status;
            const floorName = row.closest("[data-floor-name]")
                ?.dataset.floorName || "";


            const matchesType =
                selectedType === "" ||
                rowType === selectedType;

            const matchesStatus =
                selectedStatus === "" ||
                rowStatus === selectedStatus;
            const matchesFloor =
                selectedFloor === "" ||
                floorName === selectedFloor;


            const isVisible =
                matchesType &&
                matchesStatus &&
                matchesFloor;


            row.hidden = !isVisible;


            if (isVisible) {

                visibleCount++;

                const numberCell = row.querySelector(
                    "[data-spot-number]"
                );

                if (numberCell) {
                    numberCell.textContent = String(
                        visibleCount
                    ).padStart(2, "0");
                }

            }

        });


        const isFiltered =
            selectedType !== "" ||
            selectedStatus !== "" ||
            selectedFloor !== "";

        section.querySelectorAll("[data-floor-name]").forEach(floor => {
            const matchesFloor = selectedFloor === "" ||
                floor.dataset.floorName === selectedFloor;
            floor.hidden = !matchesFloor;

            floor.querySelectorAll("[data-zone-name]").forEach(zone => {
                const visibleSlots = Array.from(zone.querySelectorAll("[data-spot-row].parking-slot"))
                    .some(slot => !slot.hidden);
                zone.hidden = !visibleSlots;
            });
        });


        const noun = rows.length === 1
            ? "parking spot"
            : "parking spots";


        if (isFiltered) {

            countLabel.textContent =
                `Showing ${visibleCount} of ${rows.length} ${noun}`;

        }
        else {

            countLabel.textContent =
                `Showing ${rows.length} ${noun}`;

        }


        emptyRow.hidden = visibleCount !== 0;

        updateTypeCards();

    }


    // Type dropdown

    typeFilter.addEventListener(
        "change",
        filterTable
    );


    // Status dropdown

    statusFilter.addEventListener(
        "change",
        filterTable
    );

    floorFilter?.addEventListener(
        "change",
        filterTable
    );


    // Clickable parking type rows

    typeCards.forEach(function (card) {

        card.addEventListener("click", function () {

            const selectedType =
                card.dataset.spotTypeCard;

            if (typeFilter.value === selectedType) {

                typeFilter.value = "";

            }
            else {

                typeFilter.value = selectedType;

            }

            filterTable();

        });

    });


    // Reset parking type filter

    if (resetTypeButton) {

        resetTypeButton.addEventListener(
            "click",
            function () {

                typeFilter.value = "";

                filterTable();

            }
        );

    }

    filterTable();


    // Initial display

    filterTable();

}
