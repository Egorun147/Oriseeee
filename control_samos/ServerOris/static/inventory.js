const form = document.getElementById("update-form");

if (form) {
    form.addEventListener("submit", async function (event) {
        event.preventDefault();
        const error = document.getElementById("update-error");
        const button = form.querySelector("button[type=submit]");
        error.textContent = "";
        button.disabled = true;

        try {
            const body = new URLSearchParams(new FormData(form));
            const response = await fetch(form.action, {
                method: "PUT",
                headers: { "Content-Type": "application/x-www-form-urlencoded;charset=UTF-8" },
                body: body.toString()
            });

            if (response.status === 204) {
                window.location.reload();
                return;
            }

            const responseText = await response.text();
            const page = new DOMParser().parseFromString(responseText, "text/html");
            const message = page.querySelector("p");
            error.textContent = message && message.textContent
                ? message.textContent
                : "Не удалось сохранить товар. Код ответа: " + response.status;
        } catch {
            error.textContent = "Не удалось связаться с сервером.";
        } finally {
            button.disabled = false;
        }
    });
}
