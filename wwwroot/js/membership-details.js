document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".md-page");

    if (!page) {
        return;
    }

    const openButtons =
        page.querySelectorAll("[data-md-open]");

    const closeButtons =
        page.querySelectorAll("[data-md-close]");

    const dialogs =
        page.querySelectorAll(".md-dialog");

    // ========================================
    // OPEN MODAL
    // ========================================

    openButtons.forEach(function (button) {

        button.addEventListener("click", function () {

            const modalId = button.dataset.mdOpen;

            const modal = document.getElementById(modalId);

            if (modal && !modal.open) {

                modal.showModal();
            }

        });

    });

    // ========================================
    // CLOSE MODAL
    // ========================================

    closeButtons.forEach(function (button) {

        button.addEventListener("click", function () {

            const modal = button.closest("dialog");

            if (modal &&
                modal.dataset.submitting !== "true") {

                modal.close();
            }

        });

    });

    // ========================================
    // OUTSIDE CLICK & ESCAPE
    // ========================================

    dialogs.forEach(function (modal) {

        modal.addEventListener("click", function (event) {

            if (modal.dataset.submitting === "true") {
                return;
            }

            if (event.target !== modal) {
                return;
            }

            const rect = modal.getBoundingClientRect();

            const isOutside =
                event.clientX < rect.left ||
                event.clientX > rect.right ||
                event.clientY < rect.top ||
                event.clientY > rect.bottom;

            if (isOutside) {

                modal.close();
            }

        });

        // Prevent Escape While Submitting

        modal.addEventListener("cancel", function (event) {

            if (modal.dataset.submitting === "true") {

                event.preventDefault();
            }

        });

    });

    // ========================================
    // LOCK MODAL WHILE SUBMITTING
    // ========================================

    function lockModal(form, button, loadingText) {

        button.disabled = true;

        button.textContent = loadingText;

        const modal = form.closest("dialog");

        if (modal) {

            modal.dataset.submitting = "true";

            modal.querySelectorAll("[data-md-close]")
                .forEach(function (closeButton) {

                    closeButton.disabled = true;

                });
        }
    }

    // ========================================
    // MEMBERSHIP RENEWAL
    // ========================================

    const renewalForm =
        page.querySelector(".md-renewal-form");

    const confirmRenewal =
        page.querySelector("#confirmRenewal");

    if (renewalForm && confirmRenewal) {

        let isRenewing = false;

        renewalForm.addEventListener("submit", function (event) {

            if (event.defaultPrevented) {
                return;
            }

            if (isRenewing) {

                event.preventDefault();

                return;
            }

            isRenewing = true;

            lockModal(
                renewalForm,
                confirmRenewal,
                "Renewing..."
            );

        });

    }

    // ========================================
    // MEMBERSHIP CANCELLATION
    // ========================================

    const cancellationModal =
        page.querySelector("#cancellationModal");

    const cancellationForm =
        page.querySelector(".md-cancellation-form");

    const reasonInput =
        page.querySelector("#cancellationReason");

    const reasonCount =
        page.querySelector("#reasonCount");

    const confirmCancellation =
        page.querySelector("#confirmCancellation");

    if (cancellationModal &&
        cancellationForm &&
        reasonInput &&
        reasonCount &&
        confirmCancellation) {

        let isCancelling = false;

        // Update Character Counter

        function updateReason() {

            const reason = reasonInput.value;

            const length = reason.length;

            reasonCount.textContent = length;

            const counter =
                reasonCount.closest(".md-character-count");

            if (counter) {

                counter.classList.toggle(
                    "md-limit",
                    length >= 250
                );
            }

            // Enable Confirm Button

            confirmCancellation.disabled =
                isCancelling ||
                reason.trim().length === 0 ||
                length > 250;
        }

        // Reason Input Event

        reasonInput.addEventListener("input", updateReason);

        // Cancellation Form Submission

        cancellationForm.addEventListener(
            "submit",
            function (event) {

                if (event.defaultPrevented) {
                    return;
                }

                const reason = reasonInput.value.trim();

                if (isCancelling ||
                    reason.length === 0 ||
                    reason.length > 250) {

                    event.preventDefault();

                    updateReason();

                    return;
                }

                reasonInput.value = reason;

                isCancelling = true;

                reasonInput.readOnly = true;

                lockModal(
                    cancellationForm,
                    confirmCancellation,
                    "Cancelling..."
                );

            }
        );

        // Reset Reason When Modal Closes

        cancellationModal.addEventListener("close", function () {

            if (!isCancelling) {

                reasonInput.value = "";

                updateReason();
            }

        });

        // Initial Setup

        updateReason();
    }

});