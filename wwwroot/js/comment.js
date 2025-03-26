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
                        '<p>' + result.comment.content + '</p>' +
                        '<small>' + result.comment.nickName + ' - ' + result.comment.createdAt + '</small>' +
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