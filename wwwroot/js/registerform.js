document.getElementById("regLimited").addEventListener("change", function () {
    document.getElementById("seatOptions").style.display = "block";
});
document.getElementById("regFree").addEventListener("change", function () {
    document.getElementById("seatOptions").style.display = "none";
});

const seatsExactRadio = document.getElementById("seatsExact");
const seatsRangeRadio = document.getElementById("seatsRange");
const seatsInfinityRadio = document.getElementById("seatsInfinity");
const exactSeatsDiv = document.getElementById("exactSeatsDiv");
const rangeSeatsDiv = document.getElementById("rangeSeatsDiv");

function toggleSeatFields() {
    if (seatsExactRadio.checked) {
        exactSeatsDiv.style.display = "block";
        rangeSeatsDiv.style.display = "none";
    } else if (seatsRangeRadio.checked) {
        exactSeatsDiv.style.display = "none";
        rangeSeatsDiv.style.display = "block";
    } else if (seatsInfinityRadio.checked) {
        exactSeatsDiv.style.display = "none";
        rangeSeatsDiv.style.display = "none";
    }
}

seatsExactRadio.addEventListener("change", toggleSeatFields);
seatsRangeRadio.addEventListener("change", toggleSeatFields);
seatsInfinityRadio.addEventListener("change", toggleSeatFields);

toggleSeatFields();
