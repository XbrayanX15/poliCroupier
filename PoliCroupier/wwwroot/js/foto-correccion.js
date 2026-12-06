for (const bloque of document.querySelectorAll('[data-foto-correccion]')) {
    const campo = bloque.querySelector('input');
    const vista = bloque.querySelector('img');
    let url;
    campo.addEventListener('change', () => {
        if (url) URL.revokeObjectURL(url);
        const archivo = campo.files[0];
        const valido = archivo && /\.(jpe?g|png)$/i.test(archivo.name) && archivo.size > 0 && archivo.size <= 5_000_000;
        campo.setCustomValidity(archivo && !valido ? 'Selecciona una fotografía JPG o PNG de hasta 5 MB.' : '');
        url = valido ? URL.createObjectURL(archivo) : null;
        if (url) vista.src = url;
        else vista.removeAttribute('src');
        vista.hidden = !url;
    });
}
