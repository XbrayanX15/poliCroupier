{
    const panel = document.querySelector(".acceso-intentos[data-segundos]");
    if (panel?.dataset.esCuenta === "false") {
        const correo = panel.closest("form").querySelector("[name=correo]");
        correo?.addEventListener("input", () => { panel.hidden = true; });
    }
    const reloj = panel?.querySelector("[data-tiempo-intentos]");
    if (reloj) {
        const fin = Date.now() + Number(panel.dataset.segundos) * 1000;
        const esCuenta = panel.dataset.esCuenta === "true";
        const boton = panel.closest("form").querySelector("[data-enviar-acceso]");
        const intervalo = setInterval(actualizar, 250);

        function actualizar() {
            const segundos = Math.max(0, Math.ceil((fin - Date.now()) / 1000));
            const minutos = Math.floor(segundos / 60);
            reloj.textContent = String(minutos).padStart(2, "0") + ":" + String(segundos % 60).padStart(2, "0");
            if (segundos > 0) return;
            clearInterval(intervalo);
            reloj.hidden = true;
            panel.querySelector("[data-mensaje-intentos]").textContent = esCuenta
                ? "Terminó la espera. Vuelve a iniciar sesión para solicitar un código vigente."
                : "Terminó la pausa de esta sesión. Puedes volver a intentar.";
            if (!esCuenta) boton.disabled = false;
        }

        actualizar();
    }
}
