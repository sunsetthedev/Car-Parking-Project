document.querySelectorAll('[data-floor-modal-form]')
    .forEach(form => {

        const dialog = form.closest('dialog');

        const error = form.querySelector('[data-floor-error]');

        const submit = form.querySelector('[type="submit"]');

        const closeButtons =
            form.querySelectorAll('[data-m3-close]');

        if (!dialog || !error || !submit) return;

        const originalText = submit.textContent;
        let busy = false;

        // Prevent closing while saving
        dialog.addEventListener('cancel', event => {

            if (busy) {
                event.preventDefault();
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
            submit.textContent = "Saving...";
            let saved = false;

            submit.disabled = true;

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
                    result.message || 'Please check your input.';

                error.hidden = false;

            } catch {

                error.textContent =
                    'Unable to confirm the result. Refresh the list before trying again.';

                error.hidden = false;

            } finally {

                if (!saved) {
                    busy = false;
                    dialog.removeAttribute("aria-busy");
                    submit.textContent = originalText;

                submit.disabled = false;

                closeButtons.forEach(button => {
                    button.disabled = false;
                });
                }

            }

        });

    });