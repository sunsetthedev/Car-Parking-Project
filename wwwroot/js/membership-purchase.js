document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".mpu-page");

    if (!page) {
        return;
    }

    const form =
        page.querySelector("#membershipPurchaseForm");

    const vehicleSelect =
        page.querySelector("#VehicleId");

    const planSelect =
        page.querySelector("#MembershipPlanId");

    const spotSelect =
        page.querySelector("#ReservedParkingSpotId");

    const ownedField =
        page.querySelector("#mpuOwnedField");

    const planSummary =
        page.querySelector("#mpuPlanSummary");

    const planName =
        page.querySelector("#mpuPlanName");

    const planDuration =
        page.querySelector("#mpuPlanDuration");

    const planType =
        page.querySelector("#mpuPlanType");

    const planFee =
        page.querySelector("#mpuPlanFee");

    const planIcon =
        page.querySelector("#mpuPlanIcon");

    const noSpots =
        page.querySelector("#mpuNoSpots");

    const submitButton =
        page.querySelector("#mpuSubmit");

    const planData =
        page.querySelector("#mpuPlanData");

    if (!form || !planData) {
        return;
    }

    const plans = JSON.parse(planData.textContent);

    let isSubmitting = false;

    function getSelectedPlan() {

        return plans.find(function (plan) {

            return String(plan.id) === planSelect.value;

        });
    }

    function updatePlan() {

        const selectedPlan = getSelectedPlan();

        if (!selectedPlan) {

            planSummary.hidden = true;

            ownedField.hidden = true;

            spotSelect.value = "";

            spotSelect.required = false;

            spotSelect.disabled = true;

            noSpots.hidden = true;

            updateButton();

            return;
        }

        planSummary.hidden = false;

        planName.textContent = selectedPlan.name;

        planDuration.textContent =
            selectedPlan.duration +
            (selectedPlan.duration === 1
                ? " month"
                : " months");

        planType.textContent = selectedPlan.typeName;

        planFee.textContent =
            Number(selectedPlan.fee).toLocaleString("en-US", {
                maximumFractionDigits: 2
            }) + " MMK";

        let typeClass = "mpu-normal";

        if (selectedPlan.type === 2) {

            typeClass = "mpu-vip";

        } else if (selectedPlan.type === 3) {

            typeClass = "mpu-owned";
        }

        planIcon.className =
            "mpu-plan-icon " + typeClass;

        planType.className =
            "mpu-type-badge " + typeClass;

        const icons =
            planIcon.querySelectorAll("[data-plan-icon]");

        icons.forEach(function (icon) {

            icon.toggleAttribute(
                "hidden",
                icon.dataset.planIcon !==
                String(selectedPlan.type)
            );

        });

        if (selectedPlan.type === 3) {

            ownedField.hidden = false;

            spotSelect.disabled = false;

            spotSelect.required = true;

            noSpots.hidden =
                spotSelect.options.length > 1;

        } else {

            ownedField.hidden = true;

            spotSelect.value = "";

            spotSelect.required = false;

            spotSelect.disabled = true;

            noSpots.hidden = true;
        }

        updateButton();
    }

    function updateButton() {

        const selectedPlan = getSelectedPlan();

        const hasVehicle =
            Number(vehicleSelect.value) > 0;

        const hasPlan =
            selectedPlan !== undefined;

        let hasRequiredSpot = true;

        if (selectedPlan && selectedPlan.type === 3) {

            hasRequiredSpot =
                Number(spotSelect.value) > 0;
        }

        submitButton.disabled =
            isSubmitting ||
            !hasVehicle ||
            !hasPlan ||
            !hasRequiredSpot;
    }

    vehicleSelect.addEventListener(
        "change", updateButton);

    planSelect.addEventListener(
        "change", updatePlan);

    spotSelect.addEventListener(
        "change", updateButton);

    form.addEventListener("submit", function (event) {

        if (event.defaultPrevented) {
            return;
        }

        updateButton();

        if (submitButton.disabled || isSubmitting) {

            event.preventDefault();

            return;
        }

        isSubmitting = true;

        submitButton.disabled = true;

        submitButton.textContent = "Creating...";
    });

    // Modal Popup

    const modal =
        document.getElementById("purchaseModal");

    const opener =
        document.getElementById("openPurchaseModal");

    if (modal &&
        opener &&
        typeof modal.showModal === "function") {

        opener.addEventListener("click", function (event) {

            event.preventDefault();

            modal.showModal();
        });

        const closeButtons =
            modal.querySelectorAll("[data-purchase-close]");

        closeButtons.forEach(function (button) {

            button.addEventListener("click", function (event) {

                event.preventDefault();

                if (!isSubmitting) {

                    modal.close();
                }
            });
        });

        modal.addEventListener("cancel", function (event) {

            if (isSubmitting) {

                event.preventDefault();
            }
        });

        if (modal.dataset.autoOpen === "true") {

            modal.showModal();
        }
    }

    updatePlan();

});