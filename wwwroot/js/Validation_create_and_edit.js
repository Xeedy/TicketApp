document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector("form");
    const startDateInput = document.querySelector("#StartDate");
    const endDateInput = document.querySelector("#EndDate");
    const zipCodeInput = document.querySelector("#ZipCode");

    form.addEventListener("submit", function (event) {
        let isValid = true;
        const now = new Date();
        const startDate = new Date(startDateInput.value);
        const endDate = new Date(endDateInput.value);

        if (startDate < now) {
            alert("Datum zahájení nesmí být v minulosti.");
            isValid = false;
        }

        if (endDate < startDate) {
            alert("Datum ukončení nesmí být před datem zahájení.");
            isValid = false;
        }

        const zipCodePattern = /^\d{3} ?\d{2}$/;
        if (!zipCodePattern.test(zipCodeInput.value)) {
            alert("PSČ musí být ve formátu 12345 nebo 123 45.");
            isValid = false;
        }

        if (!isValid) {
            event.preventDefault(); // Prevent form submission if validation fails
        }
    });
});
