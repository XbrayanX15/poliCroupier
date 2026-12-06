for (const [indice, expediente] of [...document.querySelectorAll('.admin-expedientes .ui-expediente')].entries()) {
    const cabecera = expediente.querySelector(':scope > header');
    if (!cabecera) continue;

    const panel = document.createElement('details');
    panel.className = 'admin-panel-detalle';
    panel.open = indice === 0;

    const control = document.createElement('summary');
    control.textContent = 'Consultar expediente';
    panel.append(control);

    while (cabecera.nextElementSibling) panel.append(cabecera.nextElementSibling);
    expediente.append(panel);
}

for (const tabla of document.querySelectorAll('.panel-contenido:has(.admin-apartado-banner) .panel-tabla table')) {
    const columnas = [...tabla.querySelectorAll(':scope > thead > tr > th')];
    const filas = [...tabla.querySelectorAll(':scope > tbody > tr')];
    if (!columnas.length || filas.some(fila => fila.cells.length !== columnas.length)) continue;

    tabla.classList.add('admin-tabla-adaptable');
    tabla.setAttribute('role', 'table');
    for (const seccion of [tabla.tHead, ...tabla.tBodies]) seccion.setAttribute('role', 'rowgroup');
    tabla.tHead.rows[0].setAttribute('role', 'row');
    columnas.forEach(columna => columna.setAttribute('role', 'columnheader'));
    filas.forEach(fila => {
        fila.setAttribute('role', 'row');
        [...fila.cells].forEach((celda, indice) => {
            celda.setAttribute('role', 'cell');
            const etiqueta = document.createElement('span');
            etiqueta.className = 'admin-etiqueta-celda';
            etiqueta.setAttribute('aria-hidden', 'true');
            etiqueta.textContent = columnas[indice].textContent.trim();
            celda.prepend(etiqueta);
        });
    });
}
