const formulario = document.querySelector('[data-publicar]');

if (formulario) {
    const campo = (nombre) => formulario.elements.namedItem(nombre);
    const elemento = (nombre) => formulario.querySelector(`[data-${nombre}]`);
    const subasta = elemento('subasta');
    const imagen = campo('imagen');
    const previa = elemento('foto-previa');
    const archivo = elemento('archivo');
    const miniatura = archivo.querySelector('img');
    const moneda = new Intl.NumberFormat('es-MX', { style: 'currency', currency: 'MXN' });
    let urlImagen;

    function actualizarVista() {
        const esSubasta = campo('modalidad').value === '2';
        subasta.hidden = !esSubasta;
        subasta.disabled = !esSubasta;
        campo('incremento').required = esSubasta;
        campo('horas').required = esSubasta;
        elemento('etiqueta-precio').textContent = esSubasta ? 'Precio inicial (MXN)' : 'Precio de venta (MXN)';
        elemento('previa-modalidad').textContent = esSubasta ? 'Subasta' : 'Venta directa';
        elemento('previa-titulo').textContent = campo('titulo').value.trim() || 'Título del artículo';
        const categoria = campo('categoria');
        const detalle = categoria.value ? categoria.selectedOptions[0].textContent : 'Categoría por seleccionar';
        const anio = campo('anio');
        elemento('previa-detalle').textContent = anio.value && anio.validity.valid ? `${detalle} · ${anio.value}` : detalle;
        const importe = campo('importe');
        elemento('previa-precio').textContent = importe.value && importe.validity.valid
            ? `${moneda.format(importe.valueAsNumber)} MXN` : 'Precio por definir';
        elemento('previa-etiqueta-precio').textContent = esSubasta ? 'Precio inicial' : 'Precio de venta';
        const descripcion = campo('descripcion').value.trim();
        elemento('previa-descripcion').textContent = descripcion;
        elemento('previa-descripcion').hidden = !descripcion;
        elemento('previa-subasta').hidden = !esSubasta;
        if (esSubasta) {
            elemento('previa-tipo').textContent = campo('modalidadSubasta').selectedOptions[0].textContent;
            const horas = campo('horas');
            elemento('previa-horas').textContent = horas.value && horas.validity.valid
                ? `${horas.value} ${horas.valueAsNumber === 1 ? 'hora' : 'horas'}` : 'Por definir';
            const incremento = campo('incremento');
            elemento('previa-incremento').textContent = incremento.value && incremento.validity.valid
                ? `${moneda.format(incremento.valueAsNumber)} MXN` : 'Por definir';
        }
    }

    function actualizarFoto() {
        if (urlImagen) URL.revokeObjectURL(urlImagen);
        const seleccion = imagen.files[0];
        urlImagen = seleccion ? URL.createObjectURL(seleccion) : undefined;
        previa.hidden = !seleccion;
        elemento('marcador').hidden = Boolean(seleccion);
        archivo.hidden = !seleccion;
        elemento('elegir').textContent = seleccion ? 'Sustituir fotografía' : 'Seleccionar fotografía';
        elemento('nombre-archivo').textContent = seleccion?.name ?? '';
        for (const foto of [previa, miniatura]) {
            if (urlImagen) foto.src = urlImagen;
            else foto.removeAttribute('src');
        }
        imagen.setCustomValidity(seleccion && !/\.(jpe?g|png)$/i.test(seleccion.name)
            ? 'Selecciona una fotografía JPG o PNG.' : '');
    }

    formulario.addEventListener('input', actualizarVista);
    formulario.addEventListener('change', actualizarVista);
    imagen.addEventListener('change', actualizarFoto);
    elemento('quitar').addEventListener('click', () => {
        imagen.value = '';
        actualizarFoto();
        imagen.focus();
    });
    formulario.addEventListener('submit', async (evento) => {
        evento.preventDefault();
        const errores = elemento('errores');
        const boton = evento.submitter ?? formulario.querySelector('[type=submit]');
        if (boton.disabled) return;
        boton.disabled = true;
        try {
            const respuesta = await fetch(formulario.action, {
                method: 'POST',
                body: new FormData(formulario)
            });
            if (respuesta.redirected) {
                window.location.assign(respuesta.url);
                return;
            }
            if (!respuesta.ok) throw new Error();
            const pagina = new DOMParser().parseFromString(await respuesta.text(), 'text/html');
            const erroresServidor = pagina.querySelector('[data-errores] .validation-summary-errors');
            if (!erroresServidor) throw new Error();
            errores.replaceChildren(erroresServidor);
            errores.focus();
        } catch {
            const mensaje = document.createElement('p');
            mensaje.textContent = 'No se pudo confirmar el envío. Consulta Mi actividad antes de volver a intentarlo.';
            errores.replaceChildren(mensaje);
            errores.focus();
        } finally {
            boton.disabled = false;
        }
    });

    actualizarVista();
    actualizarFoto();
}
