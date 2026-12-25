document.addEventListener("DOMContentLoaded", function () {

    initializeRateForms();

});


function initializeRateForms() {

    const forms = document.querySelectorAll(
        ".m3-page [data-rate-modal-form]"
    );

    forms.forEach(function (form) {

        const dialog = form.closest("dialog");

        const errorBox = form.querySelector(
            "[data-rate-error]"
        );

        const submitButton = form.querySelector(
            'button[type="submit"]'
        );

        const closeButtons = form.querySelectorAll(
            "[data-m3-close]"
        );

        if (!dialog || !errorBox || !submitButton) {
            return;
        }

        const originalText = submitButton.textContent.trim();

        let isSubmitting = false;


        // Show validation error
        function showError(message) {

            errorBox.textContent = message;

            errorBox.hidden = false;

        }


        // Clear validation error
        function clearError() {

            errorBox.textContent = "";

            errorBox.hidden = true;

        }


        // Disable buttons during request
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


        // Submit form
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
                        "Unable to save the parking rate."
                    );

                }

            }
            catch (error) {

                showError(
                    "Unable to confirm the result. " +
                    "Please refresh the page before trying again."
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


        // Prevent outside click while saving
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