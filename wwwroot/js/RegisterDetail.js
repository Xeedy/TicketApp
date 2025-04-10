$(document).ready(function () {
    var ticketCount = 1;
    //var ticketPrice = parseFloat('@(Model.Price ?? 0.0)');
    //var ticketPrice = parseFloat('@Model.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)');
    //console.log("Ticket Price:", ticketPrice);
    var ticketPrice = parseFloat('@(Model.Price?.ToString("F2") ?? "0.0")');


    function getTicketText(count) {
        if (count === 1) {
            return "vstupenka";
        } else if (count >= 2 && count <= 4) {
            return "vstupenky";
        } else {
            return "vstupenek";
        }
    }

    function updatePriceDisplays() {
        $('#ticketUnitPriceDisplay').text(ticketPrice.toFixed(2) + " Kč");
        $('#ticketCountDisplay').text(ticketCount + " " + getTicketText(ticketCount));
        $('#ticketTotalPriceDisplay').text((ticketCount * ticketPrice).toFixed(2) + " Kč");
        $('#ticketCountInput').val(ticketCount);
    }

    updatePriceDisplays();

    $('#incrementTicket').click(function (e) {
        e.preventDefault();
        ticketCount++;
        updatePriceDisplays();
    });

    $('#decrementTicket').click(function (e) {
        e.preventDefault();
        if (ticketCount > 1) {
            ticketCount--;
            updatePriceDisplays();
        }
    });
});
