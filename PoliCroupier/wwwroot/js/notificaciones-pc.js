{
    const menu = document.querySelector('[data-avisos-url]');
    if (menu) {
        const lista = menu.querySelector('[data-avisos-lista]');
        const conteo = menu.querySelector('[data-avisos-conteo]');
        const abrir = menu.querySelector('[data-avisos-abrir]');
        const toasts = document.querySelector('.pc-avisos-toasts');
        const fechaLocal = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'America/Mexico_City' });
        const cuenta = menu.dataset.avisosCuenta;
        const clave = 'pc.avisos.presentados.' + cuenta;
        let ultimoEnMemoria;
        let cargando = false;
        let firma;

        function elemento(etiqueta, texto) {
            const nodo = document.createElement(etiqueta);
            nodo.textContent = texto;
            return nodo;
        }

        function mostrarAviso(titulo, mensaje, atencion = false) {
            const aviso = document.createElement('div');
            aviso.className = 'pc-aviso-toast';
            if (atencion) aviso.dataset.tono = 'atencion';
            const icono = elemento('span', atencion ? '!' : '✓');
            icono.setAttribute('aria-hidden', 'true');
            const contenido = document.createElement('div');
            contenido.append(elemento('strong', titulo), elemento('div', mensaje));
            const cerrar = elemento('button', '×');
            cerrar.type = 'button';
            cerrar.setAttribute('aria-label', 'Cerrar aviso');
            const quitar = () => aviso.remove();
            cerrar.addEventListener('click', quitar);
            aviso.append(icono, contenido, cerrar);
            toasts.replaceChildren(aviso);
            let reloj = setTimeout(quitar, 5000);
            aviso.addEventListener('focusin', () => clearTimeout(reloj));
            aviso.addEventListener('focusout', () => { reloj = setTimeout(quitar, 5000); });
        }

        function registrarNuevos(avisos) {
            if (!cuenta) return;
            let ultimo = ultimoEnMemoria;
            try {
                const guardado = localStorage.getItem(clave);
                if (guardado !== null) ultimo = Number(guardado);
            } catch { /* El navegador puede rechazar el almacenamiento local. */ }
            if (!avisos.length) {
                if (ultimo == null) {
                    ultimoEnMemoria = 0;
                    try { localStorage.setItem(clave, '0'); } catch { /* Usa memoria durante esta visita. */ }
                }
                return;
            }
            const reciente = avisos[0];
            if (ultimo != null && reciente.folio <= ultimo) return;
            ultimoEnMemoria = reciente.folio;
            try { localStorage.setItem(clave, String(reciente.folio)); } catch { /* Usa memoria durante esta visita. */ }
            if (ultimo != null) {
                const nuevos = avisos.filter(a => a.folio > ultimo && !a.confirmacionLocal);
                if (nuevos.length === 1) {
                    const [nuevo] = nuevos;
                    const atencion = /sanci|reporte/i.test(nuevo.titulo) || /rechazad/i.test(nuevo.mensaje ?? '');
                    mostrarAviso(nuevo.titulo, nuevo.mensaje || 'Consulta el centro de notificaciones.', atencion);
                }
                else if (nuevos.length > 1) mostrarAviso('Nuevas notificaciones', 'Consulta los avisos recientes en el centro de notificaciones.');
            }
        }

        async function actualizar() {
            if (cargando) return;
            cargando = true;
            try {
                const respuesta = await fetch(menu.dataset.avisosUrl, { credentials: 'same-origin', cache: 'no-store', headers: { Accept: 'application/json' } });
                if (!respuesta.ok || !respuesta.headers.get('Content-Type')?.includes('application/json')) return;
                const { avisos, sinLeer } = await respuesta.json();
                conteo.textContent = String(sinLeer);
                conteo.hidden = sinLeer === 0;
                menu.querySelector('summary').setAttribute('aria-label', sinLeer ? `Notificaciones, ${sinLeer} sin leer` : 'Notificaciones');
                const ids = avisos.map(a => `${a.folio}:${a.leida}`).join(',');
                if (firma !== ids) {
                    firma = ids;
                    lista.replaceChildren(...avisos.map(a => {
                    const fila = document.createElement('li');
                    const tiempo = elemento('time', fechaLocal.format(new Date(a.fecha)));
                    tiempo.dateTime = a.fecha;
                    const enlace = elemento('button', 'Ver detalles');
                    enlace.type = 'button';
                    enlace.addEventListener('click', () => {
                        abrir.elements.namedItem('id').value = a.folio;
                        abrir.requestSubmit();
                    });
                    if (!a.leida) fila.append(elemento('small', 'Sin leer'));
                    fila.append(elemento('strong', a.titulo), tiempo, elemento('p', a.mensaje || 'Hay una actualización en tu cuenta.'), enlace);
                    return fila;
                    }));
                    if (!avisos.length) lista.append(elemento('li', 'Aún no tienes notificaciones.'));
                }
                if (navigator.locks && cuenta)
                    await navigator.locks.request(clave, () => registrarNuevos(avisos));
                else registrarNuevos(avisos);
            } catch {
                if (menu.open) {
                    firma = undefined;
                    lista.replaceChildren(elemento('li', 'No fue posible actualizar los avisos. Puedes abrir el centro de notificaciones.'));
                }
            } finally {
                cargando = false;
            }
        }

        menu.addEventListener('toggle', () => { if (menu.open) void actualizar(); });
        if (menu.dataset.avisoLocal) mostrarAviso('Operación actualizada', menu.dataset.avisoLocal);
        void actualizar();
        setInterval(() => { if (!document.hidden) void actualizar(); }, 25_000);
        document.addEventListener('visibilitychange', () => { if (!document.hidden) void actualizar(); });
    }
}
