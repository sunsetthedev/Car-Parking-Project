document.querySelectorAll('[data-zone-modal-form]')
    .forEach(form => {

        const dialog = form.closest('dialog');

        const error = form.querySelector(
            '[data-zone-error]'
        );

        const submitButton = form.querySelector(
            '[type="submit"]'
        );

        const closeButtons = form.querySelectorAll(
            '[data-m3-close]'
        );

        if (!dialog || !error || !submitButton) return;

        const originalText = submitButton.textContent;
        let busy = false;

        // Prevent closing during submission
        dialog.addEventListener('cancel', event => {
            if (busy) {
                event.preventDefault();
            }
        });

        // Prevent backdrop closing during submission
        dialog.addEventListener('click', event => {
            if (busy && event.target === dialog) {
                event.stopPropagation();
            }
        });

        // Reset form when modal closes
        dialog.addEventListener('close', () => {

            if (!busy) {
                form.reset();

                error.hidden = true;
                error.textContent = '';
            }
        });

        // Submit form
        form.addEventListener('submit', async event => {

            event.preventDefault();

            if (busy) {
                return;
            }

            busy = true;
            dialog.setAttribute("aria-busy", "true");
            submitButton.textContent = "Saving...";
            let saved = false;

            submitButton.disabled = true;

            closeButtons.forEach(button => {
                button.disabled = true;
            });

            error.hidden = true;

            try {

                const response = await fetch(form.action, {
                    method: 'POST',

                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    },

                    body: new FormData(form)
                });

                if (!response.ok || response.redirected) {
                    throw new Error('Request failed.');
                }

                const result = await response.json();

                // Success
                if (result.success === true) {
                    saved = true;
                    window.location.reload();
                    return;
                }

                // Validation error
                error.textContent =
                    result.message ||
                    'Please check your input.';

                error.hidden = false;

            } catch {

                error.textContent =
                    'Unable to confirm the result. Refresh the list before trying again.';

                error.hidden = false;

            } finally {

                if (!saved) {
                    busy = false;
                    dialog.removeAttribute("aria-busy");
                    submitButton.textContent = originalText;

                submitButton.disabled = false;

                closeButtons.forEach(button => {
                    button.disabled = false;
                });
                }
            }
        });
    });