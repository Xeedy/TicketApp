$(document).ready(function () {
    $("#commentForm").submit(function (e) {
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
                        '<small class="comment-datetime">' + ' Přidáno v ' + result.comment.createdAt + '</small>' +
                        '</li>';
                    $("#commentsList").append(newCommentHtml);
                    form.find("textarea[name='Content']").val("");
                } else {
                    alert("Error: " + result.errors);
                }
            },
            error: function () {
                alert("An error occurred while submitting your comment.");
            }
        });
    });
});