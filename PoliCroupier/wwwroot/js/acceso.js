{
    const tachado = "m3 3 18 18 M9.9 6.2C10.6 6.1 11.3 6 12 6c6.5 0 10 6 10 6a16 16 0 0 1-3.1 3.5 M6.3 7.7A16 16 0 0 0 2 12s3.5 6 10 6c1.5 0 2.9-.3 4.1-.8";

    for (const boton of document.querySelectorAll("[data-ver-clave]")) {
        const campo = document.getElementById(boton.getAttribute("aria-controls"));
        const trazo = boton.querySelector("[data-trazo-visibilidad]");
        const ojo = trazo.getAttribute("d");

        function actualizar(visible) {
            campo.type = visible ? "text" : "password";
            trazo.setAttribute("d", visible ? tachado : ojo);
            boton.setAttribute("aria-pressed", String(visible));
            boton.setAttribute("aria-label", visible ? "Ocultar contraseña" : "Mostrar contraseña");
        }

        actualizar(false);
        boton.hidden = false;
        boton.addEventListener("click", () => actualizar(campo.type === "password"));
    }
}
