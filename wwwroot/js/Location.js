document.addEventListener("DOMContentLoaded", function () {
    var filterSelect = document.getElementById("filterSelect");
    if (filterSelect) {
        var savedFilter = sessionStorage.getItem("selectedFilter");
        if (savedFilter) {
            filterSelect.value = savedFilter;
            if (savedFilter === "location") {
                document.getElementById("eventsContainer").innerHTML = "";
                document.getElementById("errorContainer").style.display = "none";
                skip = 0;
                getUserLocation().then(() => {
                    loadMoreEvents(skip, take);
                    skip += take;
                });
            }
        }

        filterSelect.addEventListener("change", async function () {
            sessionStorage.setItem("selectedFilter", this.value);

            if (this.value === "time") {
                window.location.href = '/index';
            } else if (this.value === "location") {
                document.getElementById("eventsContainer").innerHTML = "";
                document.getElementById("errorContainer").style.display = "none";
                skip = 0;
                await getUserLocation();
                loadMoreEvents(skip, take);
                skip += take;
            }
        });
    }
});

function getUserLocation() {
    return new Promise((resolve, reject) => {
        if (navigator.geolocation) {
            navigator.geolocation.getCurrentPosition(function (position) {
                let errorContainer = document.getElementById("geolocationError");
                if (errorContainer) {
                    errorContainer.innerHTML = "";
                }
                sessionStorage.setItem("userLat", position.coords.latitude);
                sessionStorage.setItem("userLon", position.coords.longitude);
                console.log("Poloha uložena:", position.coords.latitude, position.coords.longitude);
                resolve(true);
            }, function (error) {
                let errorContainer = document.getElementById("geolocationError");
                if (!errorContainer) {
                    errorContainer = document.createElement("div");
                    errorContainer.id = "geolocationError";
                    errorContainer.style.color = "red";
                    document.body.prepend(errorContainer);
                }
                //errorContainer.innerText = "Povolení k přístupu k poloze bylo odmítnuto. Pro použití filtru podle polohy musíte povolit geolokaci.";
                displayError("Povolení k přístupu k poloze bylo odmítnuto. Pro použití filtru podle polohy musíte povolit geolokaci.");
                console.error("Chyba při získávání polohy:", error);
                reject(error);
            });
        } else {
            console.error("Geolokace není podporována.");
            reject("Geolokace není podporována.");
        }
    });
}

async function loadMoreEvents(skip, take) {
    var filterSelect = document.getElementById("filterSelect");
    var filterByLocation = filterSelect && filterSelect.value === "location";
    var url = "";
    if (filterByLocation) {
        var userLat = sessionStorage.getItem("userLat");
        var userLon = sessionStorage.getItem("userLon");
        if (!userLat || !userLon) {
            console.error("Chyba: poloha uživatele není k dispozici.");
            return;
        }
        url = '/event/nearby';
        var requestData = {
            userLat: parseFloat(userLat),
            userLon: parseFloat(userLon),
            skip: skip,
            take: take
        };

        fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(requestData)
        })
            .then(response => {
                if (!response.ok) {
                    throw new Error("Chyba volání API");
                }
                return response.json();
            })
            .then(events => {
                // Filter out expired events (assuming each event has an `endDate` property)
                const activeEvents = events.filter(event => new Date(event.endDate) >= new Date());
                displayEvents(activeEvents);
            })
            .catch(error => {
                console.error("Chyba při načítání událostí", error);
                displayError("Chyba při načítání událostí z API. Zkuste to prosím znovu.");
            });
    }
}

function displayEvents(events) {
    const container = document.getElementById("eventsContainer");
    events.forEach(event => {
        let d = new Date(event.startDate);
        let localDate = d.toLocaleDateString("cs-CZ", { day: "2-digit", month: "2-digit", year: "numeric" });
        let localTime = d.toLocaleTimeString("cs-CZ", { hour: "2-digit", minute: "2-digit" });
        let localStart = `${localDate} od ${localTime}`;

        let description = event.description || "";
        if (description.length > 250) {
            description = description.substring(0, 250) + "...";
        }

        let tagsHtml = "";
        if (event.tags && event.tags.trim() !== "") {
            let tags = event.tags.split(",").map(tag => tag.trim());
            tags.forEach(tag => {
                tagsHtml += `<span class="tag">${tag}</span>`;
            });
        }

        let cardHtml = `
            <a class="card-link" href="/event/details/${event.id}">
                <div class="card">
                    <div class="card-image">
                        <img src="/event/image/${event.id}" alt="${event.name}" class="event-image" />
                    </div>
                    <div class="card-body">
                        <div class="title-description-container">
                            <div class="header-card">
                                <span class="event-title">${event.name}</span>
                            </div>
                            <div>
                                <p class="event-description">
                                    ${description}
                                </p>
                            </div>
                        </div>
                        <div>
                            <div class="event-footer">
                                <p class="event-details">
                                    ${event.nickName} · ${localStart}
                                </p>
                            </div>
                            <div class="event-tags-main">
                                ${tagsHtml}
                            </div>
                        </div>
                        Vzdálenost: ${event.distance} km
                    </div>
                </div>
            </a>
        `;
        let div = document.createElement("div");
        div.innerHTML = cardHtml;
        container.appendChild(div);
    });

    if (typeof initializeTagSlider === "function") {
        initializeTagSlider();
    }
}

function displayError(message) {
    const errorContainer = document.getElementById("errorContainer");
    errorContainer.innerText = message;
    errorContainer.style.display = "block";
    document.getElementById("eventsContainer").innerHTML = "";
}

let skip = 0;
let take = 10;

window.addEventListener("scroll", function () {
    if ((window.innerHeight + window.scrollY) >= document.body.offsetHeight) {
        loadMoreEvents(skip, take);
        skip += take;
    }
});