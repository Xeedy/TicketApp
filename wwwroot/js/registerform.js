document.getElementById("regLimited").addEventListener("change", function () {
    document.getElementById("seatOptions").style.display = "block";
});
document.getElementById("regFree").addEventListener("change", function () {
    document.getElementById("seatOptions").style.display = "none";
});

const seatsExactRadio = document.getElementById("seatsExact");
const seatsInfinityRadio = document.getElementById("seatsInfinity");
const exactSeatsDiv = document.getElementById("exactSeatsDiv");

function toggleSeatFields() {
    if (seatsExactRadio.checked) {
        exactSeatsDiv.style.display = "block";
    } else if (seatsInfinityRadio.checked) {
        exactSeatsDiv.style.display = "none";
    }
}

seatsExactRadio.addEventListener("change", toggleSeatFields);
seatsInfinityRadio.addEventListener("change", toggleSeatFields);

toggleSeatFields();
