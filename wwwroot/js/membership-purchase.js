document.addEventListener("DOMContentLoaded", function () {

    const page = document.querySelector(".mpu-page");

    if (!page) {
        return;
    }

    const form =
        page.querySelector("#membershipPurchaseForm");

    const vehicleSelect =
        page.querySelector("#VehicleId");

    const customerSelect =
        page.querySelector("#ExistingCustomerId");

    const customerModeInputs =
        page.querySelectorAll("input[name='CreateNewCustomer']");

    const existingCustomerField =
        page.querySelector("#mpuExistingCustomerField");

    const newCustomerFields =
        page.querySelector("#mpuNewCustomerFields");

    const newCustomerName =
        page.querySelector("#NewCustomerName");

    const newCustomerPhone =
        page.querySelector("#NewCustomerPhoneNumber");

    const newVehiclePlate =
        page.querySelector("#NewVehiclePlateNumber");

    const planSelect =
        page.querySelector("#MembershipPlanId");

    const spotSelect =
        page.querySelector("#ReservedParkingSpotId");

    const paymentMethodSelect =
        page.querySelector("#PaymentMethodId");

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

        const createNewCustomer =
            Array.from(customerModeInputs)
                .some(function (input) {
                    return input.checked &&
                        input.value === "true";
                });

        const hasVehicle = createNewCustomer ||
            Number(vehicleSelect.value) > 0;

        const hasExistingCustomer = createNewCustomer ||
            Number(customerSelect?.value) > 0;

        const hasNewCustomer = !createNewCustomer ||
            (newCustomerName.value.trim().length > 0 &&
             newCustomerPhone.value.trim().length > 0 &&
             newVehiclePlate.value.trim().length > 0);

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
            !hasExistingCustomer ||
            !hasNewCustomer ||
            !hasPlan ||
            !hasRequiredSpot ||
            Number(paymentMethodSelect?.value) <= 0;
    }

    function updateCustomerMode() {

        const createNewCustomer =
            Array.from(customerModeInputs)
                .some(function (input) {
                    return input.checked &&
                        input.value === "true";
                });

        existingCustomerField.hidden = createNewCustomer;
        newCustomerFields.hidden = !createNewCustomer;
        vehicleSelect.disabled = createNewCustomer;
        vehicleSelect.required = !createNewCustomer;
        customerSelect.disabled = createNewCustomer;
        customerSelect.required = !createNewCustomer;

        if (createNewCustomer) {
            vehicleSelect.value = "";
            customerSelect.value = "";
            newCustomerName.required = true;
            newCustomerPhone.required = true;
            newVehiclePlate.required = true;
        } else {
            newCustomerName.required = false;
            newCustomerPhone.required = false;
            newVehiclePlate.required = false;
        }

        updateButton();
    }

    vehicleSelect.addEventListener(
        "change", updateButton);

    customerSelect?.addEventListener(
        "change", updateButton);

    customerSelect?.addEventListener("change", async function () {

        const customerId = Number(customerSelect.value);

        vehicleSelect.innerHTML =
            '<option value="">Select vehicle</option>';
        vehicleSelect.value = "";

        if (customerId <= 0) {
            updateButton();
            return;
        }

        const response = await fetch(
            "/Memberships/CustomerVehicles?customerId=" +
            encodeURIComponent(customerId),
            { headers: { "Accept": "application/json" } });

        if (!response.ok) {
            updateButton();
            return;
        }

        const vehicles = await response.json();

        vehicles.forEach(function (vehicle) {
            const option = document.createElement("option");
            option.value = vehicle.id;
            option.textContent = vehicle.text;
            vehicleSelect.appendChild(option);
        });

        updateButton();
    });

    customerModeInputs.forEach(function (input) {
        input.addEventListener("change", updateCustomerMode);
    });

    [newCustomerName, newCustomerPhone, newVehiclePlate]
        .forEach(function (input) {
            input.addEventListener("input", updateButton);
        });

    planSelect.addEventListener(
        "change", updatePlan);

    spotSelect.addEventListener(
        "change", updateButton);

    paymentMethodSelect?.addEventListener(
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

    updateCustomerMode();
    updatePlan();

});