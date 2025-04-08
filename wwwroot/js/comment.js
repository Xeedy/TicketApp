$(document).ready(function () {
    const maxLength = 400;

    const textarea = $("textarea[name='Content']");
    if (textarea.length && $("#charCount").length === 0) {
        textarea.after("<span id='charCount' class='d-block text-end mt-1'></span>");
    }

    const submitButton = $("#commentForm button[type='submit']");

    function updateCharCount() {
        const textarea = $("textarea[name='Content']");
        if (!textarea.length) return;
        const charCount = $("#charCount");
        const currentLength = textarea.val().length;
        const remaining = maxLength - currentLength;

        charCount.text(`${remaining} zbývajících znaků`);

        if (remaining < 0) {
            charCount.text(`Překročili jste limit o ${Math.abs(remaining)} znaků. Zpráva musí být kratší.`);
            charCount.addClass("text-danger");
            submitButton.prop("disabled", true);
        } else {
            charCount.removeClass("text-danger");
            submitButton.prop("disabled", false);
        }
    }

    function showValidationMessage(message) {
        let validationSpan = $("textarea[name='Content']").siblings(".text-danger.validation-message");
        if (validationSpan.length === 0) {
            validationSpan = $("<span class='text-danger validation-message'></span>");
            $("textarea[name='Content']").after(validationSpan);
        }
        validationSpan.text(message);
    }

    $("#commentForm").submit(function (e) {
        if (!$("#commentForm").length) return;
        e.preventDefault();

        var form = $(this);

        $.ajax({
            url: form.attr("action"),
            type: "POST",
            data: form.serialize(),
            success: function (result) {
                if (result.success) {
                    var newCommentHtml = '<li class="comment-item">' +
                        '<h6 class="comment-nickname">' + result.comment.nickName + '</h6>' +
                        '<p class="comment-content">' + result.comment.content + '</p>' +
                        '<small class="comment-datetime"> Přidáno v ' + result.comment.createdAt + '</small>' +
                        '</li>';
                    $("#commentsList").append(newCommentHtml);
                    form.find("textarea[name='Content']").val("");
                    updateCharCount();
                    $("textarea[name='Content']").siblings(".text-danger.validation-message").remove();
                } else {
                    showValidationMessage(result.errors || "Chyba při odesílání komentáře.");
                }
            },
            error: function () {
                showValidationMessage("Došlo k chybě při odesílání komentáře.");
            }
        });
    });

    $("textarea[name='Content']").on("input", function () {
        updateCharCount();
        $("textarea[name='Content']").siblings(".text-danger.validation-message").text("");
    });

    updateCharCount();
});
