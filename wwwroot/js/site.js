$(function () {
    const modalElement = document.getElementById("entityModal");
    if (!modalElement) return;

    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    const content = $("#entityModalContent");
    const notice = $("#ajaxNotice");

    $(document).on("click", "[data-modal-url]", function () {
        notice.empty();
        content.html('<div class="p-5 text-center text-secondary">Đang tải biểu mẫu...</div>');
        $.get($(this).data("modal-url"))
            .done(function (html) {
                content.html(html);
                modal.show();
            })
            .fail(function (xhr) {
                content.html("");
                notice.html('<div class="alert alert-danger">Không thể tải biểu mẫu (' + xhr.status + ').</div>');
            });
    });

    $(document).on("submit", ".ajax-entity-form", function (event) {
        event.preventDefault();
        const form = $(this);
        const button = form.find('[type="submit"]');
        button.prop("disabled", true);
        form.find(".ajax-form-errors").empty();
        $.ajax({
            url: form.attr("action"),
            method: "POST",
            data: form.serialize()
        }).done(function (result) {
            if (result.success) window.location.assign(result.redirectUrl);
        }).fail(function (xhr) {
            const errors = xhr.responseJSON && xhr.responseJSON.errors;
            const messages = errors ? Object.values(errors).flat() : [xhr.responseJSON?.message || "Không thể lưu dữ liệu. Vui lòng thử lại."];
            const list = $("<ul>");
            messages.forEach(function (message) {
                $("<li>").text(message).appendTo(list);
            });
            form.find(".ajax-form-errors").append(list);
        }).always(function () {
            button.prop("disabled", false);
        });
    });

    $(document).on("submit", ".ajax-delete-form", function (event) {
        event.preventDefault();
        const form = $(this);
        $.ajax({
            url: form.attr("action"),
            method: "POST",
            data: form.serialize()
        }).done(function (result) {
            if (result.success) window.location.assign(result.redirectUrl);
        }).fail(function (xhr) {
            const message = xhr.responseJSON?.message || "Không thể xóa dữ liệu.";
            form.find(".ajax-form-errors").text(message).removeClass("d-none");
        });
    });
});
