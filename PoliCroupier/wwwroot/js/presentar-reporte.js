{
    const formulario = document.querySelector('[data-presentar-reporte]');
    const campo = formulario?.querySelector('[name=archivos]');
    if (campo && typeof DataTransfer === 'function') {
        const zona = formulario.querySelector('[data-rep-carga]');
        const lista = formulario.querySelector('[data-rep-archivos]');
        const aviso = formulario.querySelector('[data-rep-error]');
        const descripcion = formulario.querySelector('[name=descripcion]');
        const contador = formulario.querySelector('[data-rep-contador]');
        const formato = new Intl.NumberFormat('es-MX', { maximumFractionDigits: 2 });
        let seleccion = [];

        function mostrar() {
            const datos = new DataTransfer();
            lista.replaceChildren();
            seleccion.forEach((archivo, indice) => {
                datos.items.add(archivo);
                const fila = document.createElement('li');
                const nombre = document.createElement('span');
                const esGrande = archivo.size >= 1_000_000;
                nombre.textContent = `${archivo.name} · ${formato.format(archivo.size / (esGrande ? 1_000_000 : 1_000))} ${esGrande ? 'MB' : 'KB'}`;
                const quitar = document.createElement('button');
                quitar.type = 'button';
                quitar.className = 'rep-boton-secundario';
                quitar.textContent = 'Quitar';
                quitar.setAttribute('aria-label', `Quitar ${archivo.name}`);
                quitar.addEventListener('click', () => {
                    seleccion.splice(indice, 1);
                    aviso.hidden = true;
                    mostrar();
                    (lista.querySelectorAll('button')[indice] ?? campo).focus();
                });
                fila.append(nombre, quitar);
                lista.append(fila);
            });
            campo.files = datos.files;
            lista.hidden = seleccion.length === 0;
        }

        function incorporar(archivos) {
            const nuevos = [...archivos];
            let mensaje;
            if (nuevos.some(archivo => !/\.(jpe?g|png|pdf)$/i.test(archivo.name)))
                mensaje = 'Selecciona únicamente archivos JPG, PNG o PDF.';
            else if (nuevos.some(archivo => archivo.size < 1 || archivo.size > 5_000_000))
                mensaje = 'Cada archivo debe tener contenido y pesar como máximo 5 MB.';
            else if (seleccion.length + nuevos.length > 3)
                mensaje = 'Puedes adjuntar hasta tres archivos. Quita uno antes de añadir otro.';
            else
                seleccion.push(...nuevos);

            aviso.textContent = mensaje ?? '';
            aviso.hidden = !mensaje;
            mostrar();
        }

        descripcion.addEventListener('input', () => { contador.textContent = String(descripcion.value.length); });
        campo.addEventListener('change', () => incorporar(campo.files));
        zona.addEventListener('dragover', evento => {
            evento.preventDefault();
            zona.setAttribute('data-arrastrando', '');
        });
        zona.addEventListener('dragleave', evento => {
            if (!zona.contains(evento.relatedTarget)) zona.removeAttribute('data-arrastrando');
        });
        zona.addEventListener('drop', evento => {
            evento.preventDefault();
            zona.removeAttribute('data-arrastrando');
            incorporar(evento.dataTransfer.files);
        });
        if (campo.files.length) incorporar(campo.files);
    }
}
