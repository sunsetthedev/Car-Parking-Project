document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".mr-page");

    if (!page) {
        return;
    }

    // ========================================
    // GET ELEMENTS
    // ========================================

    const rows = Array.from(
        page.querySelectorAll("[data-mr-row]")
    );

    const searchInput =
        page.querySelector("[data-mr-search]");

    const filterSelect =
        page.querySelector("[data-mr-filter]");

    const resetButton =
        page.querySelector("[data-mr-reset]");

    const summaryCards =
        page.querySelectorAll("[data-mr-quick]");

    const emptyRow =
        page.querySelector("[data-mr-empty]");

    const countText =
        page.querySelector("[data-mr-count]");

    const resultCount =
        page.querySelector("[data-mr-result-count]");

    const pageSizeSelect =
        page.querySelector("[data-mr-size]");

    const previousButton =
        page.querySelector("[data-mr-prev]");

    const nextButton =
        page.querySelector("[data-mr-next]");

    const pageNumbers =
        page.querySelector("[data-mr-pages]");

    if (!searchInput ||
        !filterSelect ||
        !resetButton ||
        !emptyRow ||
        !countText ||
        !resultCount ||
        !pageSizeSelect ||
        !previousButton ||
        !nextButton ||
        !pageNumbers) {

        return;
    }

    let currentPage = 1;

    // ========================================
    // COUNT UNIQUE PARKING SPOTS
    // ========================================

    function countSpots(items) {

        const spotIds = new Set();

        items.forEach(function (row) {

            spotIds.add(row.dataset.mrSpotId);

        });

        return spotIds.size;
    }

    const totalSpots = countSpots(rows);

    // ========================================
    // SEARCH AND FILTER
    // ========================================

    function getFilteredRows() {

        const searchText =
            searchInput.value.trim().toLowerCase();

        const selectedFilter =
            filterSelect.value;

        return rows.filter(function (row) {

            const rowName =
                (row.dataset.mrName || "")
                    .toLowerCase();

            const assignment =
                row.dataset.mrAssignment;

            const matchesSearch =
                rowName.includes(searchText);

            const matchesFilter =
                selectedFilter === "all" ||
                assignment === selectedFilter;

            return matchesSearch && matchesFilter;

        });
    }

    // ========================================
    // UPDATE SELECTED SUMMARY CARD
    // ========================================

    function updateSummaryCards() {

        summaryCards.forEach(function (card) {

            const isSelected =
                card.dataset.mrQuick ===
                filterSelect.value;

            card.classList.toggle(
                "mr-selected",
                isSelected
            );

            card.setAttribute(
                "aria-pressed",
                String(isSelected)
            );

        });
    }

    // ========================================
    // CREATE PAGE BUTTON
    // ========================================

    function createPageButton(pageNumber) {

        const button =
            document.createElement("button");

        button.type = "button";

        button.className = "mr-page-button";

        button.textContent = pageNumber;

        if (pageNumber === currentPage) {

            button.classList.add("mr-current-page");

            button.setAttribute(
                "aria-current",
                "page"
            );
        }

        button.addEventListener("click", function () {

            currentPage = pageNumber;

            renderTable();

        });

        pageNumbers.appendChild(button);
    }

    // ========================================
    // CREATE PAGINATION DOTS
    // ========================================

    function createDots() {

        const dots =
            document.createElement("span");

        dots.className = "mr-page-dots";

        dots.textContent = "…";

        pageNumbers.appendChild(dots);
    }

    // ========================================
    // RENDER PAGINATION
    // ========================================

    function renderPagination(totalPages) {

        pageNumbers.innerHTML = "";

        let lastPage = 0;

        for (let i = 1; i <= totalPages; i++) {

            const showPage =
                i === 1 ||
                i === totalPages ||
                Math.abs(i - currentPage) <= 1;

            if (!showPage) {
                continue;
            }

            if (lastPage > 0 && i - lastPage > 1) {

                createDots();
            }

            createPageButton(i);

            lastPage = i;
        }

        previousButton.disabled =
            currentPage <= 1;

        nextButton.disabled =
            currentPage >= totalPages;
    }

    // ========================================
    // RENDER TABLE
    // ========================================

    function renderTable() {

        const filteredRows =
            getFilteredRows();

        const pageSize =
            Number(pageSizeSelect.value) || 10;

        const totalPages = Math.max(
            1,
            Math.ceil(filteredRows.length / pageSize)
        );

        if (currentPage > totalPages) {

            currentPage = totalPages;
        }

        if (currentPage < 1) {

            currentPage = 1;
        }

        // Hide all rows

        rows.forEach(function (row) {

            row.hidden = true;

        });

        // Calculate page range

        const startIndex =
            (currentPage - 1) * pageSize;

        const endIndex =
            startIndex + pageSize;

        const visibleRows =
            filteredRows.slice(startIndex, endIndex);

        // Show current page rows

        visibleRows.forEach(function (row) {

            row.hidden = false;

        });

        // Empty State

        emptyRow.hidden =
            filteredRows.length > 0;

        // Result Count

        const filteredSpotCount =
            countSpots(filteredRows);

        resultCount.textContent =
            filteredSpotCount +
            (filteredSpotCount === 1 ? " spot" : " spots");

        // Footer Count

        countText.textContent =
            "Showing " +
            filteredSpotCount +
            " of " +
            totalSpots +
            " owned parking spots";

        // Update Summary Cards

        updateSummaryCards();

        // Update Pagination

        renderPagination(totalPages);
    }

    // ========================================
    // SEARCH EVENT
    // ========================================

    searchInput.addEventListener("input", function () {

        currentPage = 1;

        renderTable();

    });

    // ========================================
    // FILTER EVENT
    // ========================================

    filterSelect.addEventListener("change", function () {

        currentPage = 1;

        renderTable();

    });

    // ========================================
    // SUMMARY CARD FILTERS
    // ========================================

    summaryCards.forEach(function (card) {

        card.addEventListener("click", function () {

            filterSelect.value =
                card.dataset.mrQuick;

            searchInput.value = "";

            currentPage = 1;

            renderTable();

        });

    });

    // ========================================
    // RESET FILTERS
    // ========================================

    resetButton.addEventListener("click", function () {

        searchInput.value = "";

        filterSelect.value = "all";

        currentPage = 1;

        renderTable();

    });

    // ========================================
    // PAGE SIZE
    // ========================================

    pageSizeSelect.addEventListener("change", function () {

        currentPage = 1;

        renderTable();

    });

    // ========================================
    // PREVIOUS PAGE
    // ========================================

    previousButton.addEventListener("click", function () {

        if (currentPage > 1) {

            currentPage--;

            renderTable();
        }

    });

    // ========================================
    // NEXT PAGE
    // ========================================

    nextButton.addEventListener("click", function () {

        const filteredRows =
            getFilteredRows();

        const pageSize =
            Number(pageSizeSelect.value) || 10;

        const totalPages = Math.max(
            1,
            Math.ceil(filteredRows.length / pageSize)
        );

        if (currentPage < totalPages) {

            currentPage++;

            renderTable();
        }

    });

    // ========================================
    // INITIAL RENDER
    // ========================================

    renderTable();

});