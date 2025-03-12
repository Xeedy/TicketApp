document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll('input[type="datetime-local"]').forEach(function (input) {
        let value = input.value;
        if (value) {
            input.value = value.slice(0, 16);
        }
    });
});