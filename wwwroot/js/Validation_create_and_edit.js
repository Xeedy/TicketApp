document.addEventListener("DOMContentLoaded", async function () {
    const form = document.querySelector("form");
    const startDateInput = document.querySelector("#StartDate");
    const endDateInput = document.querySelector("#EndDate");
    const zipCodeInput = document.querySelector("#ZipCode");
    const nameInput = document.querySelector("#Name");
    const cityInput = document.querySelector("#City");
    const addressInput = document.querySelector("#Address");
    const descriptionInput = document.querySelector("#Description");
    const fullAddressInput = document.getElementById("fullAddressInput");
    const tagsInput = document.querySelector("#Tags");

    let validAddresses = [];
    const originalAddress = fullAddressInput.value.trim();

    function parseAndNormalizeAddress(address) {
        return address
            .split(",")
            .map(part => part.trim().toLowerCase())
            .join(",");
    }

    function showValidationMessage(input, message) {
        if (!input) return;
        let errorSpan = input.parentNode?.querySelector(".invalid-feedback");
        if (!errorSpan) {
            errorSpan = document.createElement("div");
            errorSpan.classList.add("invalid-feedback");
            input.parentNode.appendChild(errorSpan);
        }
        errorSpan.textContent = message;
        input.classList.add("is-invalid");
    }

    function clearValidationMessage(input) {
        if (!input) return;
        let errorSpan = input.parentNode?.querySelector(".invalid-feedback");
        if (errorSpan) {
            errorSpan.textContent = "";
        }
        input.classList.remove("is-invalid");
    }

    async function searchAddress(initialLoad = false) {
        const query = fullAddressInput.value.trim();
        if (query.length < 3) return;

        const apiKey = "yOY0SNcqrfWm0kCLQ_LuFYFB8mfWtyllXbjJTR4alyY";
        const url = `https://api.mapy.cz/v1/suggest?lang=cs&apikey=${apiKey}&query=${encodeURIComponent(query)}&limit=5&type=regional.address&locality=Zlínský kraj`;

        // VYVAROVAT SE TRY AND CATCH!!!!!
        try {
            const response = await fetch(url);
            if (!response.ok) throw new Error("Chyba při načítání API");
            const data = await response.json();

            if (data.items && data.items.length > 0) {
                validAddresses = data.items.map(item => {
                    let zip = item.zip || "";
                    const city = item.location.split(",")[0].trim();
                    const streetAndNumber = item.name;
                    const suggestionText = `${streetAndNumber}, ${city}, ${zip}`.trim();
                    return parseAndNormalizeAddress(suggestionText);
                });

                if (initialLoad) {
                    const normalizedInputAddress = parseAndNormalizeAddress(fullAddressInput.value);
                    if (validAddresses.includes(normalizedInputAddress)) {
                        clearValidationMessage(fullAddressInput);
                    }
                }
            } else {
                validAddresses = [];
            }
        } catch (error) {
            validAddresses = [];
        }
    }

    fullAddressInput.addEventListener("input", () => searchAddress());

    form.addEventListener("submit", function (event) {
        let isValid = true;
        const now = new Date();
        const startDate = startDateInput ? new Date(startDateInput.value) : null;
        const endDate = endDateInput ? new Date(endDateInput.value) : null;

        [
            startDateInput,
            endDateInput,
            zipCodeInput,
            nameInput,
            cityInput,
            addressInput,
            descriptionInput,
            fullAddressInput,
            tagsInput
        ].forEach(clearValidationMessage);

        if (startDate && startDate < now) {
            showValidationMessage(startDateInput, "Datum zahájení nesmí být v minulosti.");
            isValid = false;
        }
        if (endDate && startDate && endDate < startDate) {
            showValidationMessage(endDateInput, "Datum ukončení nesmí být před datem zahájení.");
            isValid = false;
        }

        if (startDate && endDate) {
            const maxDuration = 21 * 24 * 60 * 60 * 1000;
            const duration = endDate - startDate;
            if (duration > maxDuration) {
                showValidationMessage(endDateInput, "Délka události nesmí přesáhnout 3 týdny.");
                isValid = false;
            }
        }

        const zipCodePattern = /^\d{3} ?\d{2}$/;
        if (zipCodeInput && !zipCodePattern.test(zipCodeInput.value)) {
            showValidationMessage(zipCodeInput, "PSČ musí být ve formátu 12345 nebo 123 45.");
            isValid = false;
        }

        if (nameInput && nameInput.value.trim().length < 1 || nameInput.value.trim().length > 110) {
            showValidationMessage(nameInput, "Název musí obsahovat 1-110 znaků.");
            isValid = false;
        }

        if (cityInput && cityInput.value.trim().length < 2) {
            showValidationMessage(cityInput, "Město musí obsahovat minimálně 2 znaky.");
            isValid = false;
        }

        if (descriptionInput && descriptionInput.value.trim().length < 10) {
            showValidationMessage(descriptionInput, "Popis musí obsahovat minimálně 10 znaků.");
            isValid = false;
        }

        const addressPattern = /^[\p{L}0-9\s.,\/-]+$/u;
        if (addressInput && !addressPattern.test(addressInput.value.trim())) {
            showValidationMessage(addressInput, "Adresa musí být ve správném formátu.");
            isValid = false;
        }

        if (!fullAddressInput || fullAddressInput.value.trim() === "") {
            showValidationMessage(fullAddressInput, "Vyplňte prosím adresu.");
            isValid = false;
        }

        if (fullAddressInput.value.trim() !== originalAddress) {
            const normalizedInputAddress = parseAndNormalizeAddress(fullAddressInput.value);
            const isValidAddress = validAddresses.some(addr => addr === normalizedInputAddress);
            if (!isValidAddress) {
                showValidationMessage(fullAddressInput, "Zadejte platnou adresu.");
                isValid = false;
            }
        }

        const tagPattern = /^\s*[\p{L}0-9]+(?:\s+[\p{L}0-9]+)?(?:\s*,\s*[\p{L}0-9]+(?:\s+[\p{L}0-9]+)?)*\s*$/u;

        if (tagsInput && tagsInput.value.trim() !== "") {
            if (!tagPattern.test(tagsInput.value.trim())) {
                showValidationMessage(tagsInput, "Klíčová slova musí být oddělena čárkou a mohou obsahovat jedno nebo dvě slova.");
                isValid = false;
            }
        }

        if (!isValid) {
            event.preventDefault();
        }
    });

    if (fullAddressInput.value.trim() !== "") {
        searchAddress(true);
    }
});
