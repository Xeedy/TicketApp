document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector("form");

    form.addEventListener("submit", function (event) {
        let isValid = true;

        // Reset all previous errors
        document.querySelectorAll(".invalid-feedback").forEach(el => {
            el.style.display = "none";
            el.textContent = "";
        });
        document.querySelectorAll(".form-control").forEach(el => el.classList.remove("is-invalid"));

        // Get form fields by name instead of ID
        const email = form.querySelector("[name='Email']");
        const nickname = form.querySelector("[name='Nickname']");
        const name = form.querySelector("[name='Name']");
        const surname = form.querySelector("[name='Surname']");
        const password = form.querySelector("[name='Password']");
        const passwordRepeat = form.querySelector("[name='PasswordRepeat']");

        if (!email || !nickname || !name || !surname || !password || !passwordRepeat) {
            console.error("Jedno z polí nebylo nalezeno!");
            return;
        }

        if (!validateEmail(email.value)) {
            showError(email, "Neplatný formát emailu.");
            isValid = false;
        }

        if (nickname.value.length < 1 || nickname.value.length > 20) {
            showError(nickname, "Přezdívka musí mít 1-20 znaků.");
            isValid = false;
        }

        if (name.value.trim() === "" || name.value.length > 20) {
            showError(name, "Křestní jméno je povinné a nesmí přesáhnout 20 znaků.");
            isValid = false;
        }
        if (surname.value.trim() === "" || surname.value.length > 30) {
            showError(surname, "Příjmení je povinné a nesmí přesáhnout 30 znaků.");
            isValid = false;
        }

        const passwordRegex = /^(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*()_+={}\[\]:;"'<>,.?/-]).{6,}$/;
        if (!passwordRegex.test(password.value)) {
            showError(password, "Heslo musí mít alespoň 6 znaků, obsahovat velké písmeno, číslo a speciální znak.");
            isValid = false;
        }

        if (password.value !== passwordRepeat.value) {
            showError(passwordRepeat, "Hesla se neshodují.");
            isValid = false;
        }

        if (!isValid) {
            event.preventDefault();
        }
    });

    function showError(input, message) {
        input.classList.add("is-invalid");
        let feedback = input.nextElementSibling;
        if (!feedback || !feedback.classList.contains("invalid-feedback")) {
            feedback = document.createElement("div");
            feedback.className = "invalid-feedback";
            input.parentNode.appendChild(feedback);
        }
        feedback.textContent = message;
        feedback.style.display = "block";
    }

    function validateEmail(email) {
        return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
    }
});
