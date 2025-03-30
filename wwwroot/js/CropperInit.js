document.addEventListener("DOMContentLoaded", function () {
    const imageInput = document.getElementById("ImageFile");
    const cropperModal = document.getElementById("cropperModal");
    const cropperImage = document.getElementById("cropperImage");
    const cropButton = document.getElementById("cropButton");
    const closeModal = document.querySelector("#cropperModal .close");

    let cropper;

    imageInput.addEventListener("change", function (e) {
        const files = e.target.files;
        if (files && files.length > 0) {
            const file = files[0];
            const url = URL.createObjectURL(file);
            cropperImage.src = url;
            // Open the modal
            cropperModal.style.display = "block";
            // Initialize Cropper with a fixed 16:9 aspect ratio
            if (cropper) {
                cropper.destroy();
            }
            cropper = new Cropper(cropperImage, {
                aspectRatio: 16 / 9,
                viewMode: 1
            });
        }
    });

    cropButton.addEventListener("click", function () {
        var canvas = cropper.getCroppedCanvas({
            width: 800,
            height: 450
        });
        canvas.toBlob(function (blob) {
            var file = new File([blob], "cropped.jpg", { type: "image/jpeg" });
            var dataTransfer = new DataTransfer();
            dataTransfer.items.add(file);
            imageInput.files = dataTransfer.files;
            cropper.destroy();
            cropperModal.style.display = "none";
        }, "image/jpeg", 0.75);
    });

    closeModal.addEventListener("click", function () {
        cropperModal.style.display = "none";
        if (cropper) {
            cropper.destroy();
        }
    });
});
