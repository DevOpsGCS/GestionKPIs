document.addEventListener("DOMContentLoaded", function () {
    const confirmModalEl = document.getElementById("uiConfirmModal");
    const messageModalEl = document.getElementById("uiMessageModal");

    let confirmModal = null;
    let messageModal = null;

    if (confirmModalEl && window.bootstrap) {
        confirmModal = new bootstrap.Modal(confirmModalEl);

        const btnAction = document.getElementById("uiConfirmAction");
        let activeFormId = null;

        document.querySelectorAll(".js-open-confirm").forEach(btn => {
            btn.addEventListener("click", function () {
                activeFormId = this.getAttribute("data-form-id");

                document.getElementById("uiConfirmTitle").textContent = this.getAttribute("data-title") || "Confirmar acción";
                document.getElementById("uiConfirmText").textContent = this.getAttribute("data-message") || "¿Desea continuar?";

                btnAction.textContent = this.getAttribute("data-confirm-text") || "Confirmar";
                btnAction.className = "btn btn-sm px-3 " + (this.getAttribute("data-confirm-class") || "btn-primary");

                confirmModal.show();
            });
        });

        if (btnAction) {
            btnAction.addEventListener("click", function () {
                if (!activeFormId) return;

                const form = document.getElementById(activeFormId);
                if (form) {
                    form.submit();
                }
            });
        }
    }

    if (messageModalEl && window.bootstrap) {
        const payload = document.getElementById("ui-status-payload");
        if (payload) {
            messageModal = new bootstrap.Modal(messageModalEl);

            const type = payload.getAttribute("data-type") || "success";
            const title = payload.getAttribute("data-title") || "Información";
            const text = payload.getAttribute("data-text") || "Operación completada.";
            const icon = document.getElementById("uiMessageIcon");

            document.getElementById("uiMessageTitle").textContent = title;
            document.getElementById("uiMessageText").textContent = text;

            icon.className = "app-modal-icon mb-3 " + (type === "error" ? "app-modal-icon-error" : "app-modal-icon-success");
            icon.textContent = type === "error" ? "!" : "✓";

            messageModal.show();
        }
    }
});
