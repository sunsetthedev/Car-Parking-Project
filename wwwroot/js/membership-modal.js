document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".mm-page");

    if (!page) {
        return;
    }

    // ========================================
    // ELEMENTS
    // ========================================

    const rows = Array.from(
        page.querySelectorAll("[data-mm-row]")
    );

    const searchInput =
        page.querySelector("[data-mm-search]");

    const typeFilter =
        page.querySelector("[data-mm-type]");

    const statusFilter =
        page.querySelector("[data-mm-status]");

    const pageSizeSelect =
        page.querySelector("[data-mm-size]");

    const emptyRow =
        page.querySelector("[data-mm-empty]");

    const countText =
        page.querySelector("[data-mm-count]");

    const pageNumbers =
        page.querySelector("[data-mm-pages]");

    const prevButton =
        page.querySelector("[data-mm-prev]");

    const nextButton =
        page.querySelector("[data-mm-next]");

    const resetButton =
        page.querySelector("[data-mm-reset]");

    const summaryCards =
        page.querySelectorAll("[data-mm-quick]");

    let currentPage = 1;

    // ========================================
    // SEARCH AND FILTER
    // ========================================

    function getFilteredRows() {

        const search =
            searchInput.value.trim().toLowerCase();

        const selectedType =
            typeFilter.value;

        const selectedStatus =
            statusFilter.value;

        return rows.filter(function (row) {

            const name =
                (row.dataset.mmName || "").toLowerCase();

            const type =
                row.dataset.mmType;

            const status =
                row.dataset.mmStatus;

            const matchesSearch =
                name.includes(search);

            const matchesType =
                selectedType === "all" ||
                selectedType === type;

            let matchesStatus;

            if (selectedStatus === "current-active") {

                matchesStatus =
                    row.dataset.mmCurrentActive === "true";

            } else {

                matchesStatus =
                    selectedStatus === "all" ||
                    selectedStatus === status;
            }

            return matchesSearch &&
                matchesType &&
                matchesStatus;
        });
    }

    // ========================================
    // DISPLAY TABLE
    // ========================================

    function renderTable() {

        const filteredRows =
            getFilteredRows();

        const pageSize =
            Number(pageSizeSelect.value);

        const totalRecords =
            filteredRows.length;

        const totalPages = Math.max(
            1,
            Math.ceil(totalRecords / pageSize)
        );

        if (currentPage > totalPages) {
            currentPage = totalPages;
        }

        const start =
            (currentPage - 1) * pageSize;

        const end =
            start + pageSize;

        // Hide all rows

        rows.forEach(function (row) {
            row.hidden = true;
        });

        // Show current page rows

        filteredRows
            .slice(start, end)
            .forEach(function (row) {
                row.hidden = false;
            });

        // Empty state

        emptyRow.hidden =
            totalRecords !== 0;

        // Record count

        if (totalRecords === 0) {

            countText.textContent =
                "0 memberships";

        } else {

            const lastRecord =
                Math.min(end, totalRecords);

            countText.textContent =
                `${start + 1}–${lastRecord} of ${totalRecords} memberships`;
        }

        // Previous and next buttons

        prevButton.disabled =
            currentPage === 1;

        nextButton.disabled =
            currentPage === totalPages;

        renderPageNumbers(totalPages);

        updateSummaryCards();
    }

    // ========================================
    // PAGINATION
    // ========================================

    function renderPageNumbers(totalPages) {

        pageNumbers.innerHTML = "";

        const visiblePages = new Set([
            1,
            currentPage - 1,
            currentPage,
            currentPage + 1,
            totalPages
        ]);

        const pages = Array.from(visiblePages)
            .filter(function (number) {

                return number >= 1 &&
                    number <= totalPages;
            })
            .sort(function (a, b) {
                return a - b;
            });

        let previousPage = 0;

        pages.forEach(function (number) {

            // Add dots between distant pages

            if (number - previousPage > 1) {

                const dots =
                    document.createElement("span");

                dots.className =
                    "mm-page-dots";

                dots.textContent = "…";

                pageNumbers.appendChild(dots);
            }

            const button =
                document.createElement("button");

            button.type = "button";

            button.className =
                "mm-page-btn";

            button.textContent = number;

            button.setAttribute(
                "aria-label",
                `Page ${number}`
            );

            if (number === currentPage) {

                button.classList.add("selected");

                button.setAttribute(
                    "aria-current",
                    "page"
                );
            }

            button.addEventListener(
                "click",
                function () {

                    currentPage = number;

                    renderTable();
                }
            );

            pageNumbers.appendChild(button);

            previousPage = number;
        });
    }

    // ========================================
    // SUMMARY CARDS
    // ========================================

    function updateSummaryCards() {

        summaryCards.forEach(function (card) {

            const isSelected =
                card.dataset.mmQuick === statusFilter.value;

            card.classList.toggle(
                "selected",
                isSelected
            );

            card.setAttribute(
                "aria-pressed",
                String(isSelected)
            );
        });
    }

    summaryCards.forEach(function (card) {

        card.addEventListener("click", function () {

            searchInput.value = "";

            typeFilter.value = "all";

            statusFilter.value =
                card.dataset.mmQuick;

            currentPage = 1;

            renderTable();
        });
    });

    // ========================================
    // FILTER EVENTS
    // ========================================

    function resetPageAndRender() {

        currentPage = 1;

        renderTable();
    }

    searchInput.addEventListener(
        "input",
        resetPageAndRender
    );

    typeFilter.addEventListener(
        "change",
        resetPageAndRender
    );

    statusFilter.addEventListener(
        "change",
        resetPageAndRender
    );

    pageSizeSelect.addEventListener(
        "change",
        resetPageAndRender
    );

    // Reset Filters

    resetButton.addEventListener(
        "click",
        function () {

            searchInput.value = "";

            typeFilter.value = "all";

            statusFilter.value = "all";

            currentPage = 1;

            renderTable();
        }
    );

    // Previous Page

    prevButton.addEventListener(
        "click",
        function () {

            if (currentPage > 1) {

                currentPage--;

                renderTable();
            }
        }
    );

    // Next Page

    nextButton.addEventListener(
        "click",
        function () {

            const totalPages = Math.max(
                1,
                Math.ceil(
                    getFilteredRows().length /
                    Number(pageSizeSelect.value)
                )
            );

            if (currentPage < totalPages) {

                currentPage++;

                renderTable();
            }
        }
    );

    // ========================================
    // ACTION DIALOGS
    // ========================================

    page.querySelectorAll("[data-mm-open]")
        .forEach(function (button) {

            button.addEventListener(
                "click",
                function () {

                    const dialog =
                        document.getElementById(
                            button.dataset.mmOpen
                        );

                    if (dialog && !dialog.open) {

                        dialog.showModal();
                    }
                }
            );
        });

    page.querySelectorAll("[data-mm-close]")
        .forEach(function (button) {

            button.addEventListener(
                "click",
                function () {

                    const dialog =
                        button.closest("dialog");

                    if (dialog) {

                        dialog.close();
                    }
                }
            );
        });

    // Close dialog when clicking outside

    page.querySelectorAll(".mm-dialog")
        .forEach(function (dialog) {

            dialog.addEventListener(
                "click",
                function (event) {

                    if (event.target !== dialog) {
                        return;
                    }

                    const rect =
                        dialog.getBoundingClientRect();

                    const isOutside =
                        event.clientX < rect.left ||
                        event.clientX > rect.right ||
                        event.clientY < rect.top ||
                        event.clientY > rect.bottom;

                    if (isOutside) {

                        dialog.close();
                    }
                }
            );
        });

    // ========================================
    // INITIAL DISPLAY
    // ========================================

    renderTable();

});