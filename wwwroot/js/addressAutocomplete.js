document.addEventListener("DOMContentLoaded", function () {
    const addressInput = document.getElementById("fullAddressInput");
    const cityInput = document.getElementById("cityInput");
    const zipInput = document.getElementById("zipInput");
    const addressHiddenInput = document.getElementById("addressInput");
    const suggestionsDiv = document.getElementById("suggestions");

    if (addressInput && cityInput && zipInput && addressHiddenInput) {
        if (
            !addressInput.value.trim() &&
            cityInput.value.trim() &&
            zipInput.value.trim() &&
            addressHiddenInput.value.trim()
        ) {
            addressInput.value = `${addressHiddenInput.value}, ${cityInput.value}, ${zipInput.value}`;
        }
    }

    document.addEventListener("click", function (event) {
        if (addressInput && suggestionsDiv) {
            if (
                !addressInput.contains(event.target) &&
                !suggestionsDiv.contains(event.target)
            ) {
                suggestionsDiv.style.display = "none";
                suggestionsDiv.innerHTML = "";
            }
        }
    });
});

async function searchAddress() {
    const query = document.getElementById("fullAddressInput").value;
    if (query.length < 3) return;

    const url = `/api/mapy/suggest?query=${encodeURIComponent(query)}`;

    // NEPOUŽÍVAT TRY AND CATCH!!!!! Pokud dokážeš ošetřit podmínku, ošetři ji, jinak nech chybu vyhodit

    try {
        const response = await fetch(url);
        if (!response.ok) throw new Error("Chyba při načítání API");

        const data = await response.json();
        const filteredResults = data.items.filter(item =>
            item.regionalStructure.some(region => region.name === "Zlínský kraj")
        );
        showSuggestions(filteredResults);
    } catch (error) {
        console.error("Chyba při načítání adres:", error);
    }
}

function showSuggestions(results) {
    const suggestionsDiv = document.getElementById("suggestions");
    suggestionsDiv.innerHTML = "";

    if (results.length === 0) {
        suggestionsDiv.style.display = "none";
        return;
    }

    suggestionsDiv.style.display = "block";
    suggestionsDiv.style.background = "#fff";
    suggestionsDiv.style.border = "1px solid #ddd";
    suggestionsDiv.style.maxHeight = "150px";
    suggestionsDiv.style.overflowY = "auto";
    suggestionsDiv.style.width = "absolute";
    suggestionsDiv.style.boxSizing = "border-box";
    suggestionsDiv.style.zIndex = "1000";

    results.forEach(item => {
        const zipCode = item.zip || "";
        const city = item.location.split(",")[0].trim();
        const streetAndNumber = item.name;
        const lat = item.position.lat;
        const lon = item.position.lon;
        const suggestionText = `${streetAndNumber}, ${city}, ${zipCode}`.trim();
        const div = document.createElement("div");
        div.classList.add("suggestion-item");
        div.innerText = suggestionText;
        div.style.padding = "10px";
        div.style.cursor = "pointer";
        div.onclick = () => selectAddress(streetAndNumber, city, zipCode, lat, lon);
        suggestionsDiv.appendChild(div);
    });
}

function selectAddress(streetAndNumber, city, zipCode, lat, lon) {
    const fullFormattedAddress = `${streetAndNumber}, ${city}, ${zipCode}`.trim();
    document.getElementById("fullAddressInput").value = fullFormattedAddress;
    document.getElementById("addressInput").value = streetAndNumber;
    document.getElementById("cityInput").value = city;
    document.getElementById("zipInput").value = zipCode;
    document.getElementById("latitudeInput").value = lat;
    document.getElementById("longitudeInput").value = lon;
    const suggestionsDiv = document.getElementById("suggestions");
    suggestionsDiv.innerHTML = "";
    suggestionsDiv.style.display = "none";
}
