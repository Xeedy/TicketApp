document.addEventListener("DOMContentLoaded", () => {
    const imageInput = document.getElementById("ImageFile"); 
    const spinner = document.getElementById("imageSpinner");
    const preview = document.getElementById("imagePreview");

    if (imageInput && spinner && preview) {
        imageInput.addEventListener("change", () => {
            const file = imageInput.files[0];
            if (!file) return;

            spinner.style.display = "block";
            preview.style.display = "none";

            const reader = new FileReader();

            reader.onload = (e) => {
                preview.src = e.target.result;
                preview.style.display = "block";
            };

            reader.onloadend = () => {
                spinner.style.display = "none";
            };

            reader.readAsDataURL(file);
        });
    }
});