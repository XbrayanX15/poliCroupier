const formulario = document.querySelector('[data-verificar]');

if (formulario) {
    const codigo = formulario.elements.namedItem('codigo');
    const etiqueta = formulario.querySelector('[data-etiqueta-codigo]');
    const grupo = document.createElement('div');
    grupo.className = 'verificar-casillas';
    grupo.setAttribute('role', 'group');
    grupo.setAttribute('aria-labelledby', 'verificar-etiqueta');
    grupo.setAttribute('aria-describedby', codigo.getAttribute('aria-describedby'));
    etiqueta.id = 'verificar-etiqueta';
    etiqueta.htmlFor = 'verificar-digito-1';

    const casillas = Array.from({ length: 6 }, (_, indice) => {
        const casilla = document.createElement('input');
        casilla.type = 'text';
        casilla.id = `verificar-digito-${indice + 1}`;
        casilla.inputMode = 'numeric';
        casilla.autocomplete = indice === 0 ? 'one-time-code' : 'off';
        casilla.pattern = '[0-9]';
        casilla.required = true;
        casilla.setAttribute('aria-label', `Dígito ${indice + 1} de 6`);
        grupo.append(casilla);
        return casilla;
    });

    function enfocar(indice) {
        const casilla = casillas[indice];
        casilla.focus();
        casilla.select();
    }

    function sincronizar() {
        codigo.value = casillas.map(casilla => casilla.value).join('');
    }

    function distribuir(texto, indice) {
        const digitos = texto.replace(/[^0-9]/g, '').slice(0, casillas.length);
        const inicio = digitos.length === casillas.length ? 0 : indice;
        casillas[indice].value = '';
        for (const [desplazamiento, digito] of [...digitos].entries()) {
            const destino = casillas[inicio + desplazamiento];
            if (destino) destino.value = digito;
        }
        sincronizar();
        if (digitos.length) enfocar(Math.min(inicio + digitos.length, casillas.length - 1));
    }

    casillas.forEach((casilla, indice) => {
        casilla.addEventListener('focus', () => casilla.select());
        casilla.addEventListener('input', () => distribuir(casilla.value, indice));
        casilla.addEventListener('paste', evento => {
            evento.preventDefault();
            distribuir(evento.clipboardData.getData('text'), indice);
        });
        casilla.addEventListener('keydown', evento => {
            if (evento.key === 'Backspace' && !casilla.value && indice > 0) {
                evento.preventDefault();
                casillas[indice - 1].value = '';
                sincronizar();
                enfocar(indice - 1);
            }
        });
    });

    codigo.type = 'hidden';
    codigo.required = false;
    codigo.after(grupo);
    formulario.addEventListener('submit', sincronizar);
}
