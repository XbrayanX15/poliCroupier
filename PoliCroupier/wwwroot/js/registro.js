const formulario = document.querySelector("[data-registro]");

if (formulario) {
    const pasos = [...formulario.querySelectorAll("[data-paso]")];
    const progreso = [...document.querySelectorAll("[data-progreso]")];
    const anterior = formulario.querySelector("[data-anterior]");
    const continuar = formulario.querySelector("[data-continuar]");
    const finalizar = formulario.querySelector("[data-finalizar]");
    const aviso = formulario.querySelector("[data-error-paso]");
    const adjuntos = formulario.querySelector("[data-adjuntos]");
    const ahora = formulario.querySelector('[name="PresentarIdentidad"][value="true"]');
    let indice = Number(formulario.dataset.inicial) - 1;

    function prepararAdjuntos() {
        adjuntos.hidden = !ahora.checked;
        for (const archivo of adjuntos.querySelectorAll("input")) archivo.disabled = !ahora.checked;
    }

    function mostrar(indiceNuevo, enfocar = true) {
        indice = indiceNuevo;
        pasos.forEach((paso, posicion) => { paso.hidden = posicion !== indice; });
        progreso.forEach((elemento, posicion) => {
            if (posicion === indice) elemento.setAttribute("aria-current", "step");
            else elemento.removeAttribute("aria-current");
            elemento.toggleAttribute("data-completo", posicion < indice);
        });
        anterior.hidden = indice === 0;
        continuar.hidden = indice === pasos.length - 1;
        finalizar.hidden = !continuar.hidden;
        aviso.hidden = true;
        if (enfocar) pasos[indice].querySelector("h2").focus();
    }

    function validar(posicion) {
        const nacimiento = formulario.elements.Nacimiento;
        const clave = formulario.elements.Contrasena;
        const confirmacion = formulario.elements.Confirmacion;
        const alias = formulario.elements.NombreUsuario;
        nacimiento.setCustomValidity(nacimiento.validity.rangeOverflow ? "Debes tener al menos 18 años cumplidos." : "");
        alias.setCustomValidity(alias.value && !/^[A-Za-z0-9._-]{3,40}$/.test(alias.value) ? "Usa de 3 a 40 caracteres válidos para el nombre de usuario." : "");
        clave.setCustomValidity(clave.value && !/^(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).{8,128}$/s.test(clave.value)
            ? "Usa al menos ocho caracteres, con mayúscula, minúscula, número y símbolo." : "");
        confirmacion.setCustomValidity(confirmacion.value && confirmacion.value !== clave.value ? "Las contraseñas deben coincidir." : "");

        const invalido = [...pasos[posicion].querySelectorAll("input")].find(campo => !campo.checkValidity());
        let mensaje = invalido?.validationMessage;
        if (!mensaje && posicion === 2 && ahora.checked) {
            const { IdentificacionDemo, ComprobanteDemo } = formulario.elements;
            if (Boolean(IdentificacionDemo.files.length) !== Boolean(ComprobanteDemo.files.length)) {
                mensaje = "Adjunta ambas plantillas ficticias o deja que el sistema las genere.";
            }
        }
        if (!mensaje) return true;

        if (indice !== posicion) mostrar(posicion, false);
        aviso.textContent = mensaje;
        aviso.hidden = false;
        if (invalido) {
            invalido.focus();
            invalido.reportValidity();
        }
        return false;
    }

    formulario.noValidate = true;
    formulario.addEventListener("change", prepararAdjuntos);
    anterior.addEventListener("click", () => mostrar(indice - 1));
    continuar.addEventListener("click", () => { if (validar(indice)) mostrar(indice + 1); });
    formulario.addEventListener("submit", evento => {
        if (indice < pasos.length - 1) {
            evento.preventDefault();
            if (validar(indice)) mostrar(indice + 1);
            return;
        }
        for (let posicion = 0; posicion < pasos.length; posicion++) {
            if (!validar(posicion)) {
                evento.preventDefault();
                return;
            }
        }
    });
    prepararAdjuntos();
    mostrar(indice, false);
}
