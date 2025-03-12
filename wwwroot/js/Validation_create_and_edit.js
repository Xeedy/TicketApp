document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector("form");
    const startDateInput = document.querySelector("#StartDate");
    const endDateInput = document.querySelector("#EndDate");
    const zipCodeInput = document.querySelector("#ZipCode");
    const nameInput = document.querySelector("#Name");
    const cityInput = document.querySelector("#City");
    const addressInput = document.querySelector("#Address");
    const descriptionInput = document.querySelector("#Description");
    const passwordInput = document.querySelector("#Password");

    function showValidationMessage(input, message) {
        let errorSpan = input.parentNode.querySelector(".invalid-feedback");
        if (!errorSpan) {
            errorSpan = document.createElement("div");
            errorSpan.classList.add("invalid-feedback");
            input.parentNode.appendChild(errorSpan);
        }
        errorSpan.textContent = message;
        input.classList.add("is-invalid");
    }

    function clearValidationMessage(input) {
        let errorSpan = input.parentNode.querySelector(".invalid-feedback");
        if (errorSpan) {
            errorSpan.textContent = "";
        }
        input.classList.remove("is-invalid");
    }

    form.addEventListener("submit", function (event) {
        let isValid = true;
        const now = new Date();
        const startDate = new Date(startDateInput.value);
        const endDate = new Date(endDateInput.value);

        clearValidationMessage(startDateInput);
        clearValidationMessage(endDateInput);
        clearValidationMessage(zipCodeInput);
        clearValidationMessage(nameInput);
        clearValidationMessage(cityInput);
        clearValidationMessage(addressInput);
        clearValidationMessage(descriptionInput);

        if (startDate < now) {
            showValidationMessage(startDateInput, "Datum zahájení nesmí být v minulosti.");
            isValid = false;
        }
        if (endDate < startDate) {
            showValidationMessage(endDateInput, "Datum ukončení nesmí být před datem zahájení.");
            isValid = false;
        }

        const zipCodePattern = /^\d{3} ?\d{2}$/;
        if (!zipCodePattern.test(zipCodeInput.value)) {
            showValidationMessage(zipCodeInput, "PSČ musí být ve formátu 12345 nebo 123 45.");
            isValid = false;
        }

        if (nameInput.value.trim().length < 1) {
            showValidationMessage(nameInput, "Název musí obsahovat alespoň 1 znak.");
            isValid = false;
        }

        if (cityInput.value.trim().length < 2) {
            showValidationMessage(cityInput, "Město musí obsahovat alespoň 2 znaky.");
            isValid = false;
        }

        if (descriptionInput.value.trim().length < 10) {
            showValidationMessage(descriptionInput, "Popis musí obsahovat alespoň 10 znaků.");
            isValid = false;
        }

        const addressPattern = /^[\p{L}]{2,}[ ,]\d+$/u;
        if (!addressPattern.test(addressInput.value.trim())) {
            showValidationMessage(addressInput, "Adresa musí být ve formátu: Adresa č.p. nebo adresa,č.p");
            isValid = false;
        }

        if (!isValid) {
            event.preventDefault();
        }

        // Section login
        // TODO
        clearValidationMessage(passwordInput);
    });
});
