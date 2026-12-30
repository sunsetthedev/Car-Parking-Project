/* ==================================================
   SMARTPARK
   Member 3 - JavaScript V2
   ================================================== */


/* ==================================================
   01. Confirmation Dialogs
   ================================================== */

document.addEventListener("click", function (event) {

    // Open Dialog

    const openButton = event.target.closest(
        ".m3-page [data-m3-open]"
    );

    if (openButton) {

        const dialogId = openButton.dataset.m3Open;

        const dialog = document.getElementById(dialogId);

        if (
            dialog instanceof HTMLDialogElement &&
            openButton.closest(".m3-page").contains(dialog) &&
            !dialog.open
        ) {
            dialog.showModal();

            if (openButton.dataset.createOwned === "true") {
                const ownedType =
                    dialog.querySelector("#createSpotType");
                if (ownedType) ownedType.value = "3";
            }
        }

        return;
    }


    // Close Dialog

    const closeButton = event.target.closest(
        ".m3-page [data-m3-close]"
    );

    if (closeButton) {

        const dialog = closeButton.closest(".m3-dialog");

        if (
            dialog instanceof HTMLDialogElement &&
            dialog.open &&
            dialog.getAttribute("aria-busy") !== "true"
        ) {
            dialog.close();
        }

        return;
    }


    // Close Dialog When Clicking Outside

    const dialog = event.target;

    if (
        dialog instanceof HTMLDialogElement &&
        dialog.matches(".m3-page .m3-dialog") &&
        dialog.open
    ) {

        const rect = dialog.getBoundingClientRect();

        const isOutside =
            event.clientX < rect.left ||
            event.clientX > rect.right ||
            event.clientY < rect.top ||
            event.clientY > rect.bottom;

        if (isOutside) {
            dialog.close();
        }
    }

});


/* ==================================================
   02. Initialize Search and Filter
   ================================================== */

function initializeMember3Tables() {

    const tableSections = document.querySelectorAll(
        ".m3-page [data-m3-table-section]"
    );

    tableSections.forEach(function (section) {

        const searchInput = section.querySelector(
            "[data-m3-search]"
        );

        const statusFilter = section.querySelector(
            "[data-m3-filter]"
        );

        const recordCount = section.querySelector(
            "[data-m3-count]"
        );

        const emptyRow = section.querySelector(
            "[data-m3-empty]"
        );

        const rows = section.querySelectorAll(
            "[data-m3-row]"
        );

        const singularName =
            section.dataset.m3Singular || "record";

        const pluralName =
            section.dataset.m3Plural || "records";


        /* ==========================================
           03. Search and Filter Function
           ========================================== */

        function filterTable() {

            const searchText = searchInput
                ? searchInput.value.trim().toLowerCase()
                : "";

            const selectedStatus = statusFilter
                ? statusFilter.value.toLowerCase()
                : "all";

            let visibleCount = 0;


            rows.forEach(function (row) {

                const rowName =
                    (row.dataset.m3Name || "")
                        .toLowerCase();

                const rowStatus =
                    (row.dataset.m3Status || "")
                        .toLowerCase();


                // Search by Name

                const matchesSearch =
                    rowName.includes(searchText);


                // Filter by Status

                const matchesStatus =
                    selectedStatus === "all" ||
                    rowStatus === selectedStatus;


                // Show or Hide Row

                const isVisible =
                    matchesSearch && matchesStatus;

                row.hidden = !isVisible;


                // Count Visible Records

                if (isVisible) {

                    visibleCount++;


                    // Update Row Number

                    const rowNumber = row.querySelector(
                        "[data-m3-row-number]"
                    );

                    if (rowNumber) {

                        rowNumber.textContent =
                            String(visibleCount)
                                .padStart(2, "0");
                    }
                }

            });


            /* ======================================
               04. Update Record Count
               ====================================== */

            if (recordCount) {

                const recordName = rows.length === 1
                    ? singularName
                    : pluralName;

                if (visibleCount === rows.length) {

                    recordCount.textContent =
                        `Showing ${visibleCount} ${recordName}`;

                } else {

                    recordCount.textContent =
                        `Showing ${visibleCount} of ${rows.length} ${recordName}`;
                }
            }


            /* ======================================
               05. Empty Search Result
               ====================================== */

            if (emptyRow) {

                emptyRow.hidden = visibleCount !== 0;

                const emptyTitle = emptyRow.querySelector(
                    "[data-m3-empty-title]"
                );

                const emptyDescription = emptyRow.querySelector(
                    "[data-m3-empty-description]"
                );

                if (emptyTitle) {

                    emptyTitle.textContent =
                        rows.length === 0
                            ? `No ${pluralName} found`
                            : "No matching results";
                }

                if (emptyDescription) {

                    emptyDescription.textContent =
                        rows.length === 0
                            ? `No ${pluralName} have been added yet.`
                            : "Try a different search or status filter.";
                }
            }

        }


        /* ==========================================
           06. Search Event
           ========================================== */

        if (searchInput) {

            searchInput.addEventListener(
                "input",
                filterTable
            );
        }


        /* ==========================================
           07. Status Filter Event
           ========================================== */

        if (statusFilter) {

            statusFilter.addEventListener(
                "change",
                filterTable
            );
        }


        /* ==========================================
           08. Initial Table Display
           ========================================== */

        filterTable();

    });

}


/* ==================================================
   09. Initialize When Page Is Ready
   ================================================== */

if (document.readyState === "loading") {

    document.addEventListener(
        "DOMContentLoaded",
        initializeMember3Tables
    );

} else {

    initializeMember3Tables();

}


/* ==================================================
   END - SMARTPARK MEMBER 3 JAVASCRIPT
   ================================================== */