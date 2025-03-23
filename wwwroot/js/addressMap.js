document.addEventListener("DOMContentLoaded", async function () {
    const addressInput = document.getElementById("eventFullAddress");
    if (!addressInput) return;

    const fullAddress = addressInput.value.trim();
    if (!fullAddress) return;

    try {
        const response = await fetch(`/api/mapy/geocode?address=${encodeURIComponent(fullAddress)}`);
        const data = await response.json();

        if (data.items.length === 0) return;
        const { lat, lon } = data.items[0].position;

        const map = L.map("eventMap").setView([lat, lon], 15);

        L.tileLayer(`https://api.mapy.cz/v1/maptiles/basic/256/{z}/{x}/{y}?lang=cs&apikey=UI_D63X4rc0uQF_ENuq5YeefkUlFk1Xs-tdea4HEOfs`, {
            maxZoom: 18,
            attribution: '&copy; <a href="https://mapy.cz/">Mapy.cz</a>'
        }).addTo(map);

        L.marker([lat, lon]).addTo(map)
            .bindPopup(fullAddress)
            .openPopup();
    } catch (error) {
        console.error("Chyba při načítání mapy:", error);
    }
});