$(function () {

    var timer = null;

    $("#searchString").keyup(function () {
        clearTimeout(timer);
        timer = setTimeout(function () {
            $("#searchForm").submit();
        }, 400);
    });

    $("#categoryId").change(function () {
        $("#searchForm").submit();
    });

    $("#resetSearch").click(function (e) {
        e.preventDefault();
        $("#searchString").val("");
        $("#categoryId").val("");
        $("#searchForm").submit();
    });
});

function searchFailed() {
    $("#eventList").html('<p class="empty-msg">The search could not be loaded. Please try again.</p>');
}