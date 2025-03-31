$(document).ready(function () {
    const maxLength = 1500;

    function updateCharCount() {
        const textarea = $("textarea[name='Content']");
        const charCount = $("#charCount");
        const currentLength = textarea.val().length;
        const remaining = maxLength - currentLength;

        charCount.text(`${remaining} zbývajících znaků`);

        if (remaining < 0) {
            charCount.text(`Překročili jste limit o ${Math.abs(remaining)} znaků. Musíte smazat.`);
            charCount.addClass("text-danger");
        } else {
            charCount.removeClass("text-danger");
        }
    }

    function showValidationMessage(message) {
        let validationSpan = $("textarea[name='Content']").siblings(".text-danger");
        if (validationSpan.length === 0) {
            validationSpan = $("<span class='text-danger'></span>");
            $("textarea[name='Content']").after(validationSpan);
        }
        validationSpan.text(message);
    }

    $("#commentForm").submit(function (e) {
        e.preventDefault();

        var form = $(this);
        var commentContent = form.find("textarea[name='Content']").val();

        if (commentContent.length > maxLength) {
            showValidationMessage("Komentář nesmí obsahovat více než 1500 znaků.");
            return;
        }

        $.ajax({
            url: form.attr("action"),
            type: "POST",
            data: form.serialize(),
            success: function (result) {
                if (result.success) {
                    var newCommentHtml = '<li class="comment-item">' +
                        '<h6 class="comment-nickname">' + result.comment.nickName + '</h6>' +
                        '<p class="comment-content">' + result.comment.content + '</p>' +
                        '<small class="comment-datetime">' + ' Přidáno v ' + result.comment.createdAt + '</small>' +
                        '</li>';
                    $("#commentsList").append(newCommentHtml);
                    form.find("textarea[name='Content']").val("");
                    updateCharCount();
                    $("textarea[name='Content']").siblings(".text-danger").remove();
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
        $("textarea[name='Content']").siblings(".text-danger").text("");
    });

    updateCharCount();
});
